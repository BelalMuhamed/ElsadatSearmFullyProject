using Application.Common;
using Application.DTOs.Approvals;
using Application.DTOs.Inventory;
using Application.DTOs.Notifications;
using Application.Services.contract.Approvals;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Inventory;

/// <summary>
/// <c>StockTransfer</c> (D146–D148): goods asked out of a warehouse. Any of its current keepers decides, or a
/// holder of <c>Inventory.Transfers.Approve</c>. Approving makes the transfer with the approver's
/// quantities (<see cref="ApprovalSubject.Input"/>), or as asked from the approvals center.
/// </summary>
public sealed class StockTransferRequestHandler(
    AppDbContext context,
    IStockTransferService transfers,
    ILocalizationService localization) : IApprovalHandler
{
    /// <inheritdoc />
    public ApprovalType Type => ApprovalType.StockTransfer;

    /// <inheritdoc />
    public string DecidePermission => InventoryPermissions.TransfersApprove;

    /// <inheritdoc />
    public IQueryable<int> DecidableWithoutPermission(string userId)
        => context.ApprovalRequests
            .Where(a => a.Type == ApprovalType.StockTransfer
                        && context.StockTransferRequests.Any(r => r.Id == a.SubjectId && r.FromWarehouse.Keepers.Any(k => k.UserId == userId)))
            .Select(a => a.Id);

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> OtherDecidersAsync(ApprovalSubject request, CancellationToken cancellationToken)
        => await context.StockTransferRequests
            .Where(r => r.Id == request.SubjectId)
            .SelectMany(r => r.FromWarehouse.Keepers.Select(k => k.UserId))
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    /// <remarks><c>StockTransferRequestService.CreateAsync</c> has checked the lines before saving them.</remarks>
    public async Task<Result<bool>> ValidateSubmitAsync(ApprovalSubmission submission, CancellationToken cancellationToken)
        => await context.StockTransferRequests.AnyAsync(r => r.Id == submission.SubjectId, cancellationToken)
            ? Result<bool>.Success(true, HttpStatusCode.OK)
            : Result<bool>.FailureKey(StockTransferRequestService.NotFound, HttpStatusCode.NotFound);

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, ApprovalCard>> DescribeAsync(IReadOnlyList<ApprovalSubject> requests, CancellationToken cancellationToken)
    {
        var language = localization.CurrentLanguage;
        var ids = requests.Select(r => r.SubjectId).OfType<int>().Distinct().ToList();
        var rows = await context.StockTransferRequests
            .AsNoTracking()
            .Where(r => ids.Contains(r.Id))
            .Select(r => new
            {
                r.Id,
                From = new WarehouseState(r.FromWarehouse.NameAr, r.FromWarehouse.NameEn, r.FromWarehouse.Status,
                    context.StockCounts.Where(c => c.WarehouseId == r.FromWarehouseId && c.Status == StockCountStatus.InProgress).Select(c => c.Number).FirstOrDefault()),
                To = new WarehouseState(r.ToWarehouse.NameAr, r.ToWarehouse.NameEn, r.ToWarehouse.Status,
                    context.StockCounts.Where(c => c.WarehouseId == r.ToWarehouseId && c.Status == StockCountStatus.InProgress).Select(c => c.Number).FirstOrDefault()),
                ItemCount = r.Lines.Count,
                Total = r.Lines.Sum(l => l.Quantity)
            })
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        var cards = new Dictionary<int, ApprovalCard>();
        foreach (var request in requests)
        {
            if (request.SubjectId is not { } id || !rows.TryGetValue(id, out var row))
            {
                var missing = localization.Resolve(StockTransferRequestService.NotFound);
                cards[request.Id] = new ApprovalCard(missing, BlockedReason: missing);
                continue;
            }

            cards[request.Id] = new ApprovalCard(
                localization.Resolve("Transfer.CardTitle", row.From.Name(language), row.To.Name(language)),
                localization.Resolve("Transfer.CardDetails", row.ItemCount, Quantities.Format(row.Total)),
                (row.From.Refusal(language) ?? row.To.Refusal(language)) is { } refusal ? localization.Resolve(refusal.Key, refusal.Args) : null);
        }
        return cards;
    }

    /// <inheritdoc />
    public async Task<Result<bool>> ApproveAsync(ApprovalSubject request, CancellationToken cancellationToken)
    {
        var asked = await context.StockTransferRequests
            .Include(r => r.Lines)
            .SingleOrDefaultAsync(r => r.Id == request.SubjectId, cancellationToken);
        if (asked is null)
            return Result<bool>.FailureKey(StockTransferRequestService.NotFound, HttpStatusCode.NotFound);

        var approved = request.Input as ApprovedQuantities;
        foreach (var line in asked.Lines)
            line.ApprovedQuantity = approved is null ? line.Quantity : approved.ByProduct[line.ProductId];

        var lines = asked.Lines
            .Where(l => l.ApprovedQuantity > 0)
            .Select(l => new StockTransferDraftLine(l.ProductId, l.ApprovedQuantity!.Value))
            .ToList();
        var made = await transfers.TransferAsync(
            new StockTransferDraft(asked.FromWarehouseId, asked.ToWarehouseId, TransferReason.Normal, request.Reason, lines), cancellationToken);
        if (!made.IsSuccess)
        {
            // Its line numbers are the draft's, not the request's; the message names the product.
            made.Errors = null;
            return Result<bool>.FailureFrom(made);
        }

        asked.StockTransferId = made.Data!.Id;
        return Result<bool>.Success(true, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    /// <remarks>Nothing was held (D147).</remarks>
    public Task ReleaseAsync(ApprovalSubject request, ApprovalStatus outcome, CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public async Task<ApprovalNotificationText?> SubmittedNotificationAsync(ApprovalSubject request, CancellationToken cancellationToken)
    {
        var row = await context.StockTransferRequests
            .Where(r => r.Id == request.SubjectId)
            .Select(r => new
            {
                Requester = context.Users.Where(u => u.Id == r.CreatedBy).Select(u => u.FullName).FirstOrDefault(),
                From = r.FromWarehouse.NameAr,
                To = r.ToWarehouse.NameAr,
                Total = r.Lines.Sum(l => l.Quantity)
            })
            .FirstAsync(cancellationToken);
        return new ApprovalNotificationText("Notification.StockTransferRequested",
        [
            row.Requester is null ? NotificationArg.Localized(NotificationErrorCodes.Someone) : NotificationArg.Of(row.Requester),
            NotificationArg.Of(Quantities.Format(row.Total)),
            NotificationArg.Of(row.From),
            NotificationArg.Of(row.To)
        ]);
    }
}

/// <summary>What the approver let go, by product id; it holds every product of the request.</summary>
internal sealed record ApprovedQuantities(IReadOnlyDictionary<int, decimal> ByProduct);

/// <summary>What decides whether a warehouse can move stock now.</summary>
internal sealed record WarehouseState(string NameAr, string? NameEn, WarehouseStatus Status, string? CountNumber)
{
    public string Name(string language) => LocalizedNames.Pick(NameAr, NameEn, language);

    public Refusal? Refusal(string language) => WarehouseRefusals.Of(Status, Name(language), CountNumber);
}
