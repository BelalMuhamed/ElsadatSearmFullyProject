using Application.Common;
using Application.DTOs.Audit;
using Application.DTOs.FinanceDtos.Posting;
using Application.DTOs.Inventory;
using Application.DTOs.Notifications;
using Application.DTOs.Purchases;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Finance;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Notifications;
using Application.Services.contract.Numbering;
using Application.Services.contract.Purchases;
using Domain.Common;
using Domain.Entities.Purchases;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Infrastructure.Services.Inventory;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;

namespace Infrastructure.Services.Purchases;

/// <inheritdoc cref="IPurchaseConfirmationService" />
public sealed class PurchaseConfirmationService(
    AppDbContext context,
    IPurchaseInvoiceService invoices,
    IStockLedger ledger,
    IJournalPostingService journal,
    IDocumentNumberService numbers,
    INotificationPublisher notifications,
    IAuditTrail auditTrail,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    TimeProvider timeProvider) : IPurchaseConfirmationService
{
    private const string EntryDescriptionFormat = "فاتورة شراء {0} · {1}";

    /// <inheritdoc />
    public async Task<Result<PurchaseConfirmPreviewDto>> PreviewAsync(int id, PurchaseReceiptsRequest request, CancellationToken cancellationToken = default)
    {
        var invoice = await LoadAsync(context.PurchaseInvoices.AsNoTracking(), id, cancellationToken);
        var receipts = request.Shares();
        if (Refusal(invoice, receipts) is { } refusal)
            return Fail<PurchaseConfirmPreviewDto>(refusal);

        var lines = Receivable(invoice!);
        var costed = PurchaseReceiving.Cost(lines, receipts);
        var warehouses = await WarehousesAsync(costed, cancellationToken);
        if (warehouses is null)
            return Result<PurchaseConfirmPreviewDto>.FailureKey("Warehouse.NotFound", HttpStatusCode.NotFound);

        var lineDtos = invoice!.Lines
            .OrderBy(l => l.Id)
            .Select(l =>
            {
                var allocated = PurchaseReceiving.Allocated(l.Id, receipts);
                return new PurchaseConfirmLineDto(l.Id, l.ProductId, ProductName(l), l.Product.Code, l.Quantity, allocated, l.Quantity - allocated,
                    PurchaseTotals.UnitCost(l.NetAmount, l.Quantity));
            })
            .ToList();
        var isComplete = lineDtos.TrueForAll(l => l.Remaining == 0);
        var duplicate = await invoices.SupplierNumberAsync(invoice.SupplierId, invoice.SupplierInvoiceNumber, id, cancellationToken);
        return Result<PurchaseConfirmPreviewDto>.Success(new PurchaseConfirmPreviewDto(
            isComplete,
            lineDtos,
            await StockPreviewAsync(costed, warehouses, cancellationToken),
            isComplete && invoice.TotalAmount > 0 ? await EntryPreviewAsync(invoice, costed, warehouses, cancellationToken) : null,
            duplicate.Data));
    }

    /// <inheritdoc />
    public async Task<Result<ConfirmedPurchaseInvoiceDto>> ConfirmAsync(int id, ConfirmPurchaseInvoiceRequest request, CancellationToken cancellationToken = default)
    {
        if (!RowVersions.TryRead(request.RowVersion, out var rowVersion))
            return Result<ConfirmedPurchaseInvoiceDto>.ValidationFailure(new Dictionary<string, string[]> { ["rowVersion"] = [ErrorCodes.InvalidBody] });

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await PurchaseLocks.InvoiceAsync(context, id, cancellationToken);
        var invoice = await LoadAsync(context.PurchaseInvoices, id, cancellationToken);
        var receipts = request.Shares();
        if ((Refusal(invoice, receipts) ?? ConfirmRefusal(invoice!, receipts)) is { } refusal)
            return Fail<ConfirmedPurchaseInvoiceDto>(refusal);

        var costed = PurchaseReceiving.Cost(Receivable(invoice!), receipts);
        var warehouses = await WarehousesAsync(costed, cancellationToken);
        if (warehouses is null)
            return Result<ConfirmedPurchaseInvoiceDto>.FailureKey("Warehouse.NotFound", HttpStatusCode.NotFound);

        var number = await SaveConfirmedAsync(invoice!, rowVersion, costed, cancellationToken);
        var moved = await ledger.ApplyAsync(new StockMovementBatch(DocumentType.PurchaseInvoice, id, number,
            [.. costed.Select(r => new StockMovementLine(r.ProductId, r.WarehouseId, StockMovementType.Purchase, r.Quantity, r.UnitCost))]), cancellationToken);
        if (!moved.IsSuccess)
            return Result<ConfirmedPurchaseInvoiceDto>.FailureFrom(moved);

        var posted = await journal.PostAsync(new JournalDraft(
            CompanyClock.Now(timeProvider).Date,
            string.Format(CultureInfo.InvariantCulture, EntryDescriptionFormat, number, invoice!.Supplier.Name),
            JournalSourceType.PurchaseInvoice,
            id,
            EntryLines(invoice, costed, warehouses)), cancellationToken);
        if (!posted.IsSuccess)
            return Result<ConfirmedPurchaseInvoiceDto>.FailureFrom(posted);

        invoice.JournalEntryId = posted.Data!.Id;
        auditTrail.Record(new AuditEvent(AuditAreas.Purchases, "Audit.PurchaseConfirmed", nameof(PurchaseInvoice),
            id.ToString(CultureInfo.InvariantCulture), number));
        await context.SaveChangesAsync(cancellationToken);
        await NotifyKeepersAsync(invoice, number, costed, warehouses, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var result = Result<ConfirmedPurchaseInvoiceDto>.SuccessKey(
            "Purchase.Confirmed", new ConfirmedPurchaseInvoiceDto(id, number, posted.Data.EntryNumber));
        result.MessageArgs = [number];
        return result;
    }

    /// <summary>The invoice's own reasons against confirming, whatever the split; shared with its page. The lines need their products.</summary>
    internal static PurchaseRefusal? InvoiceRefusal(PurchaseInvoice invoice, string language)
    {
        if (invoice.Status != PurchaseInvoiceStatus.Draft)
            return new PurchaseRefusal("Purchase.NotDraft", HttpStatusCode.Conflict);
        if (!invoice.Supplier.IsActive)
            return new PurchaseRefusal("Supplier.Inactive", HttpStatusCode.Conflict, invoice.Supplier.Name);
        if (invoice.Lines.Find(l => !l.Product.IsActive) is { } inactive)
            return new PurchaseRefusal("Product.Inactive", HttpStatusCode.Conflict,
                LocalizedNames.Pick(inactive.Product.NameAr, inactive.Product.NameEn, language));
        return invoice.TotalAmount == 0 ? new PurchaseRefusal("Purchase.ZeroTotal", HttpStatusCode.BadRequest) : null;
    }

    private static Task<PurchaseInvoice?> LoadAsync(IQueryable<PurchaseInvoice> source, int id, CancellationToken cancellationToken)
        => source
            .Include(i => i.Supplier)
            .Include(i => i.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    private static List<ReceivableLine> Receivable(PurchaseInvoice invoice)
        => invoice.Lines.ConvertAll(l => new ReceivableLine(l.Id, l.ProductId, l.Quantity, l.NetAmount));

    /// <summary>What refuses the preview and the confirmation alike.</summary>
    private PurchaseRefusal? Refusal(PurchaseInvoice? invoice, List<ReceiptShare> receipts)
    {
        if (invoice is null)
            return new PurchaseRefusal("Purchase.NotFound", HttpStatusCode.NotFound);
        if (invoice.Status != PurchaseInvoiceStatus.Draft)
            return new PurchaseRefusal("Purchase.NotDraft", HttpStatusCode.Conflict);

        return PurchaseReceiving.ProblemOf(Receivable(invoice), receipts) switch
        {
            null => null,
            (ReceivingProblem.InvalidQuantity, _) => new PurchaseRefusal(PurchaseDraftRules.InvalidQuantity, HttpStatusCode.BadRequest),
            // Saving a draft replaces its lines, so their ids only miss when someone saved it since.
            (ReceivingProblem.UnknownLine, _) => new PurchaseRefusal(ErrorCodes.ConcurrencyConflict, HttpStatusCode.Conflict),
            (ReceivingProblem.OverAllocated, var lineId) => new PurchaseRefusal("Purchase.OverAllocated", HttpStatusCode.BadRequest,
                ProductName(invoice.Lines.First(l => l.Id == lineId))),
            var other => throw new InvalidOperationException($"Unknown receiving problem {other}.")
        };
    }

    private PurchaseRefusal? ConfirmRefusal(PurchaseInvoice invoice, List<ReceiptShare> receipts)
    {
        if (InvoiceRefusal(invoice, localization.CurrentLanguage) is { } refusal)
            return refusal;

        var missing = invoice.Lines.OrderBy(l => l.Id).FirstOrDefault(l => PurchaseReceiving.Allocated(l.Id, receipts) < l.Quantity);
        return missing is null
            ? null
            : new PurchaseRefusal("Purchase.NotFullyReceived", HttpStatusCode.Conflict,
                ProductName(missing), Quantities.Format(missing.Quantity - PurchaseReceiving.Allocated(missing.Id, receipts)));
    }

    /// <summary>Takes the number and saves the invoice as confirmed with its receipts; a stale version stops here (D33).</summary>
    private async Task<string> SaveConfirmedAsync(
        PurchaseInvoice invoice, byte[] rowVersion, IReadOnlyList<CostedReceipt> costed, CancellationToken cancellationToken)
    {
        context.Entry(invoice).Property(i => i.RowVersion).OriginalValue = rowVersion;
        invoice.Number = await numbers.NextAsync(DocumentType.PurchaseInvoice, cancellationToken);
        invoice.Status = PurchaseInvoiceStatus.Confirmed;
        invoice.ConfirmedAt = timeProvider.GetUtcNow().UtcDateTime;
        invoice.ConfirmedBy = currentUser.UserId;
        context.PurchaseInvoiceReceipts.AddRange(costed.Select(r => new PurchaseInvoiceReceipt
        {
            PurchaseInvoiceLineId = r.LineId, WarehouseId = r.WarehouseId, Quantity = r.Quantity
        }));
        await context.SaveChangesAsync(cancellationToken);
        return invoice.Number;
    }

    /// <summary>Debit the stock per warehouse and the purchase VAT, credit the supplier (contract M6 §1.5). A zero line is left out.</summary>
    private static List<JournalDraftLine> EntryLines(
        PurchaseInvoice invoice, IReadOnlyList<CostedReceipt> costed, Dictionary<int, WarehouseRow> warehouses)
    {
        var lines = costed
            .GroupBy(r => r.WarehouseId)
            .OrderBy(g => g.Key)
            .Select(g => (g.Key, Amount: g.Sum(r => r.Amount)))
            .Where(w => w.Amount > 0)
            .Select(w => JournalDraftLine.DebitTo(SystemAccountCode.Inventory, w.Amount, warehouses[w.Key].State.NameAr))
            .ToList();
        if (invoice.VatAmount > 0)
            lines.Add(JournalDraftLine.DebitTo(SystemAccountCode.PurchaseVat, invoice.VatAmount));
        lines.Add(JournalDraftLine.CreditTo(invoice.Supplier.AccountId, invoice.TotalAmount));
        return lines;
    }

    private async Task<PurchaseEntryPreviewDto> EntryPreviewAsync(
        PurchaseInvoice invoice, IReadOnlyList<CostedReceipt> costed, Dictionary<int, WarehouseRow> warehouses, CancellationToken cancellationToken)
    {
        var lines = EntryLines(invoice, costed, warehouses);
        var codes = lines.Select(l => l.SystemAccount).OfType<SystemAccountCode>().Distinct().ToList();
        var accounts = await context.Accounts
            .AsNoTracking()
            .Where(a => a.Id == invoice.Supplier.AccountId || (a.SystemCode != null && codes.Contains(a.SystemCode.Value)))
            .Select(a => new { a.Id, a.SystemCode, a.NameAr, a.NameEn })
            .ToListAsync(cancellationToken);
        return new PurchaseEntryPreviewDto(
            lines.ConvertAll(l =>
            {
                var account = accounts.Single(a => l.SystemAccount is { } code ? a.SystemCode == code : a.Id == l.AccountId);
                return new PurchaseEntryLineDto(LocalizedNames.Pick(account.NameAr, account.NameEn, localization.CurrentLanguage),
                    l.Description, l.Debit > 0 ? l.Debit : null, l.Credit > 0 ? l.Credit : null);
            }),
            lines.Sum(l => l.Debit),
            lines.Sum(l => l.Credit));
    }

    /// <summary>The warehouses of the split, or null when one doesn't exist.</summary>
    private async Task<Dictionary<int, WarehouseRow>?> WarehousesAsync(IReadOnlyList<CostedReceipt> costed, CancellationToken cancellationToken)
    {
        var ids = costed.Select(r => r.WarehouseId).Distinct().ToList();
        var rows = await context.Warehouses
            .AsNoTracking()
            .Where(w => ids.Contains(w.Id))
            .Select(w => new WarehouseRow(
                w.Id,
                new WarehouseState(w.NameAr, w.NameEn, w.Status,
                    context.StockCounts.Where(c => c.WarehouseId == w.Id && c.Status == StockCountStatus.InProgress).Select(c => c.Number).FirstOrDefault()),
                context.Users.Where(u => w.Keepers.Any(k => k.UserId == u.Id)).Select(u => u.FullName).ToList()))
            .ToDictionaryAsync(w => w.Id, cancellationToken);
        return rows.Count == ids.Count ? rows : null;
    }

    /// <summary>Runs the ledger's own formula, in its order, on the current balances.</summary>
    private async Task<IReadOnlyList<PurchaseConfirmWarehouseDto>> StockPreviewAsync(
        IReadOnlyList<CostedReceipt> costed, Dictionary<int, WarehouseRow> warehouses, CancellationToken cancellationToken)
    {
        var warehouseIds = warehouses.Keys.ToList();
        var productIds = costed.Select(r => r.ProductId).Distinct().ToList();
        var stocks = await context.Stocks
            .AsNoTracking()
            .Where(s => warehouseIds.Contains(s.WarehouseId) && productIds.Contains(s.ProductId))
            .ToDictionaryAsync(s => (s.WarehouseId, s.ProductId), s => (s.Quantity, s.AvgCost), cancellationToken);

        return costed
            .GroupBy(r => r.WarehouseId)
            .OrderBy(g => g.Key)
            .Select(warehouse =>
            {
                var state = warehouses[warehouse.Key].State;
                var blocked = state.Refusal(localization.CurrentLanguage);
                return new PurchaseConfirmWarehouseDto(
                    warehouse.Key,
                    state.Name(localization.CurrentLanguage),
                    warehouses[warehouse.Key].Keepers,
                    blocked is null ? null : localization.Resolve(blocked.Key, blocked.Args),
                    warehouse.GroupBy(r => r.ProductId).Select(product =>
                    {
                        var before = stocks.GetValueOrDefault((warehouse.Key, product.Key));
                        var after = before;
                        foreach (var receipt in product)
                            after = (after.Quantity + receipt.Quantity,
                                StockMovementCalculator.AverageCostAfter(after.Quantity, after.AvgCost, receipt.Quantity, receipt.UnitCost));
                        return new PurchaseConfirmStockDto(product.Key, after.Quantity - before.Quantity, before.Quantity, after.Quantity,
                            before.AvgCost, decimal.Round(after.AvgCost, PurchaseTotals.UnitCostDecimals, MidpointRounding.AwayFromZero));
                    }).ToList());
            })
            .ToList();
    }

    /// <summary>«استلام PUR-0216 في السادات: 3 صنف · 60 قطعة» to each warehouse's keepers, with its share only (D150).</summary>
    private async Task NotifyKeepersAsync(
        PurchaseInvoice invoice, string number, IReadOnlyList<CostedReceipt> costed, Dictionary<int, WarehouseRow> warehouses, CancellationToken cancellationToken)
    {
        foreach (var share in costed.GroupBy(r => r.WarehouseId))
        {
            var keepers = await context.WarehouseKeepers.OfAsync(share.Key, cancellationToken);
            if (keepers.Count == 0)
                continue;

            await notifications.PublishAsync(new NotificationMessage(
                NotificationType.PurchaseReceived,
                "Notification.PurchaseReceived",
                [
                    NotificationArg.Of(number),
                    NotificationArg.Of(warehouses[share.Key].State.NameAr),
                    NotificationArg.Of(share.Select(r => r.ProductId).Distinct().Count().ToString(CultureInfo.InvariantCulture)),
                    NotificationArg.Of(Quantities.Format(share.Sum(r => r.Quantity)))
                ],
                NotificationLinks.PurchaseReceipt,
                string.Create(CultureInfo.InvariantCulture, $"{invoice.Id}-{share.Key}")), keepers, cancellationToken);
        }
    }

    private string ProductName(PurchaseInvoiceLine line)
        => LocalizedNames.Pick(line.Product.NameAr, line.Product.NameEn, localization.CurrentLanguage);

    private static Result<T> Fail<T>(PurchaseRefusal refusal) => Result<T>.FailureKey(refusal.Key, refusal.Status, refusal.Args);

    private sealed record WarehouseRow(int Id, WarehouseState State, List<string> Keepers);
}

/// <summary>Why an invoice is refused: the message key, its status code and its arguments.</summary>
internal sealed record PurchaseRefusal(string Key, HttpStatusCode Status, params object[] Args);
