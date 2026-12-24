using Application.DTOs.Files;
using Application.DTOs.Purchases;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Purchases;
using Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Purchase invoices, screens 22–24 (contract M6 §2.1–§2.8).</summary>
[Route("api/purchase-invoices")]
public sealed class PurchaseInvoicesController(
    IPurchaseInvoiceService invoices,
    IPurchaseInvoiceDetailsService details,
    IPurchaseConfirmationService confirmation,
    IPurchaseCancellationService cancellation,
    IPurchaseCancelRequestService cancelRequests,
    IPurchaseReturnService returns,
    IPurchasePrintService prints,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>One page of invoices, newest first, with the tiles above it.</summary>
    [HttpGet]
    [Authorize(Policy = PurchasesPermissions.InvoicesView)]
    public async Task<IActionResult> List([FromQuery] PurchaseInvoiceListQuery query, CancellationToken cancellationToken)
        => HandleResult(await invoices.ListAsync(query, cancellationToken));

    /// <summary>The invoices as Excel or PDF.</summary>
    [HttpGet("export")]
    [Authorize(Policy = PurchasesPermissions.InvoicesExport)]
    public async Task<IActionResult> Export([FromQuery] PurchaseInvoiceExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await invoices.ExportAsync(query, cancellationToken));

    /// <summary>The latest invoice of a supplier with the same paper number, for a warning (D168); null when none.</summary>
    [HttpGet("supplier-number")]
    [Authorize(Policy = PermissionPolicies.PurchaseInvoiceWrite)]
    public async Task<IActionResult> SupplierNumber(
        [FromQuery] int supplierId, [FromQuery] string? number, [FromQuery] int? exceptId, CancellationToken cancellationToken)
        => HandleResult(await invoices.SupplierNumberAsync(supplierId, number, exceptId, cancellationToken));

    /// <summary>What each product last cost, from any supplier: <c>productIds=1,2</c>.</summary>
    [HttpGet("last-prices")]
    [Authorize(Policy = PermissionPolicies.PurchaseInvoiceWrite)]
    public async Task<IActionResult> LastPrices([FromQuery] string? productIds, CancellationToken cancellationToken)
        => HandleResult(await invoices.LastPricesAsync(productIds, cancellationToken));

    /// <summary>One invoice, for its page and its edit form.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = PurchasesPermissions.InvoicesView)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => HandleResult(await details.GetAsync(id, cancellationToken));

    /// <summary>What confirming with this split would do; writes nothing.</summary>
    [HttpPost("{id:int}/confirm-preview")]
    [Authorize(Policy = PurchasesPermissions.InvoicesConfirm)]
    public async Task<IActionResult> ConfirmPreview(int id, [FromBody] PurchaseReceiptsRequest body, CancellationToken cancellationToken)
        => HandleResult(await confirmation.PreviewAsync(id, body, cancellationToken));

    /// <summary>Confirms it: number, stock, entry and notifications together.</summary>
    [HttpPost("{id:int}/confirm")]
    [Authorize(Policy = PurchasesPermissions.InvoicesConfirm)]
    public async Task<IActionResult> Confirm(int id, [FromBody] ConfirmPurchaseInvoiceRequest body, CancellationToken cancellationToken)
        => HandleResult(await confirmation.ConfirmAsync(id, body, cancellationToken));

    /// <summary>Cancels a confirmed invoice at once.</summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Policy = PurchasesPermissions.InvoicesApprove)]
    public async Task<IActionResult> Cancel(int id, [FromBody] CancelPurchaseInvoiceRequest body, CancellationToken cancellationToken)
        => HandleResult(await cancellation.CancelAsync(id, body.Reason, cancellationToken));

    /// <summary>Asks for a cancellation → 201 with the request's id.</summary>
    [HttpPost("{id:int}/cancel-requests")]
    [Authorize(Policy = PurchasesPermissions.InvoicesUpdate)]
    public async Task<IActionResult> RequestCancel(int id, [FromBody] CancelPurchaseInvoiceRequest body, CancellationToken cancellationToken)
        => HandleResult(await cancelRequests.SubmitAsync(id, body.Reason, cancellationToken));

    /// <summary>What one warehouse received, without prices. No code needed for its keepers (D170), so the service checks who asks.</summary>
    [HttpGet("{id:int}/receipts/{warehouseId:int}")]
    [Authorize]
    public async Task<IActionResult> Receipt(int id, int warehouseId, CancellationToken cancellationToken)
        => HandleResult(await details.ReceiptAsync(id, warehouseId, cancellationToken));

    /// <summary>What can go back of it now, and from which warehouses, for the return form.</summary>
    [HttpGet("{id:int}/returnable")]
    [Authorize(Policy = PermissionPolicies.PurchaseReturnWrite)]
    public async Task<IActionResult> Returnable(int id, CancellationToken cancellationToken)
        => HandleResult(await returns.ReturnableAsync(id, cancellationToken));

    /// <summary>The invoice as an A4 PDF, with prices.</summary>
    [HttpGet("{id:int}/print")]
    [Authorize(Policy = PurchasesPermissions.InvoicesView)]
    [Authorize(Policy = PermissionPolicies.PurchasePrices)]
    public async Task<IActionResult> Print(int id, CancellationToken cancellationToken)
        => HandleFile(await prints.InvoiceAsync(id, cancellationToken));

    /// <summary>The receipt slip of one warehouse as an A4 PDF; open to whoever may read it.</summary>
    [HttpGet("{id:int}/receipts/{warehouseId:int}/print")]
    [Authorize]
    public async Task<IActionResult> PrintReceipt(int id, int warehouseId, CancellationToken cancellationToken)
        => HandleFile(await prints.ReceiptAsync(id, warehouseId, cancellationToken));

    /// <summary>New draft → 201 <c>{ id }</c>.</summary>
    [HttpPost]
    [Authorize(Policy = PurchasesPermissions.InvoicesCreate)]
    public async Task<IActionResult> Create([FromBody] SavePurchaseInvoiceRequest body, CancellationToken cancellationToken)
        => HandleResult(await invoices.CreateAsync(body, cancellationToken));

    /// <summary>Replaces a draft.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = PurchasesPermissions.InvoicesUpdate)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePurchaseInvoiceRequest body, CancellationToken cancellationToken)
        => HandleResult(await invoices.UpdateAsync(id, body, cancellationToken));

    /// <summary>Deletes a draft.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = PurchasesPermissions.InvoicesDelete)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => HandleResult(await invoices.DeleteAsync(id, cancellationToken));

    /// <summary>The empty lines sheet.</summary>
    [HttpGet("lines/template")]
    [Authorize(Policy = PermissionPolicies.PurchaseInvoiceWrite)]
    public async Task<IActionResult> LinesTemplate(CancellationToken cancellationToken)
        => HandleFile(await invoices.LinesTemplateAsync(cancellationToken));

    /// <summary>Reads a lines file for the form; nothing is saved.</summary>
    [HttpPost("lines/import")]
    [Authorize(Policy = PermissionPolicies.PurchaseInvoiceWrite)]
    public async Task<IActionResult> ReadLines([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await invoices.ReadLinesAsync(new AttachmentUpload(content, file.FileName), cancellationToken));
    }
}
