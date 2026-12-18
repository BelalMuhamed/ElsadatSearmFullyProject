using Application.DTOs.Inventory;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Stock counts, screen 34 (contract M4 §2.7).</summary>
[Route("api/stock-counts")]
public sealed class StockCountsController(
    IStockCountService counts,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>A page of the counts, newest first.</summary>
    [HttpGet]
    [Authorize(Policy = InventoryPermissions.StockCountsView)]
    public async Task<IActionResult> List([FromQuery] StockCountListQuery query, CancellationToken cancellationToken)
        => HandleResult(await counts.ListAsync(query, cancellationToken));

    /// <summary>A count with every line, or the differing ones with <c>differencesOnly=true</c>.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = InventoryPermissions.StockCountsView)]
    public async Task<IActionResult> Get(int id, [FromQuery] bool differencesOnly, CancellationToken cancellationToken)
        => HandleResult(await counts.GetAsync(id, differencesOnly, cancellationToken));

    /// <summary>Starts a count and freezes the warehouse → 201 <c>{ id, number }</c>.</summary>
    [HttpPost]
    [Authorize(Policy = InventoryPermissions.StockCountsCreate)]
    public async Task<IActionResult> Start([FromBody] StartStockCountRequest body, CancellationToken cancellationToken)
        => HandleResult(await counts.StartAsync(body, cancellationToken));

    /// <summary>Saves the changed lines → the count recalculated.</summary>
    [HttpPut("{id:int}/lines")]
    [Authorize(Policy = InventoryPermissions.StockCountsCreate)]
    public async Task<IActionResult> SaveLines(int id, [FromBody] SaveStockCountLinesRequest body, CancellationToken cancellationToken)
        => HandleResult(await counts.SaveLinesAsync(id, body, cancellationToken));

    /// <summary>Adds a product that has no line in this warehouse.</summary>
    [HttpPost("{id:int}/lines")]
    [Authorize(Policy = InventoryPermissions.StockCountsCreate)]
    public async Task<IActionResult> AddLine(int id, [FromBody] AddStockCountLineRequest body, CancellationToken cancellationToken)
        => HandleResult(await counts.AddLineAsync(id, body, cancellationToken));

    /// <summary>Cancels a running count; nothing moves.</summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Policy = InventoryPermissions.StockCountsCreate)]
    public async Task<IActionResult> Cancel(int id, [FromBody] CancelStockCountRequest body, CancellationToken cancellationToken)
        => HandleResult(await counts.CancelAsync(id, body, cancellationToken));
}
