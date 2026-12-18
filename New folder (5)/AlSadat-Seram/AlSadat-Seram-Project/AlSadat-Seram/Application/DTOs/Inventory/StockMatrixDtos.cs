using Application.CommonPagination;
using Application.DTOs.Export;

namespace Application.DTOs.Inventory;

/// <summary>The matrix filters (contract M4 §2.4).</summary>
public interface IStockMatrixFilters
{
    /// <summary>A part of the name, or the start of the code.</summary>
    string? Search { get; }

    int? CategoryId { get; }

    /// <summary>Shows this warehouse's column only.</summary>
    int? WarehouseId { get; }

    /// <summary>Only the products that are out or below the minimum somewhere.</summary>
    bool BelowMin { get; }
}

/// <summary>A page of the matrix.</summary>
public sealed class StockMatrixQuery : PageRequest, IStockMatrixFilters
{
    /// <inheritdoc />
    public string? Search { get; set; }

    /// <inheritdoc />
    public int? CategoryId { get; set; }

    /// <inheritdoc />
    public int? WarehouseId { get; set; }

    /// <inheritdoc />
    public bool BelowMin { get; set; }
}

/// <summary>The matrix as Excel or PDF, every row of the filters.</summary>
public sealed class StockMatrixExportQuery : IStockMatrixFilters
{
    /// <inheritdoc />
    public string? Search { get; set; }

    /// <inheritdoc />
    public int? CategoryId { get; set; }

    /// <inheritdoc />
    public int? WarehouseId { get; set; }

    /// <inheritdoc />
    public bool BelowMin { get; set; }

    public ExportFormat Format { get; set; } = ExportFormat.Excel;
}

/// <summary>Products × warehouses (screen 30).</summary>
/// <param name="Warehouses">The columns, the default warehouse first.</param>
/// <param name="Summary">Counts over the whole result, not the page.</param>
/// <param name="Rows">The products, by name.</param>
public sealed record StockMatrixDto(
    IReadOnlyList<StockMatrixWarehouseDto> Warehouses, StockMatrixSummaryDto Summary, PagedResult<StockMatrixRowDto> Rows);

/// <summary>One column.</summary>
public sealed record StockMatrixWarehouseDto(int Id, string Name);

/// <summary>The line above the matrix.</summary>
/// <param name="AttentionCells">Cells that are out or below the minimum.</param>
public sealed record StockMatrixSummaryDto(int ProductCount, int WarehouseCount, int AttentionCells);

/// <summary>One product.</summary>
/// <param name="Cells">One per column, in the columns' order.</param>
public sealed record StockMatrixRowDto(
    int ProductId, string Name, string Code, decimal MinStockPerWarehouse, IReadOnlyList<StockMatrixCellDto> Cells, StockMatrixTotalDto Total);

/// <summary>A product in a warehouse.</summary>
/// <param name="Quantity">Null when the warehouse doesn't stock it.</param>
/// <param name="Status">The <c>StockLevel</c> name.</param>
public sealed record StockMatrixCellDto(int WarehouseId, decimal? Quantity, string Status);

/// <summary>The total over the shown columns.</summary>
/// <param name="MinTotal">The minimum × the warehouses that stock it.</param>
/// <param name="Status">The <c>StockLevel</c> name.</param>
/// <param name="Hint">The <c>StockHint</c> name; null = nothing to do.</param>
/// <param name="HintWarehouses">With <c>Misdistributed</c>: the warehouses that need a transfer.</param>
public sealed record StockMatrixTotalDto(decimal? Quantity, decimal MinTotal, string Status, string? Hint, IReadOnlyList<string> HintWarehouses);
