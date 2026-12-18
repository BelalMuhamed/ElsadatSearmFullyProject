using Application.DTOs.Inventory;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Transfers between warehouses, screen 33 (contract M4 §2.6). No edit, delete or cancel (§1.8).</summary>
[Route("api/stock-transfers")]
public sealed class StockTransfersController(
    IStockTransferService transfers,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>A page of the transfers, newest first.</summary>
    [HttpGet]
    [Authorize(Policy = InventoryPermissions.TransfersView)]
    public async Task<IActionResult> List([FromQuery] StockTransferListQuery query, CancellationToken cancellationToken)
        => HandleResult(await transfers.ListAsync(query, cancellationToken));

    /// <summary>One transfer with its lines.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = InventoryPermissions.TransfersView)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => HandleResult(await transfers.GetAsync(id, cancellationToken));

    /// <summary>The transfer slip on A4.</summary>
    [HttpGet("{id:int}/print")]
    [Authorize(Policy = InventoryPermissions.TransfersView)]
    public async Task<IActionResult> Print(int id, CancellationToken cancellationToken)
        => HandleFile(await transfers.PrintAsync(id, cancellationToken));

    /// <summary>Confirms a transfer → 201 <c>{ id, number }</c>.</summary>
    [HttpPost]
    [Authorize(Policy = InventoryPermissions.TransfersCreate)]
    public async Task<IActionResult> Create([FromBody] CreateStockTransferRequest body, CancellationToken cancellationToken)
        => HandleResult(await transfers.CreateAsync(body, cancellationToken));
}
