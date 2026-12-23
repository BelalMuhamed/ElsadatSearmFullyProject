using Application.CommonPagination;
using Application.DTOs.Files;
using Application.DTOs.Purchases;
using Domain.Common;

namespace Application.Services.contract.Purchases;

/// <summary>
/// Purchase returns: the form, the draft and the confirmation, screen 25 (contract M6 §1.7, §2.7). A draft moves
/// no stock and no money; confirming does it all in one transaction.
/// </summary>
public interface IPurchaseReturnService
{
    /// <summary>
    /// What can go back of an invoice now, and from which warehouses. 404 <c>Purchase.NotFound</c>;
    /// 409 <c>Purchase.NotConfirmed</c>, <c>Purchase.CancelPending</c>.
    /// </summary>
    Task<Result<ReturnableInvoiceDto>> ReturnableAsync(int invoiceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The value and the entry of a return; writes nothing. As <see cref="ReturnableAsync"/>, plus 400
    /// <c>PurchaseReturn.NoLines</c>, <c>Purchase.InvalidQuantity</c>; 404 <c>Warehouse.NotFound</c>; 409
    /// <c>PurchaseReturn.TooMuch</c>, <c>Stock.InsufficientQuantity</c>, <c>Warehouse.Inactive</c>, <c>Warehouse.Counting</c>.
    /// </summary>
    Task<Result<PurchaseReturnPreviewDto>> PreviewAsync(SavePurchaseReturnRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a new draft, or confirms it at once → 201. As <see cref="PreviewAsync"/>, plus 400
    /// <c>PurchaseReturn.ReasonRequired</c> and 403 for <c>confirm</c> without <c>Purchases.Returns.Confirm</c>.
    /// </summary>
    Task<Result<SavedPurchaseReturnDto>> CreateAsync(SavePurchaseReturnRequest request, CancellationToken cancellationToken = default);

    /// <summary>Replaces a draft, or confirms it with this content. As <see cref="CreateAsync"/>, plus 404 <c>PurchaseReturn.NotFound</c> and 409 <c>PurchaseReturn.NotDraft</c>.</summary>
    Task<Result<SavedPurchaseReturnDto>> UpdateAsync(int id, UpdatePurchaseReturnRequest request, CancellationToken cancellationToken = default);

    /// <summary>Really deletes a draft; 409 <c>PurchaseReturn.NotDraft</c> for anything else.</summary>
    Task<Result<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>Reading purchase returns (contract M6 §2.5, §2.7).</summary>
public interface IPurchaseReturnReadService
{
    /// <summary>One page of returns, newest first. 400 <c>Common.InvalidDateRange</c>.</summary>
    Task<Result<PagedResult<PurchaseReturnListItemDto>>> ListAsync(PurchaseReturnListQuery query, CancellationToken cancellationToken = default);

    /// <summary>The list as Excel or PDF (D59).</summary>
    Task<Result<FileDownload>> ExportAsync(PurchaseReturnExportQuery query, CancellationToken cancellationToken = default);

    /// <summary>One return for its page and its edit form. 404 <c>PurchaseReturn.NotFound</c>.</summary>
    Task<Result<PurchaseReturnDetailsDto>> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// The issue slip of one warehouse, without prices: for holders of <c>Purchases.Returns.View</c> and that
    /// warehouse's keepers. 404 for anyone else, for a draft, and when nothing leaves it.
    /// </summary>
    Task<Result<PurchaseReturnSlipDto>> SlipAsync(int id, int warehouseId, CancellationToken cancellationToken = default);
}

/// <summary>Cancelling a confirmed purchase return (D171): the goods come back at the cost they left at and the entry is reversed.</summary>
public interface IPurchaseReturnCancellationService
{
    /// <summary>
    /// Cancels it at once. 400 <c>Purchase.CancelReasonRequired</c>; 404 <c>PurchaseReturn.NotFound</c>; 409
    /// <c>PurchaseReturn.NotConfirmed</c>, <c>PurchaseReturn.CancelPending</c> (the request must be answered first), <c>Warehouse.*</c>.
    /// </summary>
    Task<Result<CancelledPurchaseReturnDto>> CancelAsync(int id, string? reason, CancellationToken cancellationToken = default);

    /// <summary>The same inside the caller's transaction, for an approved request.</summary>
    /// <exception cref="InvalidOperationException">No transaction is open.</exception>
    Task<Result<CancelledPurchaseReturnDto>> CancelInTransactionAsync(int id, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Why each of these returns can't be cancelled now, null when it can: not confirmed, or a warehouse that is
    /// inactive or being counted. An unknown id is absent.
    /// </summary>
    Task<IReadOnlyDictionary<int, PurchaseCancelRefusal?>> RefusalsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
}

/// <summary>Asking for a return's cancellation, by whoever can't cancel. Apart, as the approvals engine needs <see cref="IPurchaseReturnCancellationService"/>.</summary>
public interface IPurchaseReturnCancelRequestService
{
    /// <summary>Sends the request to the approvals center → 201 with its id. 409 <c>Approval.AlreadyPending</c>, or as the cancellation itself.</summary>
    Task<Result<Application.DTOs.Authorization.CreatedIdDto>> SubmitAsync(int id, string? reason, CancellationToken cancellationToken = default);
}
