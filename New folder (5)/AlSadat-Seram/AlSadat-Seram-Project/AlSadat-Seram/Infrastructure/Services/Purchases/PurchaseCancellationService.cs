using Application.Common;
using Application.DTOs.Audit;
using Application.DTOs.FinanceDtos.Posting;
using Application.DTOs.Inventory;
using Application.DTOs.Purchases;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Finance;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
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

/// <inheritdoc cref="IPurchaseCancellationService" />
public sealed class PurchaseCancellationService(
    AppDbContext context,
    IStockLedger ledger,
    IJournalPostingService journal,
    IAuditTrail auditTrail,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    TimeProvider timeProvider) : IPurchaseCancellationService
{
    /// <summary>Returned when the reason is missing.</summary>
    public const string ReasonRequired = "Purchase.CancelReasonRequired";

    /// <summary>Returned when a request waits for an answer.</summary>
    public const string CancelPending = "Purchase.CancelPending";

    private const string NotFound = "Purchase.NotFound";
    private const string DifferenceDescriptionFormat = "فرق تكلفة إلغاء فاتورة شراء {0}";

    /// <inheritdoc />
    public async Task<Result<CancelledPurchaseInvoiceDto>> CancelAsync(int id, string? reason, CancellationToken cancellationToken = default)
    {
        if (ApprovalRules.NormalizeReason(reason) is not { } clean)
            return Result<CancelledPurchaseInvoiceDto>.FailureKey(ReasonRequired);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = await CancelInTransactionAsync(id, clean, cancellationToken);
        if (result.IsSuccess)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <inheritdoc />
    public async Task<Result<CancelledPurchaseInvoiceDto>> CancelInTransactionAsync(int id, string reason, CancellationToken cancellationToken = default)
    {
        await PurchaseLocks.InvoiceAsync(context, id, cancellationToken);
        var refusals = await RefusalsAsync([id], cancellationToken);
        if (!refusals.TryGetValue(id, out var refusal))
            return Result<CancelledPurchaseInvoiceDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (refusal is not null)
            return Result<CancelledPurchaseInvoiceDto>.FailureKey(refusal.MessageKey, HttpStatusCode.Conflict, refusal.Args);
        // An approved request isn't pending any more, so this only stops a direct cancellation next to a waiting request.
        if (await context.ApprovalRequests.AnyAsync(
                a => a.Type == ApprovalType.PurchaseInvoiceCancel && a.SubjectId == id && a.Status == ApprovalStatus.Pending, cancellationToken))
            return Result<CancelledPurchaseInvoiceDto>.FailureKey(CancelPending, HttpStatusCode.Conflict);

        var invoice = await context.PurchaseInvoices.FirstAsync(i => i.Id == id, cancellationToken);
        var received = await Received([id]).OrderBy(r => r.WarehouseId).ThenBy(r => r.ProductId).ToListAsync(cancellationToken);
        var moved = await ledger.ApplyAsync(new StockMovementBatch(DocumentType.PurchaseInvoice, id, invoice.Number!,
            [.. received.Select(r => new StockMovementLine(r.ProductId, r.WarehouseId, StockMovementType.Cancellation, -r.Quantity))]), cancellationToken);
        if (!moved.IsSuccess)
            return Result<CancelledPurchaseInvoiceDto>.FailureFrom(moved);

        var today = CompanyClock.Now(timeProvider).Date;
        var reversal = await journal.ReverseAsync(invoice.JournalEntryId!.Value, today, reason, cancellationToken);
        if (!reversal.IsSuccess)
            return Result<CancelledPurchaseInvoiceDto>.FailureFrom(reversal);

        // The goods left at today's average, the reversal took out what they were bought at.
        var cost = decimal.Round(received.Zip(moved.Data!, (r, m) => r.Quantity * m.UnitCost).Sum(), PurchaseTotals.MoneyDecimals, MidpointRounding.AwayFromZero);
        if (await PostDifferenceAsync(invoice, invoice.NetAmount - cost, today, cancellationToken) is { } failure)
            return failure;

        invoice.Status = PurchaseInvoiceStatus.Cancelled;
        invoice.CancelledAt = timeProvider.GetUtcNow().UtcDateTime;
        invoice.CancelledBy = currentUser.UserId;
        invoice.CancelReason = reason;
        auditTrail.Record(new AuditEvent(AuditAreas.Purchases, "Audit.PurchaseCancelled", nameof(PurchaseInvoice),
            id.ToString(CultureInfo.InvariantCulture), invoice.Number, reason));
        await context.SaveChangesAsync(cancellationToken);

        var result = Result<CancelledPurchaseInvoiceDto>.SuccessKey("Purchase.Cancelled", new CancelledPurchaseInvoiceDto(reversal.Data!.EntryNumber));
        result.MessageArgs = [invoice.Number!];
        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, PurchaseCancelRefusal?>> RefusalsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var statuses = await context.PurchaseInvoices
            .Where(i => ids.Contains(i.Id))
            .Select(i => new { i.Id, i.Status })
            .ToListAsync(cancellationToken);
        var confirmed = statuses.Where(i => i.Status == PurchaseInvoiceStatus.Confirmed).Select(i => i.Id).ToList();
        // What went back is no longer there to take out; a cancelled or draft return doesn't count (contract M6 §1.6).
        var withReturns = (await context.PurchaseReturns
                .Where(r => confirmed.Contains(r.PurchaseInvoiceId) && r.Status == PurchaseReturnStatus.Confirmed)
                .Select(r => r.PurchaseInvoiceId)
                .ToListAsync(cancellationToken))
            .ToHashSet();
        var received = await Received(confirmed).ToListAsync(cancellationToken);

        var warehouseIds = received.Select(r => r.WarehouseId).Distinct().ToList();
        var productIds = received.Select(r => r.ProductId).Distinct().ToList();
        var warehouses = await context.Warehouses
            .Where(w => warehouseIds.Contains(w.Id))
            .Select(w => new
            {
                w.Id,
                State = new WarehouseState(w.NameAr, w.NameEn, w.Status,
                    context.StockCounts.Where(c => c.WarehouseId == w.Id && c.Status == StockCountStatus.InProgress).Select(c => c.Number).FirstOrDefault())
            })
            .ToDictionaryAsync(w => w.Id, w => w.State, cancellationToken);
        var products = await context.Products
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new { p.Id, p.NameAr, p.NameEn })
            .ToDictionaryAsync(p => p.Id, p => LocalizedNames.Pick(p.NameAr, p.NameEn, language), cancellationToken);
        var stocks = await context.Stocks
            .Where(s => warehouseIds.Contains(s.WarehouseId) && productIds.Contains(s.ProductId))
            .Select(s => new { s.WarehouseId, s.ProductId, s.Quantity })
            .ToDictionaryAsync(s => (s.WarehouseId, s.ProductId), s => s.Quantity, cancellationToken);

        PurchaseCancelRefusal? RefusalOf(ReceivedStock r)
        {
            var warehouse = warehouses[r.WarehouseId];
            if (warehouse.Refusal(language) is { } blocked)
                return new PurchaseCancelRefusal(blocked.Key, blocked.Args);
            var available = stocks.GetValueOrDefault((r.WarehouseId, r.ProductId));
            return available < r.Quantity
                ? new PurchaseCancelRefusal("Purchase.CancelInsufficient", [products[r.ProductId], warehouse.Name(language), Quantities.Format(available)])
                : null;
        }

        var byInvoice = received.ToLookup(r => r.InvoiceId);
        return statuses.ToDictionary(
            i => i.Id,
            i =>
            {
                if (i.Status != PurchaseInvoiceStatus.Confirmed)
                    return new PurchaseCancelRefusal("Purchase.NotConfirmed", []);
                return withReturns.Contains(i.Id)
                    ? new PurchaseCancelRefusal("Purchase.HasReturns", [])
                    : byInvoice[i.Id].OrderBy(r => r.WarehouseId).ThenBy(r => r.ProductId).Select(RefusalOf).FirstOrDefault(r => r is not null);
            });
    }

    /// <summary>What each warehouse received of each product; a product on several lines is one row.</summary>
    private IQueryable<ReceivedStock> Received(IReadOnlyCollection<int> invoiceIds)
        => context.PurchaseInvoiceReceipts
            .Where(r => invoiceIds.Contains(r.Line.PurchaseInvoiceId))
            .GroupBy(r => new { r.Line.PurchaseInvoiceId, r.WarehouseId, r.Line.ProductId })
            .Select(g => new ReceivedStock
            {
                InvoiceId = g.Key.PurchaseInvoiceId, WarehouseId = g.Key.WarehouseId, ProductId = g.Key.ProductId, Quantity = g.Sum(r => r.Quantity)
            });

    /// <summary>
    /// A second entry for the gap between what the supplier's account gives back and what the goods cost (contract
    /// M6 §1.6, §1.8): above zero is a gain. The reversal itself stays an exact mirror (D37).
    /// </summary>
    private async Task<Result<CancelledPurchaseInvoiceDto>?> PostDifferenceAsync(
        PurchaseInvoice invoice, decimal difference, DateTime today, CancellationToken cancellationToken)
    {
        if (difference == 0)
            return null;

        var (debit, credit) = difference > 0
            ? (SystemAccountCode.Inventory, SystemAccountCode.PurchaseReturnDifferences)
            : (SystemAccountCode.PurchaseReturnDifferences, SystemAccountCode.Inventory);
        var amount = Math.Abs(difference);
        var posted = await journal.PostAsync(new JournalDraft(
            today,
            string.Format(CultureInfo.InvariantCulture, DifferenceDescriptionFormat, invoice.Number),
            JournalSourceType.PurchaseInvoice,
            invoice.Id,
            [JournalDraftLine.DebitTo(debit, amount), JournalDraftLine.CreditTo(credit, amount)]), cancellationToken);
        return posted.IsSuccess ? null : Result<CancelledPurchaseInvoiceDto>.FailureFrom(posted);
    }

    private sealed class ReceivedStock
    {
        public required int InvoiceId { get; init; }
        public required int WarehouseId { get; init; }
        public required int ProductId { get; init; }
        public required decimal Quantity { get; init; }
    }
}
