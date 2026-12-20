using Application.Common;
using Application.Common.Import;
using Application.DTOs.Audit;
using Application.DTOs.FinanceDtos.Posting;
using Application.DTOs.Loyalty;
using Application.DTOs.Parties;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.Finance;
using Application.Services.contract.Import;
using Application.Services.contract.Loyalty;
using Domain.Common;
using Domain.Entities.Finance;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Infrastructure.Services.Parties;

/// <summary>One party's opening balance.</summary>
/// <param name="Phone">Normalized; finds the party.</param>
/// <param name="Debit">What they owe us, or zero.</param>
/// <param name="Credit">What we owe them, or zero.</param>
/// <param name="Points">Opening points, or zero.</param>
public sealed record OpeningBalanceRow(string Phone, decimal Debit, decimal Credit, int Points)
{
    /// <summary>The party found by the check.</summary>
    public OpeningBalanceOwner? Owner { get; set; }
}

/// <summary>A customer or supplier as the opening balances see them.</summary>
/// <param name="Phone">The number they are found by.</param>
/// <param name="AccountId">Their chart account.</param>
/// <param name="WalletId">Null for suppliers.</param>
/// <param name="HasEntries">Any journal line on the account, a draft's included.</param>
/// <param name="HasPoints">Any points entry in the wallet.</param>
public sealed record OpeningBalanceOwner(string Phone, int AccountId, int? WalletId, bool HasEntries, bool HasPoints);

