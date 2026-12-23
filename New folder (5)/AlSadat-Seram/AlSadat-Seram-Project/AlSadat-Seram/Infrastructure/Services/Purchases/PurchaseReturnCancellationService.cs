using Application.Common;
using Application.DTOs.Audit;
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

/// <inheritdoc cref="IPurchaseReturnCancellationService" />
public sealed class PurchaseReturnCancellationService(
    AppDbContext context,
    IStockLedger ledger,
    IJournalPostingService journal,
    IAuditTrail auditTrail,
    ICurrentUserService currentUser,
    ILocalizationService localization,
    TimeProvider timeProvider) : IPurchaseReturnCancellationService
{
    /// <summary>Returned when a request waits for an answer.</summary>
    public const string CancelPending = "PurchaseReturn.CancelPending";

    private const string NotFound = "PurchaseReturn.NotFound";

    /// <inheritdoc />
    public async Task<Result<CancelledPurchaseReturnDto>> CancelAsync(int id, string? reason, CancellationToken cancellationToken = default)
    {
        if (ApprovalRules.NormalizeReason(reason) is not { } clean)
            return Result<CancelledPurchaseReturnDto>.FailureKey(PurchaseCancellationService.ReasonRequired);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = await CancelInTransactionAsync(id, clean, cancellationToken);
        if (result.IsSuccess)
            await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <inheritdoc />
    public async Task<Result<CancelledPurchaseReturnDto>> CancelInTransactionAsync(int id, string reason, CancellationToken cancellationToken = default)
    {
        await PurchaseLocks.ReturnAsync(context, id, cancellationToken);
        var refusals = await RefusalsAsync([id], cancellationToken);
        if (!refusals.TryGetValue(id, out var refusal))
            return Result<CancelledPurchaseReturnDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (refusal is not null)
            return Result<CancelledPurchaseReturnDto>.FailureKey(refusal.MessageKey, HttpStatusCode.Conflict, refusal.Args);
        // An approved request isn't pending any more, so this only stops a direct cancellation next to a waiting request.
        if (await context.ApprovalRequests.AnyAsync(
                a => a.Type == ApprovalType.PurchaseReturnCancel && a.SubjectId == id && a.Status == ApprovalStatus.Pending, cancellationToken))
            return Result<CancelledPurchaseReturnDto>.FailureKey(CancelPending, HttpStatusCode.Conflict);

        var found = await context.PurchaseReturns.FirstAsync(r => r.Id == id, cancellationToken);
        // One product left one warehouse at one average, so the group has a single cost.
        var left = await context.PurchaseReturnLines
            .Where(l => l.PurchaseReturnId == id)
            .GroupBy(l => new { l.WarehouseId, l.InvoiceLine.ProductId })
            .Select(g => new { g.Key.WarehouseId, g.Key.ProductId, Quantity = g.Sum(l => l.Quantity), UnitCost = g.Max(l => l.UnitCost) })
            .OrderBy(g => g.WarehouseId).ThenBy(g => g.ProductId)
            .ToListAsync(cancellationToken);
        var moved = await ledger.ApplyAsync(new StockMovementBatch(DocumentType.PurchaseReturn, id, found.Number!,
            [.. left.Select(l => new StockMovementLine(l.ProductId, l.WarehouseId, StockMovementType.Cancellation, l.Quantity, l.UnitCost!.Value))]), cancellationToken);
        if (!moved.IsSuccess)
            return Result<CancelledPurchaseReturnDto>.FailureFrom(moved);

        string? reversalNumber = null;
        if (found.JournalEntryId is { } entryId)
        {
            // The goods come back at the cost they left at, so the mirror is exact and leaves no difference (D171).
            var reversal = await journal.ReverseAsync(entryId, CompanyClock.Now(timeProvider).Date, reason, cancellationToken);
            if (!reversal.IsSuccess)
                return Result<CancelledPurchaseReturnDto>.FailureFrom(reversal);
            reversalNumber = reversal.Data!.EntryNumber;
        }

        found.Status = PurchaseReturnStatus.Cancelled;
        found.CancelledAt = timeProvider.GetUtcNow().UtcDateTime;
        found.CancelledBy = currentUser.UserId;
        found.CancelReason = reason;
        auditTrail.Record(new AuditEvent(AuditAreas.Purchases, "Audit.PurchaseReturnCancelled", nameof(PurchaseReturn),
            id.ToString(CultureInfo.InvariantCulture), found.Number, reason));
        await context.SaveChangesAsync(cancellationToken);

        var result = Result<CancelledPurchaseReturnDto>.SuccessKey("PurchaseReturn.Cancelled", new CancelledPurchaseReturnDto(reversalNumber));
        result.MessageArgs = [found.Number!];
        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, PurchaseCancelRefusal?>> RefusalsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var statuses = await context.PurchaseReturns
            .Where(r => ids.Contains(r.Id))
            .Select(r => new { r.Id, r.Status })
            .ToListAsync(cancellationToken);
        var confirmed = statuses.Where(r => r.Status == PurchaseReturnStatus.Confirmed).Select(r => r.Id).ToList();
        var left = await context.PurchaseReturnLines
            .Where(l => confirmed.Contains(l.PurchaseReturnId))
            .Select(l => new { l.PurchaseReturnId, l.WarehouseId })
            .Distinct()
            .ToListAsync(cancellationToken);
        var warehouses = await PurchaseReturnChecks.WarehousesAsync(context, left.Select(l => l.WarehouseId).Distinct().ToList(), cancellationToken);

        var byReturn = left.ToLookup(l => l.PurchaseReturnId, l => l.WarehouseId);
        return statuses.ToDictionary(
            r => r.Id,
            r =>
            {
                if (r.Status != PurchaseReturnStatus.Confirmed)
                    return new PurchaseCancelRefusal("PurchaseReturn.NotConfirmed", []);
                var blocked = byReturn[r.Id].Order().Select(id => warehouses[id].Refusal(language)).FirstOrDefault(b => b is not null);
                return blocked is null ? null : new PurchaseCancelRefusal(blocked.Key, blocked.Args);
            });
    }
}
