using Application.DTOs.Purchases;
using Domain.Common;

namespace Application.Services.contract.Purchases;

/// <summary>Why an invoice can't be cancelled now: a message key and its arguments.</summary>
public sealed record PurchaseCancelRefusal(string MessageKey, object[] Args);

/// <summary>Cancelling a confirmed purchase invoice (contract M6 §1.6): the goods leave and the entry is reversed.</summary>
public interface IPurchaseCancellationService
{
    /// <summary>
    /// Cancels it at once. 400 <c>Purchase.CancelReasonRequired</c>; 404 <c>Purchase.NotFound</c>; 409 <c>Purchase.NotConfirmed</c>,
    /// <c>Purchase.HasReturns</c>, <c>Purchase.CancelPending</c> (the request must be answered first), <c>Purchase.CancelInsufficient</c>, <c>Warehouse.*</c>.
    /// </summary>
    Task<Result<CancelledPurchaseInvoiceDto>> CancelAsync(int id, string? reason, CancellationToken cancellationToken = default);

    /// <summary>The same inside the caller's transaction, for an approved request.</summary>
    /// <exception cref="InvalidOperationException">No transaction is open.</exception>
    Task<Result<CancelledPurchaseInvoiceDto>> CancelInTransactionAsync(int id, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Why each of these invoices can't be cancelled now, null when it can: not confirmed, with a confirmed
    /// return, or a warehouse that is inactive, being counted, or no longer holds everything it received. An unknown id is absent.
    /// </summary>
    Task<IReadOnlyDictionary<int, PurchaseCancelRefusal?>> RefusalsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
}

/// <summary>Asking for a cancellation, by whoever can't cancel (D166). Apart, as the approvals engine needs <see cref="IPurchaseCancellationService"/>.</summary>
public interface IPurchaseCancelRequestService
{
    /// <summary>Sends the request to the approvals center → 201 with its id. 409 <c>Approval.AlreadyPending</c>, or as the cancellation itself.</summary>
    Task<Result<Application.DTOs.Authorization.CreatedIdDto>> SubmitAsync(int id, string? reason, CancellationToken cancellationToken = default);
}
