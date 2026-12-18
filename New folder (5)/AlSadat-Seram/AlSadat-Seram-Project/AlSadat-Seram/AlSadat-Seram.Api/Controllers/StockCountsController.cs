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

/// <summary>Stock counts, screen 34 (contract M4 §2.7).</summary>
[Route("api/stock-counts")]
public sealed class StockCountsController(
    IStockCountService counts,
    IStockCountFileService files,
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

    /// <summary>Sets the stock to what was counted and posts the difference → <c>{ journalEntryNumber }</c>.</summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = InventoryPermissions.StockCountsApprove)]
    public async Task<IActionResult> Approve(int id, CancellationToken cancellationToken)
        => HandleResult(await counts.ApproveAsync(id, cancellationToken));

    /// <summary>Cancels a running count; nothing moves.</summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Policy = InventoryPermissions.StockCountsCreate)]
    public async Task<IActionResult> Cancel(int id, [FromBody] CancelStockCountRequest body, CancellationToken cancellationToken)
        => HandleResult(await counts.CancelAsync(id, body, cancellationToken));

    /// <summary>The sheet to count on, A4, without the book quantities.</summary>
    [HttpGet("{id:int}/sheet")]
    [Authorize(Policy = InventoryPermissions.StockCountsView)]
    public async Task<IActionResult> Sheet(int id, CancellationToken cancellationToken)
        => HandleFile(await files.SheetAsync(id, cancellationToken));

    /// <summary>The count, or the differences report with <c>differencesOnly=true</c>.</summary>
    [HttpGet("{id:int}/export")]
    [Authorize(Policy = InventoryPermissions.StockCountsView)]
    public async Task<IActionResult> Export(int id, [FromQuery] StockCountExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await files.ExportAsync(id, query, cancellationToken));

    /// <summary>The empty import sheet (code, counted, note).</summary>
    [HttpGet("{id:int}/import/template")]
    [Authorize(Policy = InventoryPermissions.StockCountsCreate)]
    public async Task<IActionResult> ImportTemplate(int id, CancellationToken cancellationToken)
        => HandleFile(await files.TemplateAsync(id, cancellationToken));

    /// <summary>Checks a file of counted quantities; nothing is saved (D61).</summary>
    [HttpPost("{id:int}/import/preview")]
    [Authorize(Policy = InventoryPermissions.StockCountsCreate)]
    public async Task<IActionResult> ImportPreview(int id, [Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await files.PreviewAsync(id, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>Writes the valid rows on the sheet (D62).</summary>
    [HttpPost("{id:int}/import")]
    [Authorize(Policy = InventoryPermissions.StockCountsCreate)]
    public async Task<IActionResult> Import(int id, [Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await files.ImportAsync(id, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>The file's wrong rows with their reasons, as Excel.</summary>
    [HttpPost("{id:int}/import/errors")]
    [Authorize(Policy = InventoryPermissions.StockCountsCreate)]
    public async Task<IActionResult> ImportErrors(int id, [Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleFile(await files.ErrorsFileAsync(id, new AttachmentUpload(content, file.FileName), cancellationToken));
    }
}
