using Application.CommonPagination;
using Application.DTOs.Inventory;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>
/// Asking for goods out of a warehouse someone else keeps (D146–D148): the source's keeper or a
/// holder of <c>Inventory.Transfers.Approve</c> decides, whoever answers first. Nothing is held while
/// it waits. Rejecting and withdrawing go through the approvals center.
/// </summary>
public interface IStockTransferRequestService
{
    /// <summary>The current user's own requests, newest first.</summary>
    Task<Result<PagedResult<StockTransferRequestListItemDto>>> ListMineAsync(PageRequest query, CancellationToken cancellationToken = default);

    /// <summary>One request, for its requester and its deciders; anyone else gets <c>Transfer.RequestNotFound</c>.</summary>
    Task<Result<StockTransferRequestDto>> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Sends a request → 201 with its id, or 409 <c>Transfer.NoApprovalNeeded</c> when the user can transfer at once.</summary>
    Task<Result<int>> CreateAsync(CreateStockTransferRequestRequest request, CancellationToken cancellationToken = default);

    /// <summary>Approves with the given quantities and makes the transfer; returns its id and number.</summary>
    Task<Result<CreatedDocumentDto>> ApproveAsync(int id, ApproveStockTransferRequestRequest request, CancellationToken cancellationToken = default);
}
