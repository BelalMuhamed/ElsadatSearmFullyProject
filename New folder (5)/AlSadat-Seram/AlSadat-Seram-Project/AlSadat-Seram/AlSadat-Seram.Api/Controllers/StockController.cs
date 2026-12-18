using Application.DTOs.Inventory;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Stock reads (contract M4 §2.4–§2.5): the product stock card now; the matrix comes in M4-S4.</summary>
[Route("api/stock")]
public sealed class StockController(
    IStockCardService stockCard,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>A page of one product's movements in one warehouse, with the opening and closing balances.</summary>
    [HttpGet("card")]
    [Authorize(Policy = InventoryPermissions.StockView)]
    public async Task<IActionResult> Card([FromQuery] StockCardQuery query, CancellationToken cancellationToken)
        => HandleResult(await stockCard.GetAsync(query, cancellationToken));

    /// <summary>The stock card on A4.</summary>
    [HttpGet("card/print")]
    [Authorize(Policy = InventoryPermissions.StockView)]
    public async Task<IActionResult> PrintCard([FromQuery] StockCardPrintQuery query, CancellationToken cancellationToken)
        => HandleFile(await stockCard.PrintAsync(query, cancellationToken));

    /// <summary>The stock card as Excel or PDF.</summary>
    [HttpGet("card/export")]
    [Authorize(Policy = InventoryPermissions.StockExport)]
    public async Task<IActionResult> ExportCard([FromQuery] StockCardExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await stockCard.ExportAsync(query, cancellationToken));
}