/// <summary>
/// Opening balances of customers or suppliers (contract M5 §1.8), one file for each. Built per request by
/// <see cref="OpeningBalanceService"/>, which locks the parent account first, so the checks here can't be
/// outrun by another import.
/// </summary>
public sealed class OpeningBalanceImportDefinition(
    AppDbContext context,
    IJournalPostingService journal,
    ILoyaltyLedger loyalty,
    IAuditTrail auditTrail,
    TimeProvider clock,
    OpeningBalanceParty party) : IImportDefinition<OpeningBalanceRow>
{
    /// <summary>Column keys besides the phone.</summary>
    public const string AmountColumn = "amount";
    public const string SideColumn = "side";
    public const string PointsColumn = "points";

    /// <summary>The words of <see cref="SideColumn"/>: «عليه/ليه» for a customer, «علينا/لينا» for a supplier.</summary>
    public const string CustomerOwes = "OpeningBalance.Side.CustomerOwes";
    public const string CustomerCredit = "OpeningBalance.Side.CustomerCredit";
    public const string SupplierOwes = "OpeningBalance.Side.SupplierOwes";
    public const string SupplierCredit = "OpeningBalance.Side.SupplierCredit";

    private const decimal MinAmount = 0.01m;
    private const decimal MaxAmount = 999_999_999m;
    private const int MaxPoints = 99_999_999;

    /// <summary>The ledger's document number when the rows hold points only.</summary>
    private const string NoEntryNumber = "—";

    /// <summary>The entry's statement; data, written in the company's language like other system entries.</summary>
    private const string CustomersDescription = "أرصدة افتتاحية · العملاء";
    private const string SuppliersDescription = "أرصدة افتتاحية · الموردين";

    private readonly bool _isCustomers = party == OpeningBalanceParty.Customers;
    private IReadOnlyList<ImportCandidate<OpeningBalanceRow>> _checked = [];

    /// <summary>The account whose children the parties are.</summary>
    public static SystemAccountCode ParentOf(OpeningBalanceParty party)
        => party == OpeningBalanceParty.Customers ? SystemAccountCode.ReceivablesParent : SystemAccountCode.SuppliersParent;

    /// <inheritdoc />
    public string FileNamePrefix => _isCustomers ? "customers-opening-balances" : "suppliers-opening-balances";

    /// <inheritdoc />
    public string TitleKey => "OpeningBalance.Title";

    /// <inheritdoc />
    public IReadOnlyList<ImportField> Fields { get; } = party == OpeningBalanceParty.Customers
        ?
        [
            PartyImport.Phone("Customers.Column"),
            new(AmountColumn, "OpeningBalance.Column.amount", Required: false),
            new(SideColumn, "OpeningBalance.Column.customerSide", Required: false, [CustomerOwes, CustomerCredit]),
            new(PointsColumn, "Customers.Column.points", Required: false)
        ]
        :
        [
            PartyImport.Phone("Suppliers.Column"),
            new(AmountColumn, "OpeningBalance.Column.amount", Required: true),
            new(SideColumn, "OpeningBalance.Column.supplierSide", Required: true, [SupplierCredit, SupplierOwes])
        ];

    /// <summary>The posted entry's number after <see cref="SaveAsync"/>; null when the rows held points only.</summary>
    public string? JournalEntryNumber { get; private set; }

    /// <summary>The valid rows added up, once the engine has checked the file.</summary>
    public OpeningBalanceTotals Totals()
    {
        var rows = _checked.Where(c => c.Context.IsValid).Select(c => c.Value).ToList();
        return new OpeningBalanceTotals(rows.Sum(r => r.Debit), rows.Sum(r => r.Credit), rows.Sum(r => (long)r.Points));
    }

    /// <inheritdoc />
    public OpeningBalanceRow? Parse(ImportRowContext row)
    {
        var phone = _isCustomers
            ? PartyImport.ParsePhone(row, PhoneNumbers.IsMobile, "Party.InvalidPhone")
            : PartyImport.ParsePhone(row, PhoneNumbers.IsMobileOrLandline, "Party.InvalidSupplierPhone");
        var amount = row.Decimal(AmountColumn, MinAmount, MaxAmount);
        if (amount is { } value && decimal.Round(value, JournalDraftRules.AmountDecimals) != value)
            row.AddError(AmountColumn, ImportErrorCodes.TooManyMoneyDecimals);
        var points = row.Integer(PointsColumn, 1, MaxPoints);

        // A supplier's amount and side are required columns: the engine already reported an empty one.
        if (_isCustomers)
        {
            var hasAmount = row.Text(AmountColumn) is not null;
            var hasSide = row.Text(SideColumn) is not null;
            if (hasAmount && !hasSide)
                row.AddError(SideColumn, "OpeningBalance.DirectionRequired");
            else if (hasSide && !hasAmount)
                row.AddError(AmountColumn, "OpeningBalance.AmountRequired");
            else if (!hasAmount && row.Text(PointsColumn) is null)
                row.AddError(AmountColumn, "OpeningBalance.Empty");
        }

        if (!row.IsValid || phone is null)
            return null;
        var owes = row.Option(SideColumn) is CustomerOwes or SupplierOwes;
        return new OpeningBalanceRow(phone, owes ? amount ?? 0 : 0, owes ? 0 : amount ?? 0, points ?? 0);
    }

    /// <inheritdoc />
    public async Task CheckAsync(IReadOnlyList<ImportCandidate<OpeningBalanceRow>> rows, CancellationToken cancellationToken)
    {
        _checked = rows;
        var owners = await OwnersAsync([.. rows.Select(r => r.Value.Phone).Distinct()], cancellationToken);
        foreach (var (row, balance) in rows)
        {
            if (!owners.TryGetValue(balance.Phone, out var owner))
            {
                row.AddError(PartyImport.PhoneColumn, _isCustomers ? "Customer.NotFound" : "Supplier.NotFound");
                continue;
            }
            if (owner.HasEntries && balance.Debit + balance.Credit > 0)
                row.AddError(AmountColumn, "OpeningBalance.HasEntries");
            if (owner.HasPoints && balance.Points > 0)
                row.AddError(PointsColumn, "OpeningBalance.HasPoints");
            balance.Owner = owner;
        }
        PartyImport.MarkRepeated(rows, PartyImport.PhoneColumn, r => r.Phone);
    }

    /// <inheritdoc />
    /// <remarks>Runs inside the service's transaction: the entry first, as the points carry its number.</remarks>
    public async Task SaveAsync(IReadOnlyList<OpeningBalanceRow> rows, CancellationToken cancellationToken)
    {
        var entry = await PostEntryAsync([.. rows.Where(r => r.Debit + r.Credit > 0)], cancellationToken);
        JournalEntryNumber = entry?.EntryNumber;

        var withPoints = rows.Where(r => r.Points > 0).ToList();
        if (withPoints.Count > 0)
        {
            var applied = await loyalty.ApplyAsync(new LoyaltyBatch(
                SourceType: null,
                SourceId: null,
                JournalEntryNumber ?? NoEntryNumber,
                [.. withPoints.Select(r => new LoyaltyLine(r.Owner!.WalletId!.Value, LoyaltyReason.OpeningBalance, r.Points))]),
                cancellationToken);
            if (!applied.IsSuccess)
                throw new InvalidOperationException($"The opening points were refused: {applied.MessageKey}.");
        }

        auditTrail.Record(new AuditEvent(
            _isCustomers ? AuditAreas.Customers : AuditAreas.Suppliers,
            "Audit.OpeningBalancesImported",
            nameof(JournalEntries),
            entry?.Id.ToString(CultureInfo.InvariantCulture),
            JournalEntryNumber));
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>One line per party and the net against «أرصدة افتتاحية»; null when no row has an amount.</summary>
    private async Task<PostedJournalEntry?> PostEntryAsync(IReadOnlyList<OpeningBalanceRow> rows, CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
            return null;

        var lines = rows
            .Select(r => new JournalDraftLine { AccountId = r.Owner!.AccountId, Debit = r.Debit, Credit = r.Credit })
            .ToList();
        var net = rows.Sum(r => r.Debit - r.Credit);
        if (net > 0)
            lines.Add(JournalDraftLine.CreditTo(SystemAccountCode.OpeningBalances, net));
        else if (net < 0)
            lines.Add(JournalDraftLine.DebitTo(SystemAccountCode.OpeningBalances, -net));

        var parent = ParentOf(party);
        var parentId = await context.Accounts.Where(a => a.SystemCode == parent).Select(a => a.Id).SingleAsync(cancellationToken);
        var posted = await journal.PostAsync(new JournalDraft(
            CompanyClock.Now(clock).Date,
            _isCustomers ? CustomersDescription : SuppliersDescription,
            JournalSourceType.OpeningBalance,
            parentId,
            lines), cancellationToken);
        return posted.IsSuccess
            ? posted.Data!
            : throw new InvalidOperationException($"The opening-balances entry was refused: {posted.MessageKey}.");
    }

    private async Task<Dictionary<string, OpeningBalanceOwner>> OwnersAsync(List<string> phones, CancellationToken cancellationToken)
    {
        var owners = _isCustomers
            ? context.Customers
                .Where(c => phones.Contains(c.User.PhoneNumber!))
                .Select(c => new OpeningBalanceOwner(
                    c.User.PhoneNumber!,
                    c.AccountId,
                    c.Wallet.Id,
                    context.journalEntriesDetails.Any(d => d.AccountId == c.AccountId),
                    context.LoyaltyLedgerEntries.Any(e => e.WalletId == c.Wallet.Id)))
            : context.Suppliers
                .Where(s => phones.Contains(s.Phone))
                .Select(s => new OpeningBalanceOwner(
                    s.Phone, s.AccountId, null, context.journalEntriesDetails.Any(d => d.AccountId == s.AccountId), false));
        return (await owners.ToListAsync(cancellationToken)).ToDictionary(o => o.Phone);
    }
}
