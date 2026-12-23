using Application.Common;
using Application.DTOs.Approvals;
using Application.DTOs.Authorization;
using Application.Services.contract.Approvals;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Purchases;
using Domain.Common;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;

namespace Infrastructure.Services.Purchases;

/// <inheritdoc cref="IPurchaseReturnCancelRequestService" />
public sealed class PurchaseReturnCancelRequestService(AppDbContext context, IApprovalService approvals) : IPurchaseReturnCancelRequestService
{
    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> SubmitAsync(int id, string? reason, CancellationToken cancellationToken = default)
    {
        if (ApprovalRules.NormalizeReason(reason) is not { } clean)
            return Result<CreatedIdDto>.FailureKey(PurchaseCancellationService.ReasonRequired);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await PurchaseLocks.ReturnAsync(context, id, cancellationToken);
        var sent = await approvals.SubmitAsync(new ApprovalSubmission(ApprovalType.PurchaseReturnCancel, id, clean), cancellationToken);
        if (!sent.IsSuccess)
            return Result<CreatedIdDto>.FailureFrom(sent);

        await transaction.CommitAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey("Purchase.CancelRequested", new CreatedIdDto(sent.Data!.Id), HttpStatusCode.Created);
    }
}

/// <summary><c>PurchaseReturnCancel</c> (D171): approving cancels the return, after checking again that it still can be.</summary>
public sealed class PurchaseReturnCancelRequestHandler(
    AppDbContext context,
    IPurchaseReturnCancellationService cancellation,
    ILocalizationService localization) : IApprovalHandler
{
    private const string NotFound = "PurchaseReturn.NotFound";

    /// <inheritdoc />
    public ApprovalType Type => ApprovalType.PurchaseReturnCancel;

    /// <inheritdoc />
    public string DecidePermission => PurchasesPermissions.ReturnsApprove;

    /// <inheritdoc />
    public async Task<Result<bool>> ValidateSubmitAsync(ApprovalSubmission submission, CancellationToken cancellationToken)
    {
        var id = submission.SubjectId ?? 0;
        var refusals = await cancellation.RefusalsAsync([id], cancellationToken);
        if (!refusals.TryGetValue(id, out var refusal))
            return Result<bool>.FailureKey(NotFound, HttpStatusCode.NotFound);
        return refusal is null
            ? Result<bool>.Success(true, HttpStatusCode.OK)
            : Result<bool>.FailureKey(refusal.MessageKey, HttpStatusCode.Conflict, refusal.Args);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<int, ApprovalCard>> DescribeAsync(IReadOnlyList<ApprovalSubject> requests, CancellationToken cancellationToken)
    {
        var ids = requests.Select(r => r.SubjectId).OfType<int>().Distinct().ToList();
        var rows = await context.PurchaseReturns
            .AsNoTracking()
            .Where(r => ids.Contains(r.Id))
            .Select(r => new { r.Id, r.Number, Supplier = r.PurchaseInvoice.Supplier.Name, r.TotalAmount })
            .ToDictionaryAsync(r => r.Id, cancellationToken);
        var refusals = await cancellation.RefusalsAsync(ids, cancellationToken);

        var cards = new Dictionary<int, ApprovalCard>();
        foreach (var request in requests)
        {
            if (request.SubjectId is not { } id || !rows.TryGetValue(id, out var row))
            {
                var missing = localization.Resolve(NotFound);
                cards[request.Id] = new ApprovalCard(missing, BlockedReason: missing);
                continue;
            }

            var refusal = refusals[id];
            cards[request.Id] = new ApprovalCard(
                localization.Resolve("PurchaseReturn.CardTitle", row.Number ?? string.Empty, row.Supplier, row.TotalAmount.ToString("N2", CultureInfo.InvariantCulture)),
                localization.Resolve("PurchaseReturn.CardDetails"),
                refusal is null ? null : localization.Resolve(refusal.MessageKey, refusal.Args),
                new ApprovalLink(ApprovalLinkKind.PurchaseReturn, id.ToString(CultureInfo.InvariantCulture), row.Number ?? string.Empty),
                IsSensitive: true);
        }
        return cards;
    }

    /// <inheritdoc />
    public async Task<Result<bool>> ApproveAsync(ApprovalSubject request, CancellationToken cancellationToken)
    {
        var cancelled = await cancellation.CancelInTransactionAsync(request.SubjectId ?? 0, request.Reason, cancellationToken);
        return cancelled.IsSuccess ? Result<bool>.Success(true, HttpStatusCode.OK) : Result<bool>.FailureFrom(cancelled);
    }

    /// <inheritdoc />
    /// <remarks>Nothing was held: the return stays confirmed.</remarks>
    public Task ReleaseAsync(ApprovalSubject request, ApprovalStatus outcome, CancellationToken cancellationToken) => Task.CompletedTask;
}
