using Application.CommonPagination;
using Application.DTOs.Files;
using Application.DTOs.Inventory;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>
/// Transfers between two warehouses (contract M4 §1.8, §2.6): confirmed at once, never edited or
/// cancelled, no journal entry. Only the source's keeper or a holder of
/// <c>Inventory.Transfers.Approve</c> moves goods at once; anyone else asks (D146,
/// <see cref="IStockTransferRequestService"/>).
/// </summary>
public interface IStockTransferService
{
    /// <summary>A page of the transfers, newest first.</summary>
    Task<Result<PagedResult<StockTransferListItemDto>>> ListAsync(StockTransferListQuery query, CancellationToken cancellationToken = default);

    /// <summary>One transfer with its lines, or <c>Transfer.NotFound</c>.</summary>
    Task<Result<StockTransferDto>> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The transfer slip on A4, without cost, or <c>Transfer.NotFound</c>.</summary>
    Task<Result<FileDownload>> PrintAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Confirms a transfer in its own transaction → 201 with its id and number, or 403 <c>Transfer.NeedsApproval</c>.</summary>
    Task<Result<CreatedDocumentDto>> CreateAsync(CreateStockTransferRequest request, CancellationToken cancellationToken = default);

    /// <summary>Everything <see cref="TransferAsync"/> refuses, checked now without moving anything.</summary>
    Task<Result<bool>> CheckAsync(StockTransferDraft draft, CancellationToken cancellationToken = default);

    /// <summary>
    /// Confirms a transfer inside the caller's transaction: takes the <c>TR-</c> number, moves the stock
    /// out then in at the same cost through <c>IStockLedger</c>, and notifies the receiving keeper. On a
    /// failure the caller must roll back.
    /// </summary>
    /// <exception cref="InvalidOperationException">No transaction is open.</exception>
    Task<Result<CreatedDocumentDto>> TransferAsync(StockTransferDraft draft, CancellationToken cancellationToken = default);
}
