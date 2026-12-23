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

/// <summary>Purchase invoices, screens 22 and 23 (contract M6 §2.1, §2.2, §2.6).</summary>
[Route("api/purchase-invoices")]
public sealed class PurchaseInvoicesController(
    IPurchaseInvoiceService invoices,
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
