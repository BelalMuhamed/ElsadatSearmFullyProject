using Application.DTOs.Purchases;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Purchases;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Purchase returns, screen 25 (contract M6 §2.5, §2.7, §2.8).</summary>
[Route("api/purchase-returns")]
public sealed class PurchaseReturnsController(
    IPurchaseReturnService returns,
    IPurchaseReturnReadService reads,
    IPurchaseReturnCancellationService cancellation,
    IPurchaseReturnCancelRequestService cancelRequests,
    IPurchasePrintService prints,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>One page of returns, newest first.</summary>
    [HttpGet]
    [Authorize(Policy = PurchasesPermissions.ReturnsView)]
    public async Task<IActionResult> List([FromQuery] PurchaseReturnListQuery query, CancellationToken cancellationToken)
        => HandleResult(await reads.ListAsync(query, cancellationToken));

    /// <summary>The returns as Excel or PDF.</summary>
    [HttpGet("export")]
    [Authorize(Policy = PurchasesPermissions.ReturnsExport)]
    public async Task<IActionResult> Export([FromQuery] PurchaseReturnExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await reads.ExportAsync(query, cancellationToken));

    /// <summary>One return, for its page and its edit form.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = PurchasesPermissions.ReturnsView)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => HandleResult(await reads.GetAsync(id, cancellationToken));

    /// <summary>What a return is worth and its entry; writes nothing.</summary>
    [HttpPost("preview")]
    [Authorize(Policy = PermissionPolicies.PurchaseReturnWrite)]
    public async Task<IActionResult> Preview([FromBody] SavePurchaseReturnRequest body, CancellationToken cancellationToken)
        => HandleResult(await returns.PreviewAsync(body, cancellationToken));

    /// <summary>New draft, or with <c>confirm</c> a confirmed return → 201. The service checks the confirm permission.</summary>
    [HttpPost]
    [Authorize(Policy = PurchasesPermissions.ReturnsCreate)]
    public async Task<IActionResult> Create([FromBody] SavePurchaseReturnRequest body, CancellationToken cancellationToken)
        => HandleResult(await returns.CreateAsync(body, cancellationToken));

    /// <summary>Replaces a draft, and with <c>confirm</c> confirms it. The service checks the confirm permission.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = PurchasesPermissions.ReturnsUpdate)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePurchaseReturnRequest body, CancellationToken cancellationToken)
        => HandleResult(await returns.UpdateAsync(id, body, cancellationToken));

    /// <summary>Deletes a draft.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = PurchasesPermissions.ReturnsDelete)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => HandleResult(await returns.DeleteAsync(id, cancellationToken));

    /// <summary>Cancels a confirmed return at once.</summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Policy = PurchasesPermissions.ReturnsApprove)]
    public async Task<IActionResult> Cancel(int id, [FromBody] CancelPurchaseReturnRequest body, CancellationToken cancellationToken)
        => HandleResult(await cancellation.CancelAsync(id, body.Reason, cancellationToken));

    /// <summary>Asks for a cancellation → 201 with the request's id.</summary>
    [HttpPost("{id:int}/cancel-requests")]
    [Authorize(Policy = PurchasesPermissions.ReturnsUpdate)]
    public async Task<IActionResult> RequestCancel(int id, [FromBody] CancelPurchaseReturnRequest body, CancellationToken cancellationToken)
        => HandleResult(await cancelRequests.SubmitAsync(id, body.Reason, cancellationToken));

    /// <summary>What leaves one warehouse, without prices. No code needed for its keepers (D170), so the service checks who asks.</summary>
    [HttpGet("{id:int}/slips/{warehouseId:int}")]
    [Authorize]
    public async Task<IActionResult> Slip(int id, int warehouseId, CancellationToken cancellationToken)
        => HandleResult(await reads.SlipAsync(id, warehouseId, cancellationToken));

    /// <summary>The return as an A4 PDF, with prices.</summary>
    [HttpGet("{id:int}/print")]
    [Authorize(Policy = PurchasesPermissions.ReturnsView)]
    [Authorize(Policy = PermissionPolicies.PurchasePrices)]
    public async Task<IActionResult> Print(int id, CancellationToken cancellationToken)
        => HandleFile(await prints.ReturnAsync(id, cancellationToken));

    /// <summary>The issue slip of one warehouse as an A4 PDF; open to whoever may read it.</summary>
    [HttpGet("{id:int}/slips/{warehouseId:int}/print")]
    [Authorize]
    public async Task<IActionResult> PrintSlip(int id, int warehouseId, CancellationToken cancellationToken)
        => HandleFile(await prints.ReturnSlipAsync(id, warehouseId, cancellationToken));
}
