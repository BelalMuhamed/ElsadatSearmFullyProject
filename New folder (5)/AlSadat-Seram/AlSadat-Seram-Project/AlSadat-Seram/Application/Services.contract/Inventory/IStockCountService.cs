using Application.CommonPagination;
using Application.DTOs.Inventory;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>
/// Stock counts, screen 34 (contract M4 §1.9, §2.7). A running count freezes its warehouse (D127) until it
/// is approved or cancelled.
/// </summary>
public interface IStockCountService
{
    /// <summary>A page of the counts, newest first.</summary>
    Task<Result<PagedResult<StockCountListItemDto>>> ListAsync(StockCountListQuery query, CancellationToken cancellationToken = default);

    /// <summary>A count with its whole sheet, or only the lines that differ; <c>StockCount.NotFound</c>.</summary>
    Task<Result<StockCountDto>> GetAsync(int id, bool differencesOnly, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a count: takes the <c>CNT-</c> number, freezes the warehouse and copies its book quantities and
    /// costs → 201. 409 <c>Warehouse.Inactive</c> or <c>Warehouse.Counting</c>.
    /// </summary>
    Task<Result<CreatedDocumentDto>> StartAsync(StartStockCountRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the changed lines and returns the count recalculated. When the last line gets counted, the
    /// approvers are notified, once per count (D136). 409 <c>StockCount.NotInProgress</c>.
    /// </summary>
    Task<Result<StockCountDto>> SaveLinesAsync(int id, SaveStockCountLinesRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an active product without a stock line there (book 0). 409 <c>StockCount.LineExists</c>,
    /// <c>Product.Inactive</c> or <c>StockCount.NotInProgress</c>.
    /// </summary>
    Task<Result<StockCountDto>> AddLineAsync(int id, AddStockCountLineRequest request, CancellationToken cancellationToken = default);

    /// <summary>Cancels a running count with a reason; the warehouse works again and nothing moves.</summary>
    Task<Result<CreatedDocumentDto>> CancelAsync(int id, CancelStockCountRequest request, CancellationToken cancellationToken = default);
}
