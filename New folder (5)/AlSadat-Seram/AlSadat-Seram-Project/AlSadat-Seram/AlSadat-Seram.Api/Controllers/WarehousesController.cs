using Application.DTOs.Inventory;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Warehouses, screen 35 (contract M4 §2.3). Deactivate, activate and opening stock come later (D129, M4-S3).</summary>
[Route("api/warehouses")]
public sealed class WarehousesController(
    IWarehouseService warehouses,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>Every warehouse, the default first; the inactive ones with <c>includeInactive=true</c>.</summary>
    [HttpGet]
    [Authorize(Policy = InventoryPermissions.WarehousesView)]
    public async Task<IActionResult> List([FromQuery] WarehouseListQuery query, CancellationToken cancellationToken)
        => HandleResult(await warehouses.ListAsync(query, cancellationToken));

    /// <summary>New warehouse → 201 <c>{ id }</c>.</summary>
    [HttpPost]
    [Authorize(Policy = InventoryPermissions.WarehousesCreate)]
    public async Task<IActionResult> Add([FromBody] SaveWarehouseRequest body, CancellationToken cancellationToken)
        => HandleResult(await warehouses.AddAsync(body, cancellationToken));

    /// <summary>Edits a warehouse's names, keeper or default.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = InventoryPermissions.WarehousesUpdate)]
    public async Task<IActionResult> Update(int id, [FromBody] SaveWarehouseRequest body, CancellationToken cancellationToken)
        => HandleResult(await warehouses.UpdateAsync(id, body, cancellationToken));
}
