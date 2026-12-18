using Application.DTOs.Files;
using Application.DTOs.Inventory;
using Domain.Common;

namespace Application.Services.contract.Inventory;

/// <summary>
/// The stock card (contract M4 §2.5, screen 32): one product's movements in one warehouse over a
/// period, read from <c>StockMovements</c> as written (the balance is the stored <c>BalanceAfter</c>).
/// Every call answers 404 <c>Product.NotFound</c> / <c>Warehouse.NotFound</c> and 400
/// <c>Common.InvalidDateRange</c>; costs are null without <c>Inventory.Stock.ViewCost</c>.
/// </summary>
public interface IStockCardService
{
    /// <summary>A page of the card, oldest first, with the opening and closing balances.</summary>
    /// <param name="query">Product, warehouse, period and page.</param>
    /// <param name="cancellationToken">Cancels the database reads.</param>
    Task<Result<StockCardDto>> GetAsync(StockCardQuery query, CancellationToken cancellationToken = default);

    /// <summary>The card on A4; more than 5000 lines is 400 <c>Export.TooManyRows</c>.</summary>
    /// <param name="query">Product, warehouse and period.</param>
    /// <param name="cancellationToken">Cancels the database reads.</param>
    Task<Result<FileDownload>> PrintAsync(StockCardPrintQuery query, CancellationToken cancellationToken = default);

    /// <summary>The card as Excel or PDF (D59); 400 <c>Export.UnknownColumn</c> for a column it doesn't have.</summary>
    /// <param name="query">Product, warehouse, period, format and columns.</param>
    /// <param name="cancellationToken">Cancels the database reads.</param>
    Task<Result<FileDownload>> ExportAsync(StockCardExportQuery query, CancellationToken cancellationToken = default);
}
