using Application.DTOs.Files;
using Application.DTOs.FinanceDtos;
using Application.DTOs.Parties;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Import;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Parties;
using Application.Services.contract.Purchases;
using Domain.Common;
using Infrastructure.Services.Parties;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Suppliers, screens 28 and 29 (contract M5 §2.2).</summary>
[Route("api/suppliers")]
public sealed class SuppliersController(
    ISupplierService suppliers,
    IOpeningBalanceService openingBalances,
    ISupplierPurchasesService purchases,
    IImportService import,
    SupplierImportDefinition importDefinition,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>One page of suppliers, by name.</summary>
    [HttpGet]
    [Authorize(Policy = PurchasesPermissions.SuppliersView)]
    public async Task<IActionResult> List([FromQuery] SupplierListQuery query, CancellationToken cancellationToken)
        => HandleResult(await suppliers.ListAsync(query, cancellationToken));

    /// <summary>The suppliers as Excel or PDF.</summary>
    [HttpGet("export")]
    [Authorize(Policy = PurchasesPermissions.SuppliersExport)]
    public async Task<IActionResult> Export([FromQuery] SupplierExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await suppliers.ExportAsync(query, cancellationToken));

    /// <summary>Who already has a phone number, for the form; null when nobody.</summary>
    [HttpGet("phone-owner")]
    [Authorize(Policy = PermissionPolicies.SupplierWrite)]
    public async Task<IActionResult> PhoneOwner([FromQuery] string? phone, [FromQuery] int? exceptId, CancellationToken cancellationToken)
        => HandleResult(await suppliers.PhoneOwnerAsync(phone, exceptId, cancellationToken));

    /// <summary>The supplier's file.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = PurchasesPermissions.SuppliersView)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => HandleResult(await suppliers.GetAsync(id, cancellationToken));

    /// <summary>What we bought from them this year, since when, and what the most (contract M6 §2.9).</summary>
    [HttpGet("{id:int}/purchases-summary")]
    [Authorize(Policy = PurchasesPermissions.InvoicesView)]
    public async Task<IActionResult> PurchasesSummary(int id, CancellationToken cancellationToken)
        => HandleResult(await purchases.SummaryAsync(id, cancellationToken));

    /// <summary>New supplier → 201 <c>{ id }</c>.</summary>
    [HttpPost]
    [Authorize(Policy = PurchasesPermissions.SuppliersCreate)]
    public async Task<IActionResult> Add([FromBody] SaveSupplierRequest body, CancellationToken cancellationToken)
        => HandleResult(await suppliers.AddAsync(body, cancellationToken));

    /// <summary>Edits a supplier.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = PurchasesPermissions.SuppliersUpdate)]
    public async Task<IActionResult> Update(int id, [FromBody] SaveSupplierRequest body, CancellationToken cancellationToken)
        => HandleResult(await suppliers.UpdateAsync(id, body, cancellationToken));

    /// <summary>Takes a supplier out of new purchases.</summary>
    [HttpPost("{id:int}/deactivate")]
    [Authorize(Policy = PurchasesPermissions.SuppliersDeactivate)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
        => HandleResult(await suppliers.SetActiveAsync(id, isActive: false, cancellationToken));

    /// <summary>Puts them back.</summary>
    [HttpPost("{id:int}/activate")]
    [Authorize(Policy = PurchasesPermissions.SuppliersDeactivate)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
        => HandleResult(await suppliers.SetActiveAsync(id, isActive: true, cancellationToken));

    /// <summary>The account statement; needs the balance permission too.</summary>
    [HttpGet("{id:int}/statement")]
    [Authorize(Policy = PurchasesPermissions.SuppliersView)]
    [Authorize(Policy = PurchasesPermissions.SuppliersViewBalance)]
    public async Task<IActionResult> Statement(int id, [FromQuery] AccountStatementQuery query, CancellationToken cancellationToken)
        => HandleResult(await suppliers.StatementAsync(id, query, cancellationToken));

    /// <summary>The statement as Excel or PDF.</summary>
    [HttpGet("{id:int}/statement/export")]
    [Authorize(Policy = PurchasesPermissions.SuppliersExport)]
    [Authorize(Policy = PurchasesPermissions.SuppliersViewBalance)]
    public async Task<IActionResult> ExportStatement(int id, [FromQuery] AccountStatementExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await suppliers.ExportStatementAsync(id, query, cancellationToken));

    /// <summary>The statement printed on A4.</summary>
    [HttpGet("{id:int}/statement/print")]
    [Authorize(Policy = PurchasesPermissions.SuppliersView)]
    [Authorize(Policy = PurchasesPermissions.SuppliersViewBalance)]
    public async Task<IActionResult> PrintStatement(int id, [FromQuery] AccountStatementPrintQuery query, CancellationToken cancellationToken)
        => HandleFile(await suppliers.PrintStatementAsync(id, query, cancellationToken));

    /// <summary>The empty import sheet.</summary>
    [HttpGet("import/template")]
    [Authorize(Policy = PurchasesPermissions.SuppliersImport)]
    public async Task<IActionResult> ImportTemplate(CancellationToken cancellationToken)
        => HandleFile(await import.TemplateAsync(importDefinition, cancellationToken));

    /// <summary>Checks an uploaded file; nothing is saved (D61).</summary>
    [HttpPost("import/preview")]
    [Authorize(Policy = PurchasesPermissions.SuppliersImport)]
    public async Task<IActionResult> ImportPreview([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await import.PreviewAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>Adds the valid rows in one transaction; the rest come back as skipped (D62).</summary>
    [HttpPost("import")]
    [Authorize(Policy = PurchasesPermissions.SuppliersImport)]
    public async Task<IActionResult> Import([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await import.ImportAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>The file's wrong rows with their reasons, as Excel.</summary>
    [HttpPost("import/errors")]
    [Authorize(Policy = PurchasesPermissions.SuppliersImport)]
    public async Task<IActionResult> ImportErrors([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleFile(await import.ErrorsFileAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>The empty opening-balances sheet; needs the balance permission too, like the rest of them.</summary>
    [HttpGet("opening-balances/import/template")]
    [Authorize(Policy = PurchasesPermissions.SuppliersImport)]
    [Authorize(Policy = PurchasesPermissions.SuppliersViewBalance)]
    public async Task<IActionResult> OpeningTemplate(CancellationToken cancellationToken)
        => HandleFile(await openingBalances.TemplateAsync(OpeningBalanceParty.Suppliers, cancellationToken));

    /// <summary>Checks an opening-balances file and adds it up; nothing is saved (D61).</summary>
    [HttpPost("opening-balances/import/preview")]
    [Authorize(Policy = PurchasesPermissions.SuppliersImport)]
    [Authorize(Policy = PurchasesPermissions.SuppliersViewBalance)]
    public async Task<IActionResult> OpeningPreview([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await openingBalances.PreviewAsync(OpeningBalanceParty.Suppliers, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>Posts the valid rows in one entry; the rest come back as skipped (D62).</summary>
    [HttpPost("opening-balances/import")]
    [Authorize(Policy = PurchasesPermissions.SuppliersImport)]
    [Authorize(Policy = PurchasesPermissions.SuppliersViewBalance)]
    public async Task<IActionResult> OpeningImport([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await openingBalances.ImportAsync(OpeningBalanceParty.Suppliers, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>The opening-balances file's wrong rows with their reasons, as Excel.</summary>
    [HttpPost("opening-balances/import/errors")]
    [Authorize(Policy = PurchasesPermissions.SuppliersImport)]
    [Authorize(Policy = PurchasesPermissions.SuppliersViewBalance)]
    public async Task<IActionResult> OpeningErrors([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleFile(await openingBalances.ErrorsFileAsync(OpeningBalanceParty.Suppliers, new AttachmentUpload(content, file.FileName), cancellationToken));
    }
}
