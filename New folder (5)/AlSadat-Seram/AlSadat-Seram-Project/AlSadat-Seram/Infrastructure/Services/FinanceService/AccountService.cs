using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Export;
using Application.DTOs.Files;
using Application.DTOs.FinanceDtos;
using Application.DTOs.Settings;
using Application.Services.contract.Export;
using Application.Services.contract.Finance;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities.Finance;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Linq.Expressions;
using System.Net;

namespace Infrastructure.Services.FinanceService;

/// <summary>The chart of accounts (contract M3 §1.2, §2.1). The rules themselves are in <see cref="AccountRules"/>.</summary>
public sealed class AccountService(
    AppDbContext context,
    ILocalizationService localization,
    IExportService export,
    IDocumentPrinter printer,
    TimeProvider timeProvider) : IAccountService
{
    private const string StatementFileNamePrefix = "account-statement";
    private const string StatementDateFormat = "yyyy-MM-dd";

    private const string NotFound = "Account.NotFound";
    private const string Saved = "Account.Saved";
    private const string FileNamePrefix = "accounts";

    /// <summary>Two users adding under the same parent at once: the unique code index keeps one, the other takes the next code.</summary>
    private const int CodeAttempts = 3;

    /// <summary>The export writes this many spaces before a name for each level of depth.</summary>
    private const int IndentPerLevel = 4;

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AccountTreeItemDto>>> TreeAsync(string? search, CancellationToken cancellationToken = default)
    {
        var rows = await TreeRowsAsync(cancellationToken);
        var language = localization.CurrentLanguage;
        var term = search?.Trim();

        HashSet<int>? matches = null;
        HashSet<int>? shown = null;
        if (!string.IsNullOrEmpty(term))
        {
            matches = rows.Where(r => Matches(r, term)).Select(r => r.Id).ToHashSet();
            shown = WithAncestors(matches, rows);
        }

        IReadOnlyList<AccountTreeItemDto> items = rows
            .Where(r => shown is null || shown.Contains(r.Id))
            .Select(r => new AccountTreeItemDto(
                r.Id, r.ParentId, r.Code, LocalizedNames.Pick(r.NameAr, r.NameEn, language), r.Type.ToString(),
                Depth(r.Code), r.IsLeaf, r.IsActive, r.SystemCode is not null, r.Kind.ToString(), r.Balance,
                matches is null || matches.Contains(r.Id)))
            .ToList();
        return Result<IReadOnlyList<AccountTreeItemDto>>.Success(items);
    }

    /// <inheritdoc />
    public async Task<Result<AccountDetailDto>> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var account = await context.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (account is null)
            return Result<AccountDetailDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var language = localization.CurrentLanguage;
        var parent = account.ParentAccountId is { } parentId
            ? await context.Accounts.AsNoTracking()
                .Where(a => a.Id == parentId)
                .Select(a => new { a.NameAr, a.NameEn, a.IsActive })
                .FirstOrDefaultAsync(cancellationToken)
            : null;
        var childCount = await context.Accounts.CountAsync(a => a.ParentAccountId == id, cancellationToken);
        var party = await LinkedPartyAsync(id, cancellationToken);
        var state = await StateAsync(account, party, parent?.IsActive ?? true, cancellationToken);
        var cashAndBanks = await SortKeyOfAsync(SystemAccountCode.CashAndBanks, cancellationToken);

        var addChild = AccountRules.AddChildBlocker(state);
        var deactivate = account.IsActive ? AccountRules.DeactivateBlocker(state) : DeactivateBlock.None;
        var canActivate = !account.IsActive && state.ParentIsActive;

        return Result<AccountDetailDto>.Success(new AccountDetailDto(
            account.Id,
            account.AccountCode,
            LocalizedNames.Pick(account.NameAr, account.NameEn, language),
            account.NameAr,
            account.NameEn,
            account.Type.ToString(),
            account.Type.Nature(account.SystemCode).ToString(),
            parent is null ? null : LocalizedNames.Pick(parent.NameAr, parent.NameEn, language),
            account.Kind.ToString(),
            AccountRules.AllowsCashOrBank(account.CodeSortKey, cashAndBanks),
            account.IsLeaf,
            account.IsActive,
            account.SystemCode is not null,
            state.Balance,
            childCount,
            AccountRules.ChildrenAreAutomatic(account.SystemCode),
            SystemNote(account.SystemCode),
            addChild == AddChildBlock.None,
            AddChildReason(addChild, account, party),
            account.IsActive && deactivate == DeactivateBlock.None,
            DeactivateReason(deactivate, state, party),
            canActivate,
            !account.IsActive && !state.ParentIsActive ? localization.Resolve("Account.ParentInactive") : null,
            party));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedAccountDto>> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken = default)
    {
        var parent = await context.Accounts.FirstOrDefaultAsync(a => a.Id == request.ParentId, cancellationToken);
        if (parent is null)
            return Result<CreatedAccountDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var party = await LinkedPartyAsync(parent.Id, cancellationToken);
        var state = await StateAsync(parent, party, parentIsActive: true, cancellationToken);
        switch (AccountRules.AddChildBlocker(state))
        {
            case AddChildBlock.Inactive:
                return Result<CreatedAccountDto>.FailureKey("Account.ParentInactive", HttpStatusCode.Conflict);
            case AddChildBlock.ChildrenAreAutomatic:
                return Result<CreatedAccountDto>.FailureKey("Account.ChildrenAreAutomatic", HttpStatusCode.Conflict,
                    LocalizedNames.Pick(parent.NameAr, parent.NameEn, localization.CurrentLanguage), PartyWord(parent.SystemCode));
            case AddChildBlock.LinkedToParty:
                return Result<CreatedAccountDto>.FailureKey("Account.LinkedToParty", HttpStatusCode.Conflict, party!.Name);
            case AddChildBlock.HasEntries:
                return Result<CreatedAccountDto>.FailureKey("Account.ParentHasEntries", HttpStatusCode.Conflict);
        }

        var kind = request.Kind ?? AccountKind.Normal;
        if (!Enum.IsDefined(kind))
            return Result<CreatedAccountDto>.FailureKey("Common.InvalidValue", HttpStatusCode.BadRequest);
        if (kind != AccountKind.Normal)
        {
            var cashAndBanks = await SortKeyOfAsync(SystemAccountCode.CashAndBanks, cancellationToken);
            if (cashAndBanks is null || !AccountRules.KindAllowed(kind, parent.CodeSortKey, cashAndBanks))
                return Result<CreatedAccountDto>.FailureKey("Account.KindNotAllowed", HttpStatusCode.BadRequest);
        }

        var nameAr = request.NameAr.Trim();
        if (await NameTakenAsync(parent.Id, nameAr, exceptId: null, cancellationToken))
            return Result<CreatedAccountDto>.FailureKey("Account.NameTaken", HttpStatusCode.Conflict);

        var account = await InsertChildAsync(parent, nameAr, request.NameEn, kind, cancellationToken);
        return Result<CreatedAccountDto>.SuccessKey(Saved, new CreatedAccountDto(account.Id, account.AccountCode), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<bool>> RenameAsync(int id, ReferenceNameRequest request, CancellationToken cancellationToken = default)
    {
        var account = await context.Accounts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (account is null)
            return Result<bool>.FailureKey(NotFound, HttpStatusCode.NotFound);

        if (await LinkedPartyAsync(id, cancellationToken) is { } party)
            return Result<bool>.FailureKey("Account.LinkedToParty", HttpStatusCode.Conflict, party.Name);

        var nameAr = request.NameAr.Trim();
        if (account.ParentAccountId is { } parentId && await NameTakenAsync(parentId, nameAr, id, cancellationToken))
            return Result<bool>.FailureKey("Account.NameTaken", HttpStatusCode.Conflict);

        LocalizedNames.Apply(account, nameAr, request.NameEn);
        await context.SaveChangesAsync(cancellationToken);
        return Result<bool>.SuccessKey(Saved, true);
    }

    /// <inheritdoc />
    public async Task<Result<bool>> DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var account = await context.Accounts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (account is null)
            return Result<bool>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (!account.IsActive)
            return Result<bool>.SuccessKey("Account.Deactivated", true);

        var party = await LinkedPartyAsync(id, cancellationToken);
        var state = await StateAsync(account, party, parentIsActive: true, cancellationToken);
        switch (AccountRules.DeactivateBlocker(state))
        {
            case DeactivateBlock.SystemAccount:
                return Result<bool>.FailureKey("Account.SystemLocked", HttpStatusCode.Conflict);
            case DeactivateBlock.LinkedToParty:
                return Result<bool>.FailureKey("Account.LinkedToParty", HttpStatusCode.Conflict, party!.Name);
            case DeactivateBlock.HasBalance:
                return Result<bool>.FailureKey("Account.HasBalance", HttpStatusCode.Conflict, Money(state.Balance));
            case DeactivateBlock.HasActiveChildren:
                return Result<bool>.FailureKey("Account.HasActiveChildren", HttpStatusCode.Conflict);
        }

        account.IsActive = false;
        await context.SaveChangesAsync(cancellationToken);
        return Result<bool>.SuccessKey("Account.Deactivated", true);
    }

    /// <inheritdoc />
    public async Task<Result<bool>> ActivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var account = await context.Accounts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (account is null)
            return Result<bool>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (account.IsActive)
            return Result<bool>.SuccessKey("Account.Activated", true);

        var parentIsActive = account.ParentAccountId is not { } parentId
            || await context.Accounts.AnyAsync(a => a.Id == parentId && a.IsActive, cancellationToken);
        if (!parentIsActive)
            return Result<bool>.FailureKey("Account.ParentInactive", HttpStatusCode.Conflict);

        account.IsActive = true;
        await context.SaveChangesAsync(cancellationToken);
        return Result<bool>.SuccessKey("Account.Activated", true);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportTreeAsync(AccountTreeExportQuery query, CancellationToken cancellationToken = default)
    {
        var keys = (query.Columns ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (keys.Count == 0)
            keys = [.. AccountTreeColumns.All];
        if (keys.FirstOrDefault(k => !AccountTreeColumns.All.Contains(k)) is { } unknown)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);

        var rows = await TreeRowsAsync(cancellationToken);
        var language = localization.CurrentLanguage;
        var table = new ExportTable(
            localization.Resolve("Account.TreeTitle"),
            FileNamePrefix,
            keys.Select(Column).ToList(),
            rows.Take(ExportLimits.MaxRows + 1)
                .Select(row => (IReadOnlyList<object?>)keys.Select(key => Cell(row, key, language)).ToList())
                .ToList(),
            []);
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AccountLookupDto>>> LookupAsync(AccountLookupQuery query, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(query.Purpose))
            return Result<IReadOnlyList<AccountLookupDto>>.FailureKey("Common.InvalidValue", HttpStatusCode.BadRequest);

        var accounts = context.Accounts.AsNoTracking().Where(a => a.IsLeaf && a.IsActive);
        switch (query.Purpose)
        {
            case AccountLookupPurpose.Payment:
                accounts = accounts.Where(a => a.Kind != AccountKind.Normal);
                break;
            case AccountLookupPurpose.Expense:
                var operating = await SortKeyOfAsync(SystemAccountCode.OperatingExpenses, cancellationToken) + ".";
                var selling = await SortKeyOfAsync(SystemAccountCode.SellingExpenses, cancellationToken) + ".";
                accounts = accounts.Where(a => a.CodeSortKey.StartsWith(operating) || a.CodeSortKey.StartsWith(selling));
                break;
        }
        var parents = new List<LookupRow>();
        if (query.Search?.Trim() is { Length: > 0 } term)
        {
            // A parent's name or code opens its accounts too: «تشغيل» lists what is under «مصروفات تشغيل» (D122).
            parents = await context.Accounts.AsNoTracking()
                .Where(a => !a.IsLeaf && a.IsActive && (a.AccountCode.StartsWith(term) || a.NameAr.Contains(term) || (a.NameEn != null && a.NameEn.Contains(term))))
                .OrderBy(a => a.CodeSortKey)
                .Take(AccountLookupQuery.MaxParents)
                .Select(a => new LookupRow(a.Id, a.AccountCode, a.CodeSortKey, a.NameAr, a.NameEn, a.Kind))
                .ToListAsync(cancellationToken);
            accounts = accounts.Where(MatchesOrIsUnder(term, parents.Select(p => p.SortKey + ".")));
        }

        var rows = await accounts
            .OrderBy(a => a.CodeSortKey)
            .Take(AccountLookupQuery.MaxItems)
            .Select(a => new LookupRow(a.Id, a.AccountCode, a.CodeSortKey, a.NameAr, a.NameEn, a.Kind))
            .ToListAsync(cancellationToken);
        if (query.IncludeId is { } includeId && rows.All(r => r.Id != includeId))
        {
            var held = await context.Accounts.AsNoTracking()
                .Where(a => a.Id == includeId)
                .Select(a => new LookupRow(a.Id, a.AccountCode, a.CodeSortKey, a.NameAr, a.NameEn, a.Kind))
                .FirstOrDefaultAsync(cancellationToken);
            if (held is not null)
                rows = [.. rows.Append(held)];
        }

        var shownParents = AccountRules.ParentsToShow(parents.Select(p => p.SortKey), rows.Select(r => r.SortKey).ToList()).ToHashSet();
        var ordered = rows.Select(r => (Row: r, IsPostable: true))
            .Concat(parents.Where(p => shownParents.Contains(p.SortKey)).Select(p => (Row: p, IsPostable: false)))
            .OrderBy(item => item.Row.SortKey, StringComparer.Ordinal);

        var language = localization.CurrentLanguage;
        IReadOnlyList<AccountLookupDto> items = ordered
            .Select(item => new AccountLookupDto(
                item.Row.Id, item.Row.Code, LocalizedNames.Pick(item.Row.NameAr, item.Row.NameEn, language), item.Row.Kind.ToString(), item.IsPostable))
            .ToList();
        return Result<IReadOnlyList<AccountLookupDto>>.Success(items);
    }

    /// <inheritdoc />
    public async Task<int> CreatePartyAccountAsync(PartyAccountParent parent, string nameAr, string? nameEn, CancellationToken cancellationToken = default)
    {
        var parentAccount = await PartyParentAsync(parent, cancellationToken);
        var account = await InsertChildAsync(parentAccount, nameAr.Trim(), nameEn, AccountKind.Normal, cancellationToken);
        return account.Id;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<int>> CreatePartyAccountsAsync(
        PartyAccountParent parent, IReadOnlyList<string> names, CancellationToken cancellationToken = default)
    {
        var parentAccount = await PartyParentAsync(parent, cancellationToken);
        var created = await InsertChildrenAsync(
            parentAccount, [.. names.Select(name => (name.Trim(), (string?)null))], AccountKind.Normal, cancellationToken);
        return [.. created.Select(a => a.Id)];
    }

    private async Task<ChartOfAccounts> PartyParentAsync(PartyAccountParent parent, CancellationToken cancellationToken)
    {
        var systemCode = parent switch
        {
            PartyAccountParent.Customers => SystemAccountCode.ReceivablesParent,
            PartyAccountParent.Suppliers => SystemAccountCode.SuppliersParent,
            PartyAccountParent.RepCustody => SystemAccountCode.RepCustody,
            _ => throw new ArgumentOutOfRangeException(nameof(parent), parent, null)
        };
        return await context.Accounts.FirstOrDefaultAsync(a => a.SystemCode == systemCode, cancellationToken)
            ?? throw new InvalidOperationException($"System account '{systemCode}' is missing; the startup seed adds it.");
    }

    /// <inheritdoc />
    public async Task RenamePartyAccountAsync(int accountId, string nameAr, string? nameEn, CancellationToken cancellationToken = default)
    {
        var account = await context.Accounts.SingleAsync(a => a.Id == accountId, cancellationToken);
        LocalizedNames.Apply(account, nameAr, nameEn);
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task SetPartyAccountActiveAsync(int accountId, bool isActive, CancellationToken cancellationToken = default)
    {
        var account = await context.Accounts.SingleAsync(a => a.Id == accountId, cancellationToken);
        account.IsActive = isActive;
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<ChartOfAccounts> InsertChildAsync(
        ChartOfAccounts parent, string nameAr, string? nameEn, AccountKind kind, CancellationToken cancellationToken)
        => (await InsertChildrenAsync(parent, [(nameAr, nameEn)], kind, cancellationToken))[0];

    /// <summary>
    /// Saves leaves under <paramref name="parent"/> with the next free codes; the parent stops being a leaf.
    /// Inside a caller's transaction the parent's row is locked first, so two callers never take the same codes:
    /// with MARS on, EF has no savepoint to go back to and a retry there would leave half a batch behind.
    /// </summary>
    private async Task<IReadOnlyList<ChartOfAccounts>> InsertChildrenAsync(
        ChartOfAccounts parent, IReadOnlyList<(string NameAr, string? NameEn)> names, AccountKind kind, CancellationToken cancellationToken)
    {
        var inTransaction = context.Database.CurrentTransaction is not null;
        if (inTransaction)
            await context.Database
                .SqlQuery<int>($"SELECT [Id] AS [Value] FROM [dbo].[Accounts] WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE [Id] = {parent.Id}")
                .ToListAsync(cancellationToken);

        for (var attempt = 1; ; attempt++)
        {
            var siblingCodes = await context.Accounts
                .Where(a => a.ParentAccountId == parent.Id)
                .Select(a => a.AccountCode)
                .ToListAsync(cancellationToken);
            var accounts = AccountCodes.NextChildCodes(parent.AccountCode, siblingCodes, names.Count)
                .Zip(names, (code, name) =>
                {
                    var account = new ChartOfAccounts
                    {
                        AccountCode = code,
                        CodeSortKey = AccountCodes.SortKey(code),
                        Type = parent.Type,
                        Kind = kind,
                        ParentAccountId = parent.Id,
                        IsLeaf = true,
                        IsActive = true,
                        IsSystemAccount = false
                    };
                    LocalizedNames.Apply(account, name.NameAr, name.NameEn);
                    return account;
                })
                .ToList();
            context.Accounts.AddRange(accounts);
            parent.IsLeaf = false;

            try
            {
                await context.SaveChangesAsync(cancellationToken);
                return accounts;
            }
            catch (DbUpdateException ex) when (!inTransaction && SqlErrors.IsUniqueViolation(ex) && attempt < CodeAttempts)
            {
                foreach (var account in accounts)
                    context.Entry(account).State = EntityState.Detached;
            }
        }
    }

    /// <inheritdoc />
    public async Task<Result<AccountStatementDto>> GetStatementAsync(
        int accountId, DateOnly? from, DateOnly? to, PageRequest page, CancellationToken cancellationToken = default)
    {
        var scope = await StatementScopeAsync(accountId, from, to, cancellationToken);
        if (!scope.IsSuccess)
            return Result<AccountStatementDto>.FailureKey(scope.MessageKey!, scope.StatusCode);

        var s = scope.Data!;
        var count = await PeriodLines(s).CountAsync(cancellationToken);
        var lines = await StatementLinesAsync(s, (page.Page - 1) * page.PageSize, page.PageSize, cancellationToken);
        return Result<AccountStatementDto>.Success(StatementDto(s, new PagedResult<StatementLineDto>(lines, count, page.Page, page.PageSize)));
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> ExportStatementAsync(
        int accountId, AccountStatementExportQuery query, CancellationToken cancellationToken = default)
    {
        var keys = (query.Columns ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (keys.Count == 0)
            keys = [.. AccountStatementColumns.All];
        if (keys.FirstOrDefault(k => !AccountStatementColumns.All.Contains(k)) is { } unknown)
            return Result<FileDownload>.FailureKey("Export.UnknownColumn", HttpStatusCode.BadRequest, unknown);

        var scope = await StatementScopeAsync(accountId, query.From, query.To, cancellationToken);
        if (!scope.IsSuccess)
            return Result<FileDownload>.FailureKey(scope.MessageKey!, scope.StatusCode);

        var s = scope.Data!;
        var lines = await StatementLinesAsync(s, 0, ExportLimits.MaxRows + 1, cancellationToken);
        var opening = new StatementLineDto(0, null, s.From, string.Empty, string.Empty,
            localization.Resolve("Statement.OpeningBalance"), null, null, new JournalLinkDto(string.Empty, string.Empty), 0m, 0m, s.Opening);

        var rows = new List<IReadOnlyList<object?>> { keys.Select(k => StatementCell(opening, k, isOpening: true)).ToList() };
        rows.AddRange(lines.Select(line => (IReadOnlyList<object?>)keys.Select(k => StatementCell(line, k, isOpening: false)).ToList()));

        var table = new ExportTable(
            $"{localization.Resolve("Print.Template.AccountStatement")} · {s.Code} {s.Name}",
            StatementFileNamePrefix,
            keys.Select(StatementColumn).ToList(),
            rows,
            StatementFilters(s));
        return await export.ExportAsync(table, query.Format, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> PrintStatementAsync(
        int accountId, AccountStatementPrintQuery query, CancellationToken cancellationToken = default)
    {
        var scope = await StatementScopeAsync(accountId, query.From, query.To, cancellationToken);
        if (!scope.IsSuccess)
            return Result<FileDownload>.FailureKey(scope.MessageKey!, scope.StatusCode);

        var s = scope.Data!;
        if (await PeriodLines(s).CountAsync(cancellationToken) > ExportLimits.MaxRows)
            return Result<FileDownload>.FailureKey("Export.TooManyRows");

        var lines = await StatementLinesAsync(s, 0, ExportLimits.MaxRows, cancellationToken);
        var statement = StatementDto(s, new PagedResult<StatementLineDto>(lines, lines.Count, 1, Math.Max(lines.Count, 1)));
        var labels = new AccountStatementLabels(
            localization.Resolve("Statement.Filter.Account"),
            localization.Resolve("Statement.Filter.Period"),
            localization.Resolve("Statement.Period", Day(s.From), Day(s.To)),
            localization.Resolve("Statement.OpeningBalance"),
            localization.Resolve("Statement.Totals"),
            localization.Resolve("Statement.ClosingBalance"),
            AccountStatementColumns.All.ToDictionary(k => k, k => localization.Resolve($"Statement.Column.{k}")));

        var file = await printer.PrintAsync(
            new PrintJob(PrintTemplate.AccountStatement, DocumentType.AccountStatement, s.Id, s.Code, PaperSize.A4),
            context => new AccountStatementDocument(context, statement, labels),
            cancellationToken);
        return Result<FileDownload>.Success(file);
    }

    /// <summary>
    /// The account, the period (defaults: this month up to today) and the opening and period totals,
    /// in three small queries; a parent account covers every account under it.
    /// </summary>
    private async Task<Result<StatementScope>> StatementScopeAsync(
        int accountId, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(CompanyClock.Now(timeProvider));
        var start = from ?? new DateOnly(today.Year, today.Month, 1);
        var end = to ?? today;
        if (end < start)
            return Result<StatementScope>.FailureKey(ErrorCodes.InvalidDateRange);

        var account = await context.Accounts.AsNoTracking()
            .Where(a => a.Id == accountId)
            .Select(a => new { a.Id, a.AccountCode, a.NameAr, a.NameEn, a.Type, a.SystemCode, a.IsLeaf, a.CodeSortKey })
            .FirstOrDefaultAsync(cancellationToken);
        if (account is null)
            return Result<StatementScope>.FailureKey(NotFound, HttpStatusCode.NotFound);

        var scope = new StatementScope
        {
            Id = account.Id,
            Code = account.AccountCode,
            Name = LocalizedNames.Pick(account.NameAr, account.NameEn, localization.CurrentLanguage),
            Nature = account.Type.Nature(account.SystemCode),
            IsLeaf = account.IsLeaf,
            SubtreePrefix = account.CodeSortKey + ".",
            From = start,
            To = end
        };

        var startDate = start.ToDateTime(TimeOnly.MinValue);
        var before = await ScopeLines(scope)
            .Where(d => d.JournalEntry.EntryDate < startDate)
            .GroupBy(_ => 1)
            .Select(g => new { Debit = g.Sum(d => d.Debit), Credit = g.Sum(d => d.Credit) })
            .FirstOrDefaultAsync(cancellationToken);
        var period = await PeriodLines(scope)
            .GroupBy(_ => 1)
            .Select(g => new { Debit = g.Sum(d => d.Debit), Credit = g.Sum(d => d.Credit) })
            .FirstOrDefaultAsync(cancellationToken);

        scope.Opening = AccountBalanceCalculator.NormalBalance(scope.Nature, before?.Debit ?? 0m, before?.Credit ?? 0m);
        scope.TotalDebit = period?.Debit ?? 0m;
        scope.TotalCredit = period?.Credit ?? 0m;
        return Result<StatementScope>.Success(scope);
    }

    /// <summary>Posted lines on the account or any account under it.</summary>
    private IQueryable<JournalEntryDetails> ScopeLines(StatementScope scope)
        => context.journalEntriesDetails.AsNoTracking()
            .Where(d => d.JournalEntry.Status == JournalEntryStatus.Posted
                && (d.AccountId == scope.Id || d.Account.CodeSortKey.StartsWith(scope.SubtreePrefix)));

    private IQueryable<JournalEntryDetails> PeriodLines(StatementScope scope)
    {
        var startDate = scope.From.ToDateTime(TimeOnly.MinValue);
        var endDate = scope.To.ToDateTime(TimeOnly.MinValue);
        return ScopeLines(scope).Where(d => d.JournalEntry.EntryDate >= startDate && d.JournalEntry.EntryDate <= endDate);
    }

    /// <summary>
    /// One page of the period's lines with the running net (debit − credit) from the period's first
    /// line, computed by a window function in SQL so every page continues the one before (C14).
    /// Entry numbers sort by length first so <c>JE-10000</c> comes after <c>JE-9999</c>.
    /// </summary>
    private async Task<List<StatementLineDto>> StatementLinesAsync(StatementScope scope, int skip, int take, CancellationToken cancellationToken)
    {
        var startDate = scope.From.ToDateTime(TimeOnly.MinValue);
        var endDate = scope.To.ToDateTime(TimeOnly.MinValue);
        var prefix = scope.SubtreePrefix + "%";
        var posted = (byte)JournalEntryStatus.Posted;

        var rows = await context.Database.SqlQuery<StatementSqlRow>($"""
            SELECT d.Id AS LineId, e.Id AS EntryId, e.EntryNumber, e.EntryDate, e.SourceType, e.SourceId,
                   a.AccountCode, a.NameAr, a.NameEn, COALESCE(d.Description, e.[Desc]) AS Description,
                   d.Debit, d.Credit,
                   SUM(d.Debit - d.Credit) OVER (
                       ORDER BY e.EntryDate, LEN(e.EntryNumber), e.EntryNumber, d.Id
                       ROWS UNBOUNDED PRECEDING) AS RunningNet
            FROM journalEntriesDetails AS d
            JOIN journalEntries AS e ON e.Id = d.JournalEntryId
            JOIN Accounts AS a ON a.Id = d.AccountId
            WHERE e.Status = {posted} AND e.EntryDate >= {startDate} AND e.EntryDate <= {endDate}
              AND (a.Id = {scope.Id} OR a.CodeSortKey LIKE {prefix})
            ORDER BY e.EntryDate, LEN(e.EntryNumber), e.EntryNumber, d.Id
            OFFSET {skip} ROWS FETCH NEXT {take} ROWS ONLY
            """).ToListAsync(cancellationToken);

        var language = localization.CurrentLanguage;
        var sign = scope.Nature == AccountNature.Debit ? 1m : -1m;
        return rows.Select(r =>
        {
            var source = r.SourceType is { } value ? (JournalSourceType?)value : null;
            var link = ManualJournalRules.HasDocument(source) && source is { } kind && r.SourceId is { } documentId
                ? new JournalLinkDto(kind.ToString(), documentId.ToString(CultureInfo.InvariantCulture))
                : new JournalLinkDto("JournalEntry", r.EntryId.ToString(CultureInfo.InvariantCulture));
            return new StatementLineDto(
                r.EntryId, r.EntryNumber, DateOnly.FromDateTime(r.EntryDate), r.AccountCode,
                LocalizedNames.Pick(r.NameAr, r.NameEn, language), r.Description,
                source?.ToString(), source is { } s ? localization.Resolve($"Journal.Source.{s}") : null,
                link, r.Debit, r.Credit, scope.Opening + sign * r.RunningNet);
        }).ToList();
    }

    private static AccountStatementDto StatementDto(StatementScope s, PagedResult<StatementLineDto> lines)
        => new(
            new StatementAccountDto(s.Id, s.Code, s.Name, s.Nature.ToString(), s.IsLeaf),
            s.From, s.To, s.Opening, s.TotalDebit, s.TotalCredit,
            s.Opening + AccountBalanceCalculator.NormalBalance(s.Nature, s.TotalDebit, s.TotalCredit),
            lines);

    private ExportColumn StatementColumn(string key) => key switch
    {
        AccountStatementColumns.EntryDate => new(localization.Resolve($"Statement.Column.{key}"), ExportColumnKind.Date),
        AccountStatementColumns.Debit or AccountStatementColumns.Credit
            => new(localization.Resolve($"Statement.Column.{key}"), ExportColumnKind.Money, Total: true),
        AccountStatementColumns.Balance => new(localization.Resolve($"Statement.Column.{key}"), ExportColumnKind.Money),
        _ => new(localization.Resolve($"Statement.Column.{key}"), ExportColumnKind.Text)
    };

    private static object? StatementCell(StatementLineDto line, string key, bool isOpening) => key switch
    {
        AccountStatementColumns.EntryDate => line.EntryDate,
        AccountStatementColumns.EntryNumber => line.EntryNumber,
        AccountStatementColumns.Account => isOpening ? null : $"{line.AccountCode} {line.AccountName}",
        AccountStatementColumns.Description => line.Description,
        AccountStatementColumns.Debit => isOpening ? null : line.Debit,
        AccountStatementColumns.Credit => isOpening ? null : line.Credit,
        AccountStatementColumns.Balance => line.Balance,
        _ => null
    };

    private IReadOnlyList<ExportFilter> StatementFilters(StatementScope s) =>
    [
        new ExportFilter(localization.Resolve("Statement.Filter.Account"), $"{s.Code} {s.Name}"),
        new ExportFilter(localization.Resolve("Statement.Filter.Period"), localization.Resolve("Statement.Period", Day(s.From), Day(s.To)))
    ];

    private static string Day(DateOnly day) => day.ToString(StatementDateFormat, CultureInfo.InvariantCulture);

    /// <summary>All accounts in code order, each with its balance and its sub-accounts' (posted lines only, §1.5).</summary>
    private async Task<List<TreeRow>> TreeRowsAsync(CancellationToken cancellationToken)
    {
        var accounts = await context.Accounts.AsNoTracking()
            .OrderBy(a => a.CodeSortKey)
            .Select(a => new TreeRow
            {
                Id = a.Id,
                ParentId = a.ParentAccountId,
                Code = a.AccountCode,
                NameAr = a.NameAr,
                NameEn = a.NameEn,
                Type = a.Type,
                Kind = a.Kind,
                IsLeaf = a.IsLeaf,
                IsActive = a.IsActive,
                SystemCode = a.SystemCode
            })
            .ToListAsync(cancellationToken);

        var totals = await context.journalEntriesDetails.AsNoTracking()
            .Where(d => d.JournalEntry.Status == JournalEntryStatus.Posted)
            .GroupBy(d => d.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(d => d.Debit), Credit = g.Sum(d => d.Credit) })
            .ToDictionaryAsync(t => t.AccountId, cancellationToken);

        var byId = accounts.ToDictionary(a => a.Id);
        foreach (var account in accounts)
        {
            if (totals.TryGetValue(account.Id, out var own))
            {
                account.Debit = own.Debit;
                account.Credit = own.Credit;
            }
        }
        // A child's sort key is longer than its parent's, so walking backwards rolls every level up once.
        for (var i = accounts.Count - 1; i >= 0; i--)
        {
            var account = accounts[i];
            if (account.ParentId is { } parentId && byId.TryGetValue(parentId, out var parent))
            {
                parent.Debit += account.Debit;
                parent.Credit += account.Credit;
            }
        }
        foreach (var account in accounts)
            account.Balance = AccountBalanceCalculator.NormalBalance(account.Type.Nature(account.SystemCode), account.Debit, account.Credit);

        return accounts;
    }

    /// <summary>What the rules need about <paramref name="account"/>, read in a few small queries.</summary>
    private async Task<AccountState> StateAsync(
        ChartOfAccounts account, LinkedPartyDto? party, bool parentIsActive, CancellationToken cancellationToken)
    {
        var prefix = account.CodeSortKey + ".";
        var totals = await context.journalEntriesDetails.AsNoTracking()
            .Where(d => d.JournalEntry.Status == JournalEntryStatus.Posted
                && (d.AccountId == account.Id || d.Account.CodeSortKey.StartsWith(prefix)))
            .GroupBy(_ => 1)
            .Select(g => new { Debit = g.Sum(d => d.Debit), Credit = g.Sum(d => d.Credit) })
            .FirstOrDefaultAsync(cancellationToken);
        var balance = totals is null
            ? 0m
            : AccountBalanceCalculator.NormalBalance(account.Type.Nature(account.SystemCode), totals.Debit, totals.Credit);

        var hasLines = await context.journalEntriesDetails.AnyAsync(d => d.AccountId == account.Id, cancellationToken);
        var hasActiveChildren = await context.Accounts.AnyAsync(a => a.ParentAccountId == account.Id && a.IsActive, cancellationToken);

        return new AccountState(
            account.SystemCode, account.IsActive, account.IsLeaf, hasLines, party is not null,
            balance, hasActiveChildren, parentIsActive);
    }

    /// <summary>The customer, supplier or rep that owns the account, if any.</summary>
    private async Task<LinkedPartyDto?> LinkedPartyAsync(int accountId, CancellationToken cancellationToken)
    {
        var customer = await context.Customers.AsNoTracking()
            .Where(c => c.AccountId == accountId)
            .Select(c => new { c.Id, c.User.FullName })
            .FirstOrDefaultAsync(cancellationToken);
        if (customer is not null)
            return new LinkedPartyDto("Customer", customer.Id.ToString(CultureInfo.InvariantCulture), customer.FullName);

        var supplier = await context.Suppliers.AsNoTracking()
            .Where(s => s.AccountId == accountId)
            .Select(s => new { s.Id, s.Name })
            .FirstOrDefaultAsync(cancellationToken);
        if (supplier is not null)
            return new LinkedPartyDto("Supplier", supplier.Id.ToString(CultureInfo.InvariantCulture), supplier.Name);

        var rep = await context.Representatives.AsNoTracking()
            .Where(r => r.CustodyAccountId == accountId)
            .Select(r => new { Code = r.RepresentativesCode ?? string.Empty, Name = r.User != null ? r.User.FullName : string.Empty })
            .FirstOrDefaultAsync(cancellationToken);
        return rep is null ? null : new LinkedPartyDto("Representative", rep.Code, rep.Name);
    }

    private Task<bool> NameTakenAsync(int parentId, string nameAr, int? exceptId, CancellationToken cancellationToken)
        => context.Accounts.AnyAsync(
            a => a.ParentAccountId == parentId && a.NameAr == nameAr && (exceptId == null || a.Id != exceptId),
            cancellationToken);

    /// <summary>
    /// An account whose code starts with <paramref name="term"/> or whose name holds it, or one under any of
    /// <paramref name="prefixes"/> (a matched parent's sort key + «.»), as one SQL condition.
    /// </summary>
    private static Expression<Func<ChartOfAccounts, bool>> MatchesOrIsUnder(string term, IEnumerable<string> prefixes)
    {
        Expression<Func<ChartOfAccounts, bool>> matches =
            a => a.AccountCode.StartsWith(term) || a.NameAr.Contains(term) || (a.NameEn != null && a.NameEn.Contains(term));
        var account = matches.Parameters[0];
        var body = matches.Body;
        var startsWith = typeof(string).GetMethod(nameof(string.StartsWith), [typeof(string)])!;
        var sortKey = Expression.Property(account, nameof(ChartOfAccounts.CodeSortKey));
        foreach (var prefix in prefixes)
            body = Expression.OrElse(body, Expression.Call(sortKey, startsWith, Expression.Constant(prefix)));
        return Expression.Lambda<Func<ChartOfAccounts, bool>>(body, account);
    }

    private Task<string?> SortKeyOfAsync(SystemAccountCode code, CancellationToken cancellationToken)
        => context.Accounts.Where(a => a.SystemCode == code).Select(a => a.CodeSortKey).FirstOrDefaultAsync(cancellationToken);

    private string? SystemNote(SystemAccountCode? code)
    {
        if (code is not { } systemCode)
            return null;
        var key = $"Account.SystemNote.{systemCode}";
        var text = localization.Resolve(key);
        return text == key ? localization.Resolve("Account.SystemNote.Default") : text;
    }

    private string? AddChildReason(AddChildBlock block, ChartOfAccounts account, LinkedPartyDto? party) => block switch
    {
        AddChildBlock.None => null,
        AddChildBlock.Inactive => localization.Resolve("Account.ParentInactive"),
        AddChildBlock.ChildrenAreAutomatic => localization.Resolve("Account.ChildrenAreAutomatic",
            LocalizedNames.Pick(account.NameAr, account.NameEn, localization.CurrentLanguage), PartyWord(account.SystemCode)),
        AddChildBlock.LinkedToParty => localization.Resolve("Account.LinkedToParty", party!.Name),
        AddChildBlock.HasEntries => localization.Resolve("Account.AddChildBlocked.HasEntries"),
        _ => throw new ArgumentOutOfRangeException(nameof(block), block, null)
    };

    private string? DeactivateReason(DeactivateBlock block, AccountState state, LinkedPartyDto? party) => block switch
    {
        DeactivateBlock.None => null,
        DeactivateBlock.SystemAccount => localization.Resolve("Account.SystemLocked"),
        DeactivateBlock.LinkedToParty => localization.Resolve("Account.LinkedToParty", party!.Name),
        DeactivateBlock.HasBalance => localization.Resolve("Account.HasBalance", Money(state.Balance)),
        DeactivateBlock.HasActiveChildren => localization.Resolve("Account.HasActiveChildren"),
        _ => throw new ArgumentOutOfRangeException(nameof(block), block, null)
    };

    /// <summary>«عميل» / «مورد» / «مندوب» for the parent whose children come with that party.</summary>
    private string PartyWord(SystemAccountCode? parent) => localization.Resolve(parent switch
    {
        SystemAccountCode.SuppliersParent => "Account.PartyKind.Supplier",
        SystemAccountCode.RepCustody => "Account.PartyKind.Representative",
        _ => "Account.PartyKind.Customer"
    });

    private ExportColumn Column(string key) => new(
        localization.Resolve($"Account.Column.{key}"),
        key == AccountTreeColumns.Balance ? ExportColumnKind.Money : ExportColumnKind.Text);

    private object? Cell(TreeRow row, string key, string language) => key switch
    {
        AccountTreeColumns.Code => row.Code,
        AccountTreeColumns.Name => new string(' ', Depth(row.Code) * IndentPerLevel) + LocalizedNames.Pick(row.NameAr, row.NameEn, language),
        AccountTreeColumns.Type => localization.Resolve($"Account.Type.{row.Type}"),
        AccountTreeColumns.Balance => row.Balance,
        AccountTreeColumns.IsActive => localization.Resolve(row.IsActive ? "Account.Status.Active" : "Account.Status.Inactive"),
        _ => null
    };

    private static bool Matches(TreeRow row, string term)
        => row.Code.StartsWith(term, StringComparison.Ordinal)
           || row.NameAr.Contains(term, StringComparison.OrdinalIgnoreCase)
           || (row.NameEn?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false);

    /// <summary>The matches and every parent above them, so the way to each match shows.</summary>
    private static HashSet<int> WithAncestors(HashSet<int> matches, List<TreeRow> rows)
    {
        var parentOf = rows.ToDictionary(r => r.Id, r => r.ParentId);
        var shown = new HashSet<int>(matches);
        foreach (var id in matches)
        {
            var current = parentOf[id];
            while (current is { } parentId && shown.Add(parentId))
                current = parentOf.GetValueOrDefault(parentId);
        }
        return shown;
    }

    private static int Depth(string code) => code.Count(c => c == '.');

    private static string Money(decimal amount) => amount.ToString("N2", CultureInfo.InvariantCulture);

    /// <summary>One account of a form's list.</summary>
    private sealed record LookupRow(int Id, string Code, string SortKey, string NameAr, string? NameEn, AccountKind Kind);

    /// <summary>One account in the tree, with its balance rolled up from its sub-accounts.</summary>
    private sealed class TreeRow
    {
        public int Id { get; init; }
        public int? ParentId { get; init; }
        public string Code { get; init; } = string.Empty;
        public string NameAr { get; init; } = string.Empty;
        public string? NameEn { get; init; }
        public AccountTypes Type { get; init; }
        public AccountKind Kind { get; init; }
        public bool IsLeaf { get; init; }
        public bool IsActive { get; init; }
        public SystemAccountCode? SystemCode { get; init; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public decimal Balance { get; set; }
    }

    private sealed class StatementScope
    {
        public int Id { get; init; }
        public string Code { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public AccountNature Nature { get; init; }
        public bool IsLeaf { get; init; }
        public string SubtreePrefix { get; init; } = string.Empty;
        public DateOnly From { get; init; }
        public DateOnly To { get; init; }
        public decimal Opening { get; set; }
        public decimal TotalDebit { get; set; }
        public decimal TotalCredit { get; set; }
    }

    /// <summary>A row of the statement query; the names match its columns.</summary>
    private sealed class StatementSqlRow
    {
        public int LineId { get; init; }
        public int EntryId { get; init; }
        public string? EntryNumber { get; init; }
        public DateTime EntryDate { get; init; }
        public byte? SourceType { get; init; }
        public int? SourceId { get; init; }
        public string AccountCode { get; init; } = string.Empty;
        public string NameAr { get; init; } = string.Empty;
        public string? NameEn { get; init; }
        public string? Description { get; init; }
        public decimal Debit { get; init; }
        public decimal Credit { get; init; }
        public decimal RunningNet { get; init; }
    }
}
