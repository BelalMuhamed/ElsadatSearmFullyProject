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

/// <inheritdoc cref="IPurchaseReturnService" />
public sealed class PurchaseReturnService(
    AppDbContext context,
    IStockLedger ledger,
    IJournalPostingService journal,
    IDocumentNumberService numbers,
    INotificationPublisher notifications,
    IAuditTrail auditTrail,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    TimeProvider timeProvider) : IPurchaseReturnService
{
    private const string NotFound = "PurchaseReturn.NotFound";
    private const string NotDraft = "PurchaseReturn.NotDraft";
    private const string EntryDescriptionFormat = "مرتجع شراء {0} على {1} · {2}";

    /// <inheritdoc />
    public async Task<Result<ReturnableInvoiceDto>> ReturnableAsync(int invoiceId, CancellationToken cancellationToken = default)
    {
        var source = await PurchaseReturnChecks.LoadAsync(context, invoiceId, cancellationToken);
        if (PurchaseReturnChecks.InvoiceRefusal(source) is { } refusal)
            return refusal.ToResult<ReturnableInvoiceDto>();

        var invoice = source!.Invoice;
        var productIds = source.Lines.Select(l => l.ProductId).Distinct().ToList();
        var stocks = await context.Stocks
            .AsNoTracking()
            .Where(s => productIds.Contains(s.ProductId) && s.Quantity > 0)
            .Select(s => new { s.ProductId, s.WarehouseId, s.Quantity })
            .ToListAsync(cancellationToken);
        var warehouses = await PurchaseReturnChecks.WarehousesAsync(context, stocks.Select(s => s.WarehouseId).Distinct().ToList(), cancellationToken);
        var receivedIn = (await context.PurchaseInvoiceReceipts
                .Where(r => r.Line.PurchaseInvoiceId == invoiceId)
                .Select(r => new { r.PurchaseInvoiceLineId, r.WarehouseId })
                .ToListAsync(cancellationToken))
            .Select(r => (r.PurchaseInvoiceLineId, r.WarehouseId))
            .ToHashSet();

        var language = localization.CurrentLanguage;
        var byId = invoice.Lines.ToDictionary(l => l.Id);
        var lines = source.Lines.Select(line =>
        {
            // The order to take from (D172): where the line was received, then where there is most of it.
            var holding = stocks
                .Where(s => s.ProductId == line.ProductId)
                .Select(s =>
                {
                    var blocked = warehouses[s.WarehouseId].Refusal(language);
                    return new ReturnableWarehouseDto(s.WarehouseId, warehouses[s.WarehouseId].Name(language), s.Quantity,
                        blocked is null ? null : localization.Resolve(blocked.Key, blocked.Args));
                })
                .OrderBy(w => w.BlockedReason is not null)
                .ThenByDescending(w => receivedIn.Contains((line.LineId, w.Id)))
                .ThenByDescending(w => w.Available)
                .ThenBy(w => w.Id)
                .ToList();
            var max = Math.Min(line.Left, holding.Where(w => w.BlockedReason is null).Sum(w => w.Available));
            var product = byId[line.LineId].Product;
            return new ReturnableLineDto(
                line.LineId, line.ProductId, product.Code, LocalizedNames.Pick(product.NameAr, product.NameEn, language),
                line.Quantity, line.ReturnedQuantity, max, PurchaseTotals.UnitCost(line.NetAmount, line.Quantity),
                BlockedReason(line, max, holding), holding);
        }).ToList();

        return Result<ReturnableInvoiceDto>.Success(new ReturnableInvoiceDto(
            invoiceId, invoice.Number!, invoice.SupplierId, invoice.Supplier.Name, invoice.VatRate, lines));
    }

    /// <inheritdoc />
    public async Task<Result<PurchaseReturnPreviewDto>> PreviewAsync(SavePurchaseReturnRequest request, CancellationToken cancellationToken = default)
    {
        var (refusal, found) = await PurchaseReturnChecks.CheckAsync(
            context, localization.CurrentLanguage, request.PurchaseInvoiceId!.Value, request.Shares(), cancellationToken);
        if (refusal is not null)
            return refusal.ToResult<PurchaseReturnPreviewDto>();

        var totals = found!.Totals;
        if (!CanSeeCost(currentUser))
            return Result<PurchaseReturnPreviewDto>.Success(new PurchaseReturnPreviewDto(totals.NetAmount, totals.VatAmount, totals.TotalAmount, null, null));

        var costs = totals.Costs(found.UnitCosts);
        return Result<PurchaseReturnPreviewDto>.Success(new PurchaseReturnPreviewDto(
            totals.NetAmount, totals.VatAmount, totals.TotalAmount,
            Difference(totals, costs),
            await PurchaseEntryPreview.OfAsync(context, EntryLines(found, costs), localization.CurrentLanguage, cancellationToken)));
    }

    /// <inheritdoc />
    public async Task<Result<SavedPurchaseReturnDto>> CreateAsync(SavePurchaseReturnRequest request, CancellationToken cancellationToken = default)
    {
        if (RequestRefusal(request, out var reason) is { } invalid)
            return invalid;

        var invoiceId = request.PurchaseInvoiceId!.Value;
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await PurchaseLocks.InvoiceAsync(context, invoiceId, cancellationToken);
        var (refusal, found) = await PurchaseReturnChecks.CheckAsync(
            context, localization.CurrentLanguage, invoiceId, request.Shares(), cancellationToken);
        if (refusal is not null)
            return refusal.ToResult<SavedPurchaseReturnDto>();

        var draft = new PurchaseReturn { PurchaseInvoiceId = invoiceId };
        Apply(draft, reason, found!.Totals);
        context.PurchaseReturns.Add(draft);
        await context.SaveChangesAsync(cancellationToken);
        if (!request.Confirm)
            await NotifyConfirmersAsync(draft.Id, found.Invoice, cancellationToken);

        var result = request.Confirm ? await ConfirmAsync(draft, found, cancellationToken) : Saved(draft.Id);
        if (!result.IsSuccess)
            return result;
        await transaction.CommitAsync(cancellationToken);
        result.StatusCode = HttpStatusCode.Created;
        return result;
    }

    /// <inheritdoc />
    public async Task<Result<SavedPurchaseReturnDto>> UpdateAsync(int id, UpdatePurchaseReturnRequest request, CancellationToken cancellationToken = default)
    {
        if (!RowVersions.TryRead(request.RowVersion, out var rowVersion))
            return Invalid("rowVersion");
        if (RequestRefusal(request, out var reason) is { } invalid)
            return invalid;

        var invoiceId = await context.PurchaseReturns.Where(r => r.Id == id).Select(r => (int?)r.PurchaseInvoiceId).FirstOrDefaultAsync(cancellationToken);
        if (invoiceId is null)
            return Result<SavedPurchaseReturnDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (invoiceId != request.PurchaseInvoiceId)
            return Invalid("purchaseInvoiceId");

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await PurchaseLocks.InvoiceAsync(context, invoiceId.Value, cancellationToken);
        var draft = await context.PurchaseReturns.Include(r => r.Lines).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (draft is null)
            return Result<SavedPurchaseReturnDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (draft.Status != PurchaseReturnStatus.Draft)
            return Result<SavedPurchaseReturnDto>.FailureKey(NotDraft, HttpStatusCode.Conflict);
        var (refusal, found) = await PurchaseReturnChecks.CheckAsync(
            context, localization.CurrentLanguage, invoiceId.Value, request.Shares(), cancellationToken);
        if (refusal is not null)
            return refusal.ToResult<SavedPurchaseReturnDto>();

        context.Entry(draft).Property(r => r.RowVersion).OriginalValue = rowVersion;
        Apply(draft, reason, found!.Totals);
        // The row is written even when only the lines change, so its version guards those too.
        draft.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;
        await context.SaveChangesAsync(cancellationToken);

        var result = request.Confirm ? await ConfirmAsync(draft, found, cancellationToken) : Saved(id);
        if (result.IsSuccess)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <inheritdoc />
    public async Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var draft = await context.PurchaseReturns.Include(r => r.Lines).Include(r => r.PurchaseInvoice)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (draft is null)
            return Result<bool>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (draft.Status != PurchaseReturnStatus.Draft)
            return Result<bool>.FailureKey(NotDraft, HttpStatusCode.Conflict);

        // A draft has no number, so the log names its invoice.
        auditTrail.Record(new AuditEvent(AuditAreas.Purchases, "Audit.PurchaseReturnDraftDeleted", nameof(PurchaseReturn),
            id.ToString(CultureInfo.InvariantCulture), draft.PurchaseInvoice.Number,
            Changes: [new AuditFieldChange(nameof(PurchaseReturn.TotalAmount), draft.TotalAmount.ToString("N2", CultureInfo.InvariantCulture), null)]));
        context.PurchaseReturnLines.RemoveRange(draft.Lines);
        context.PurchaseReturns.Remove(draft);
        await context.SaveChangesAsync(cancellationToken);
        return Result<bool>.SuccessKey("PurchaseReturn.Deleted", true);
    }

    /// <summary>Average costs show to whoever may see them in stock, and to whoever confirms returns, as they answer for them (contract M6 §1.9).</summary>
    internal static bool CanSeeCost(ICurrentUserService user)
        => user.HasPermission(PurchasesPermissions.ReturnsConfirm) || user.HasPermission(InventoryPermissions.StockViewCost);

    /// <summary>Takes the number, moves the goods out, posts the entry and tells the keepers; the caller holds the invoice's lock.</summary>
    private async Task<Result<SavedPurchaseReturnDto>> ConfirmAsync(PurchaseReturn draft, CheckedReturn found, CancellationToken cancellationToken)
    {
        var number = await numbers.NextAsync(DocumentType.PurchaseReturn, cancellationToken);
        draft.Number = number;
        draft.Status = PurchaseReturnStatus.Confirmed;
        draft.ConfirmedAt = timeProvider.GetUtcNow().UtcDateTime;
        draft.ConfirmedBy = currentUser.UserId;

        var moves = found.Totals.Shares
            .GroupBy(s => (s.WarehouseId, s.ProductId))
            .OrderBy(g => g.Key.WarehouseId).ThenBy(g => g.Key.ProductId)
            .Select(g => new StockMovementLine(g.Key.ProductId, g.Key.WarehouseId, StockMovementType.PurchaseReturn, -g.Sum(s => s.Quantity)))
            .ToList();
        var moved = await ledger.ApplyAsync(new StockMovementBatch(DocumentType.PurchaseReturn, draft.Id, number, moves), cancellationToken);
        if (!moved.IsSuccess)
            return Result<SavedPurchaseReturnDto>.FailureFrom(moved);

        // The cost they really left at, not the one read before the warehouses were locked.
        var unitCosts = moved.Data!.ToDictionary(m => (m.WarehouseId, m.ProductId), m => m.UnitCost);
        var products = found.Totals.Shares.Select(s => (s.LineId, s.ProductId)).Distinct().ToDictionary(p => p.LineId, p => p.ProductId);
        foreach (var line in draft.Lines)
            line.UnitCost = unitCosts[(line.WarehouseId, products[line.PurchaseInvoiceLineId])];
        var costs = found.Totals.Costs(unitCosts);
        draft.CostDifference = Difference(found.Totals, costs);

        string? entryNumber = null;
        // Free goods that cost nothing move no money, so they have no entry.
        if (EntryLines(found, costs) is { Count: > 0 } lines)
        {
            var posted = await journal.PostAsync(new JournalDraft(
                CompanyClock.Now(timeProvider).Date,
                string.Format(CultureInfo.InvariantCulture, EntryDescriptionFormat, number, found.Invoice.Number, found.Invoice.Supplier.Name),
                JournalSourceType.PurchaseReturn,
                draft.Id,
                lines), cancellationToken);
            if (!posted.IsSuccess)
                return Result<SavedPurchaseReturnDto>.FailureFrom(posted);
            draft.JournalEntryId = posted.Data!.Id;
            entryNumber = posted.Data.EntryNumber;
        }

        auditTrail.Record(new AuditEvent(AuditAreas.Purchases, "Audit.PurchaseReturned", nameof(PurchaseReturn),
            draft.Id.ToString(CultureInfo.InvariantCulture), number, draft.Reason));
        await context.SaveChangesAsync(cancellationToken);
        await NotifyKeepersAsync(draft.Id, number, found, cancellationToken);

        var result = Result<SavedPurchaseReturnDto>.SuccessKey("PurchaseReturn.Confirmed", new SavedPurchaseReturnDto(draft.Id, number, entryNumber));
        result.MessageArgs = [number];
        return result;
    }

    /// <summary>
    /// Debit the supplier, credit the stock per warehouse at its cost and the purchase VAT, and the gap goes to the
    /// return differences: above zero is a gain (contract M6 §1.7, §1.8). A zero line is left out.
    /// </summary>
    private static List<JournalDraftLine> EntryLines(CheckedReturn found, IReadOnlyList<WarehouseCost> costs)
    {
        var totals = found.Totals;
        var lines = new List<JournalDraftLine>();
        if (totals.TotalAmount > 0)
            lines.Add(JournalDraftLine.DebitTo(found.Invoice.Supplier.AccountId, totals.TotalAmount));
        var difference = Difference(totals, costs);
        if (difference < 0)
            lines.Add(JournalDraftLine.DebitTo(SystemAccountCode.PurchaseReturnDifferences, -difference));
        lines.AddRange(costs
            .Where(c => c.Amount > 0)
            .Select(c => JournalDraftLine.CreditTo(SystemAccountCode.Inventory, c.Amount, found.Warehouses[c.WarehouseId].NameAr)));
        if (totals.VatAmount > 0)
            lines.Add(JournalDraftLine.CreditTo(SystemAccountCode.PurchaseVat, totals.VatAmount));
        if (difference > 0)
            lines.Add(JournalDraftLine.CreditTo(SystemAccountCode.PurchaseReturnDifferences, difference));
        return lines;
    }

    private static decimal Difference(PurchaseReturning totals, IReadOnlyList<WarehouseCost> costs) => totals.NetAmount - costs.Sum(c => c.Amount);

    /// <summary>Writes the content on the draft. A kept line is changed in place: its key is also its content.</summary>
    private static void Apply(PurchaseReturn draft, string reason, PurchaseReturning totals)
    {
        draft.Reason = reason;
        draft.NetAmount = totals.NetAmount;
        draft.VatAmount = totals.VatAmount;
        draft.TotalAmount = totals.TotalAmount;

        var old = draft.Lines.ToDictionary(l => (l.PurchaseInvoiceLineId, l.WarehouseId));
        foreach (var share in totals.Shares)
        {
            if (!old.Remove((share.LineId, share.WarehouseId), out var line))
            {
                line = new PurchaseReturnLine { PurchaseInvoiceLineId = share.LineId, WarehouseId = share.WarehouseId };
                draft.Lines.Add(line);
            }
            line.Quantity = share.Quantity;
            line.NetAmount = share.NetAmount;
        }
        foreach (var gone in old.Values)
            draft.Lines.Remove(gone);
    }

    /// <summary>What is wrong with the request itself, or null.</summary>
    private Result<SavedPurchaseReturnDto>? RequestRefusal(SavePurchaseReturnRequest request, out string reason)
    {
        reason = ApprovalRules.NormalizeReason(request.Reason) ?? string.Empty;
        if (request.Confirm && !currentUser.HasPermission(PurchasesPermissions.ReturnsConfirm))
            return Result<SavedPurchaseReturnDto>.FailureKey(ErrorCodes.PermissionDenied, HttpStatusCode.Forbidden);
        return reason.Length == 0 ? Result<SavedPurchaseReturnDto>.FailureKey("PurchaseReturn.ReasonRequired") : null;
    }

    private string? BlockedReason(ReturnableLine line, decimal max, List<ReturnableWarehouseDto> holding)
    {
        if (max > 0)
            return null;
        if (line.Left == 0)
            return localization.Resolve("PurchaseReturn.NothingLeft");
        return holding.Count == 0 ? localization.Resolve("PurchaseReturn.NoStock") : holding[0].BlockedReason;
    }

    /// <summary>«مرتجع لـ مصنع الشرق على PUR-0216 مستني التأكيد» to whoever confirms, once, when the draft is first saved (D173).</summary>
    private Task NotifyConfirmersAsync(int id, PurchaseInvoice invoice, CancellationToken cancellationToken)
        => notifications.PublishToPermissionAsync(
            new NotificationMessage(
                NotificationType.PurchaseReturnReady,
                "Notification.PurchaseReturnReady",
                [NotificationArg.Of(invoice.Supplier.Name), NotificationArg.Of(invoice.Number!)],
                NotificationLinks.PurchaseReturn,
                id.ToString(CultureInfo.InvariantCulture)),
            PurchasesPermissions.ReturnsConfirm,
            [currentUser.RequireUserId()],
            cancellationToken);

    /// <summary>«مرتجع RET-P-0007 طالع من السادات: 2 صنف · 9 قطعة» to each warehouse's keepers, with its share only (D150).</summary>
    private async Task NotifyKeepersAsync(int id, string number, CheckedReturn found, CancellationToken cancellationToken)
    {
        foreach (var share in found.Totals.Shares.GroupBy(s => s.WarehouseId))
        {
            var keepers = await context.WarehouseKeepers.OfAsync(share.Key, cancellationToken);
            if (keepers.Count == 0)
                continue;

            await notifications.PublishAsync(new NotificationMessage(
                NotificationType.PurchaseReturned,
                "Notification.PurchaseReturned",
                [
                    NotificationArg.Of(number),
                    NotificationArg.Of(found.Warehouses[share.Key].NameAr),
                    NotificationArg.Of(share.Select(s => s.ProductId).Distinct().Count().ToString(CultureInfo.InvariantCulture)),
                    NotificationArg.Of(Quantities.Format(share.Sum(s => s.Quantity)))
                ],
                NotificationLinks.PurchaseReturnSlip,
                string.Create(CultureInfo.InvariantCulture, $"{id}-{share.Key}")), keepers, cancellationToken);
        }
    }

    private static Result<SavedPurchaseReturnDto> Saved(int id)
        => Result<SavedPurchaseReturnDto>.SuccessKey("PurchaseReturn.Saved", new SavedPurchaseReturnDto(id, null, null));

    private static Result<SavedPurchaseReturnDto> Invalid(string field)
        => Result<SavedPurchaseReturnDto>.ValidationFailure(new Dictionary<string, string[]> { [field] = [ErrorCodes.InvalidBody] });
}
