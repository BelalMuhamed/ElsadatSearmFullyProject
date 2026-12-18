using Application.DTOs.Files;
using Application.DTOs.Inventory;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>
/// Every product's balance in every working warehouse (contract M4 §2.4, screen 30). An inactive product
/// shows only while it has stock. A <c>WarehouseId</c> filter answers 404 <c>Warehouse.NotFound</c> or 409
/// <c>Warehouse.Inactive</c>.
/// </summary>
public interface IStockMatrixService
{
    /// <summary>A page of the matrix, with the counts over the whole result.</summary>
    Task<Result<StockMatrixDto>> GetAsync(StockMatrixQuery query, CancellationToken cancellationToken = default);

    /// <summary>The whole result as a file: a column per warehouse, the total, the minimum and the status.</summary>
    Task<Result<FileDownload>> ExportAsync(StockMatrixExportQuery query, CancellationToken cancellationToken = default);
}
