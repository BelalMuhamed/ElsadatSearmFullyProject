using Application.DTOs.Files;
using Application.DTOs.Inventory;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Import;
using Application.Services.contract.Inventory;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Infrastructure.Services.Inventory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.ComponentModel.DataAnnotations;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Products, screens 31 and 32 (contract M4 §2.1).</summary>
[Route("api/products")]
public sealed class ProductsController(
    IProductService products,
    IImportService import,
    ProductImportDefinition importDefinition,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>One page of products, by name.</summary>
    [HttpGet]
    [Authorize(Policy = InventoryPermissions.ProductsView)]
    public async Task<IActionResult> List([FromQuery] ProductListQuery query, CancellationToken cancellationToken)
        => HandleResult(await products.ListAsync(query, cancellationToken));

    /// <summary>The products as Excel or PDF.</summary>
    [HttpGet("export")]
    [Authorize(Policy = InventoryPermissions.ProductsExport)]
    public async Task<IActionResult> Export([FromQuery] ProductExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await products.ExportAsync(query, cancellationToken));

    /// <summary>The product file head and its warehouse cards.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = InventoryPermissions.ProductsView)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => HandleResult(await products.GetAsync(id, cancellationToken));

    /// <summary>New product → 201 <c>{ id }</c>; the image is uploaded after it.</summary>
    [HttpPost]
    [Authorize(Policy = InventoryPermissions.ProductsCreate)]
    public async Task<IActionResult> Add([FromBody] SaveProductRequest body, CancellationToken cancellationToken)
        => HandleResult(await products.AddAsync(body, cancellationToken));

    /// <summary>Edits a product.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = InventoryPermissions.ProductsUpdate)]
    public async Task<IActionResult> Update(int id, [FromBody] SaveProductRequest body, CancellationToken cancellationToken)
        => HandleResult(await products.UpdateAsync(id, body, cancellationToken));

    /// <summary>Takes a product out of new documents.</summary>
    [HttpPost("{id:int}/deactivate")]
    [Authorize(Policy = InventoryPermissions.ProductsUpdate)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
        => HandleResult(await products.SetActiveAsync(id, isActive: false, cancellationToken));

    /// <summary>Puts it back.</summary>
    [HttpPost("{id:int}/activate")]
    [Authorize(Policy = InventoryPermissions.ProductsUpdate)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
        => HandleResult(await products.SetActiveAsync(id, isActive: true, cancellationToken));

    /// <summary>The product's image; any signed-in user, since products show in other modules' lists.</summary>
    /// <remarks>Outside the 100 requests a minute (D138): a list page asks for one small image per row.</remarks>
    [HttpGet("{id:int}/image")]
    [Authorize]
    [DisableRateLimiting]
    public async Task<IActionResult> Image(int id, CancellationToken cancellationToken)
        => HandleFile(await products.GetImageAsync(id, cancellationToken));

    /// <summary>Replaces the product's image with a PNG, JPEG or WEBP picture.</summary>
    [HttpPut("{id:int}/image")]
    [Authorize(Policy = InventoryPermissions.ProductsUpdate)]
    public async Task<IActionResult> SetImage(int id, [Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await products.SetImageAsync(id, new AttachmentUpload(content, file.FileName), file.Length, cancellationToken));
    }

    /// <summary>Removes the product's image.</summary>
    [HttpDelete("{id:int}/image")]
    [Authorize(Policy = InventoryPermissions.ProductsUpdate)]
    public async Task<IActionResult> RemoveImage(int id, CancellationToken cancellationToken)
        => HandleResult(await products.RemoveImageAsync(id, cancellationToken));

    /// <summary>The empty import sheet.</summary>
    [HttpGet("import/template")]
    [Authorize(Policy = InventoryPermissions.ProductsImport)]
    public async Task<IActionResult> ImportTemplate(CancellationToken cancellationToken)
        => HandleFile(await import.TemplateAsync(importDefinition, cancellationToken));

    /// <summary>Checks an uploaded file; nothing is saved (D61).</summary>
    [HttpPost("import/preview")]
    [Authorize(Policy = InventoryPermissions.ProductsImport)]
    public async Task<IActionResult> ImportPreview([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await import.PreviewAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>Adds the valid rows in one transaction; the rest come back as skipped (D62).</summary>
    [HttpPost("import")]
    [Authorize(Policy = InventoryPermissions.ProductsImport)]
    public async Task<IActionResult> Import([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await import.ImportAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>The file's wrong rows with their reasons, as Excel.</summary>
    [HttpPost("import/errors")]
    [Authorize(Policy = InventoryPermissions.ProductsImport)]
    public async Task<IActionResult> ImportErrors([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleFile(await import.ErrorsFileAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }
}
