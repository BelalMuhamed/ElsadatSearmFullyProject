using Application.DTOs.Files;
using Application.DTOs.FinanceDtos;
using Application.DTOs.Loyalty;
using Application.DTOs.Parties;
using Application.DTOs.Users;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Import;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Loyalty;
using Application.Services.contract.Parties;
using Domain.Common;
using Infrastructure.Services.Parties;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Customers, screens 26 and 27 (contract M5 §2.1).</summary>
[Route("api/customers")]
public sealed class CustomersController(
    ICustomerService customers,
    ILoyaltyPointsService points,
    IOpeningBalanceService openingBalances,
    IImportService import,
    CustomerImportDefinition importDefinition,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>One page of customers, by name.</summary>
    [HttpGet]
    [Authorize(Policy = SalesPermissions.CustomersView)]
    public async Task<IActionResult> List([FromQuery] CustomerListQuery query, CancellationToken cancellationToken)
        => HandleResult(await customers.ListAsync(query, cancellationToken));

    /// <summary>The customers as Excel or PDF.</summary>
    [HttpGet("export")]
    [Authorize(Policy = SalesPermissions.CustomersExport)]
    public async Task<IActionResult> Export([FromQuery] CustomerExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await customers.ExportAsync(query, cancellationToken));

    /// <summary>Who already has a phone number, for the form; null when nobody.</summary>
    [HttpGet("phone-owner")]
    [Authorize(Policy = PermissionPolicies.CustomerWrite)]
    public async Task<IActionResult> PhoneOwner([FromQuery] string? phone, [FromQuery] int? exceptId, CancellationToken cancellationToken)
        => HandleResult(await customers.PhoneOwnerAsync(phone, exceptId, cancellationToken));

    /// <summary>The customer's file.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = SalesPermissions.CustomersView)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => HandleResult(await customers.GetAsync(id, cancellationToken));

    /// <summary>New customer → 201 <c>{ id }</c>.</summary>
    [HttpPost]
    [Authorize(Policy = SalesPermissions.CustomersCreate)]
    public async Task<IActionResult> Add([FromBody] SaveCustomerRequest body, CancellationToken cancellationToken)
        => HandleResult(await customers.AddAsync(body, cancellationToken));

    /// <summary>Edits a customer.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = SalesPermissions.CustomersUpdate)]
    public async Task<IActionResult> Update(int id, [FromBody] SaveCustomerRequest body, CancellationToken cancellationToken)
        => HandleResult(await customers.UpdateAsync(id, body, cancellationToken));

    /// <summary>Suspends the customer and their login, with a reason (D157).</summary>
    [HttpPost("{id:int}/suspend")]
    [Authorize(Policy = SalesPermissions.CustomersDeactivate)]
    public async Task<IActionResult> Suspend(int id, [FromBody] SuspendUserRequest body, CancellationToken cancellationToken)
        => HandleResult(await customers.SuspendAsync(id, body, cancellationToken));

    /// <summary>Lets a suspended customer back.</summary>
    [HttpPost("{id:int}/reactivate")]
    [Authorize(Policy = SalesPermissions.CustomersDeactivate)]
    public async Task<IActionResult> Reactivate(int id, CancellationToken cancellationToken)
        => HandleResult(await customers.ReactivateAsync(id, cancellationToken));

    /// <summary>The customer's points and their history.</summary>
    [HttpGet("{id:int}/points")]
    [Authorize(Policy = SalesPermissions.CustomersView)]
    public async Task<IActionResult> Points(int id, [FromQuery] LoyaltyPointsQuery query, CancellationToken cancellationToken)
        => HandleResult(await points.ForCustomerAsync(id, query, cancellationToken));

    /// <summary>The account statement; needs the balance permission too.</summary>
    [HttpGet("{id:int}/statement")]
    [Authorize(Policy = SalesPermissions.CustomersView)]
    [Authorize(Policy = SalesPermissions.CustomersViewBalance)]
    public async Task<IActionResult> Statement(int id, [FromQuery] AccountStatementQuery query, CancellationToken cancellationToken)
        => HandleResult(await customers.StatementAsync(id, query, cancellationToken));

    /// <summary>The statement as Excel or PDF.</summary>
    [HttpGet("{id:int}/statement/export")]
    [Authorize(Policy = SalesPermissions.CustomersExport)]
    [Authorize(Policy = SalesPermissions.CustomersViewBalance)]
    public async Task<IActionResult> ExportStatement(int id, [FromQuery] AccountStatementExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await customers.ExportStatementAsync(id, query, cancellationToken));

    /// <summary>The statement printed on A4.</summary>
    [HttpGet("{id:int}/statement/print")]
    [Authorize(Policy = SalesPermissions.CustomersView)]
    [Authorize(Policy = SalesPermissions.CustomersViewBalance)]
    public async Task<IActionResult> PrintStatement(int id, [FromQuery] AccountStatementPrintQuery query, CancellationToken cancellationToken)
        => HandleFile(await customers.PrintStatementAsync(id, query, cancellationToken));

    /// <summary>The empty import sheet.</summary>
    [HttpGet("import/template")]
    [Authorize(Policy = SalesPermissions.CustomersImport)]
    public async Task<IActionResult> ImportTemplate(CancellationToken cancellationToken)
        => HandleFile(await import.TemplateAsync(importDefinition, cancellationToken));

    /// <summary>Checks an uploaded file; nothing is saved (D61).</summary>
    [HttpPost("import/preview")]
    [Authorize(Policy = SalesPermissions.CustomersImport)]
    public async Task<IActionResult> ImportPreview([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await import.PreviewAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>Adds the valid rows in one transaction; the rest come back as skipped (D62).</summary>
    [HttpPost("import")]
    [Authorize(Policy = SalesPermissions.CustomersImport)]
    public async Task<IActionResult> Import([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await import.ImportAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>The file's wrong rows with their reasons, as Excel.</summary>
    [HttpPost("import/errors")]
    [Authorize(Policy = SalesPermissions.CustomersImport)]
    public async Task<IActionResult> ImportErrors([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleFile(await import.ErrorsFileAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>The empty opening-balances sheet; needs the balance permission too, like the rest of them.</summary>
    [HttpGet("opening-balances/import/template")]
    [Authorize(Policy = SalesPermissions.CustomersImport)]
    [Authorize(Policy = SalesPermissions.CustomersViewBalance)]
    public async Task<IActionResult> OpeningTemplate(CancellationToken cancellationToken)
        => HandleFile(await openingBalances.TemplateAsync(OpeningBalanceParty.Customers, cancellationToken));

    /// <summary>Checks an opening-balances file and adds it up; nothing is saved (D61).</summary>
    [HttpPost("opening-balances/import/preview")]
    [Authorize(Policy = SalesPermissions.CustomersImport)]
    [Authorize(Policy = SalesPermissions.CustomersViewBalance)]
    public async Task<IActionResult> OpeningPreview([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await openingBalances.PreviewAsync(OpeningBalanceParty.Customers, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>Posts the valid rows in one entry; the rest come back as skipped (D62).</summary>
    [HttpPost("opening-balances/import")]
    [Authorize(Policy = SalesPermissions.CustomersImport)]
    [Authorize(Policy = SalesPermissions.CustomersViewBalance)]
    public async Task<IActionResult> OpeningImport([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await openingBalances.ImportAsync(OpeningBalanceParty.Customers, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>The opening-balances file's wrong rows with their reasons, as Excel.</summary>
    [HttpPost("opening-balances/import/errors")]
    [Authorize(Policy = SalesPermissions.CustomersImport)]
    [Authorize(Policy = SalesPermissions.CustomersViewBalance)]
    public async Task<IActionResult> OpeningErrors([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleFile(await openingBalances.ErrorsFileAsync(OpeningBalanceParty.Customers, new AttachmentUpload(content, file.FileName), cancellationToken));
    }
}
