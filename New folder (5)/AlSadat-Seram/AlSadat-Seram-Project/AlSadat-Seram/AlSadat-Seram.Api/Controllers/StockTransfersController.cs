using Application.CommonPagination;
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
    IStockTransferRequestService requests,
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

    /// <summary>The current user's own requests for goods out of other keepers' warehouses (D146).</summary>
    [HttpGet("requests")]
    [Authorize(Policy = InventoryPermissions.TransfersCreate)]
    public async Task<IActionResult> MyRequests([FromQuery] PageRequest query, CancellationToken cancellationToken)
        => HandleResult(await requests.ListMineAsync(query, cancellationToken));

    /// <summary>One request. Any signed-in user: the service answers only its requester and its deciders.</summary>
    [HttpGet("requests/{id:int}")]
    [Authorize]
    public async Task<IActionResult> GetRequest(int id, CancellationToken cancellationToken)
        => HandleResult(await requests.GetAsync(id, cancellationToken));

    /// <summary>Asks for goods out of a warehouse the user doesn't keep → 201 with the request's id.</summary>
    [HttpPost("requests")]
    [Authorize(Policy = InventoryPermissions.TransfersCreate)]
    public async Task<IActionResult> Ask([FromBody] CreateStockTransferRequestRequest body, CancellationToken cancellationToken)
        => HandleResult(await requests.CreateAsync(body, cancellationToken));

    /// <summary>
    /// Approves a request with the quantities let go (D148) → <c>{ id, number }</c> of the transfer. Any
    /// signed-in user: the source's keeper needs no permission for it, the service checks.
    /// </summary>
    [HttpPost("requests/{id:int}/approve")]
    [Authorize]
    public async Task<IActionResult> ApproveRequest(int id, [FromBody] ApproveStockTransferRequestRequest body, CancellationToken cancellationToken)
        => HandleResult(await requests.ApproveAsync(id, body, cancellationToken));
}
