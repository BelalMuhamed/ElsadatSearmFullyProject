using Application.DTOs.Files;
using Application.DTOs.Inventory;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Warehouses, screen 35 (contract M4 §2.3), with their opening-stock import (§1.10).</summary>
[Route("api/warehouses")]
public sealed class WarehousesController(
    IWarehouseService warehouses,
    IOpeningStockService openingStock,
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

    /// <summary>What deactivating would move and where it can go.</summary>
    [HttpGet("{id:int}/deactivate-preview")]
    [Authorize(Policy = InventoryPermissions.WarehousesDeactivate)]
    public async Task<IActionResult> DeactivatePreview(int id, CancellationToken cancellationToken)
        => HandleResult(await warehouses.DeactivatePreviewAsync(id, cancellationToken));

    /// <summary>Moves its stock to the target in one transfer and deactivates it → <c>{ transferId, transferNumber }</c>.</summary>
    [HttpPost("{id:int}/deactivate")]
    [Authorize(Policy = InventoryPermissions.WarehousesDeactivate)]
    public async Task<IActionResult> Deactivate(int id, [FromBody] DeactivateWarehouseRequest body, CancellationToken cancellationToken)
        => HandleResult(await warehouses.DeactivateAsync(id, body, cancellationToken));

    /// <summary>Makes an inactive warehouse active again, empty.</summary>
    [HttpPost("{id:int}/activate")]
    [Authorize(Policy = InventoryPermissions.WarehousesDeactivate)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
        => HandleResult(await warehouses.ActivateAsync(id, cancellationToken));

    /// <summary>The empty opening-stock sheet (code, quantity, unit cost).</summary>
    [HttpGet("{id:int}/opening-stock/template")]
    [Authorize(Policy = InventoryPermissions.WarehousesUpdate)]
    public async Task<IActionResult> OpeningStockTemplate(int id, CancellationToken cancellationToken)
        => HandleFile(await openingStock.TemplateAsync(id, cancellationToken));

    /// <summary>Checks an opening-stock file; nothing is saved (D61).</summary>
    [HttpPost("{id:int}/opening-stock/preview")]
    [Authorize(Policy = InventoryPermissions.WarehousesUpdate)]
    public async Task<IActionResult> OpeningStockPreview(int id, [Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await openingStock.PreviewAsync(id, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>Adds the valid rows and one opening entry → <c>{ added, skipped, journalEntryNumber }</c> (D125).</summary>
    [HttpPost("{id:int}/opening-stock")]
    [Authorize(Policy = InventoryPermissions.WarehousesUpdate)]
    public async Task<IActionResult> OpeningStockImport(int id, [Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await openingStock.ImportAsync(id, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>The file's wrong rows with their reasons, as Excel.</summary>
    [HttpPost("{id:int}/opening-stock/errors")]
    [Authorize(Policy = InventoryPermissions.WarehousesUpdate)]
    public async Task<IActionResult> OpeningStockErrors(int id, [Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleFile(await openingStock.ErrorsFileAsync(id, new AttachmentUpload(content, file.FileName), cancellationToken));
    }
}
