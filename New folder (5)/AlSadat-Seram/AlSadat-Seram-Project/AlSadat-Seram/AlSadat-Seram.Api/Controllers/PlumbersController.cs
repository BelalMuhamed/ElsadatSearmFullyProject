using Application.DTOs.Files;
using Application.DTOs.Loyalty;
using Application.DTOs.Parties;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Import;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Loyalty;
using Application.Services.contract.Parties;
using Domain.Common;
using Infrastructure.Services.Parties;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Plumbers: their list and the basic part of screen 46 (contract M5 §2.3).</summary>
[Route("api/plumbers")]
public sealed class PlumbersController(
    IPlumberService plumbers,
    ILoyaltyPointsService points,
    IImportService import,
    PlumberImportDefinition importDefinition,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>One page of plumbers, by name.</summary>
    [HttpGet]
    [Authorize(Policy = LoyaltyPermissions.PlumbersView)]
    public async Task<IActionResult> List([FromQuery] PlumberListQuery query, CancellationToken cancellationToken)
        => HandleResult(await plumbers.ListAsync(query, cancellationToken));

    /// <summary>The plumbers as Excel or PDF.</summary>
    [HttpGet("export")]
    [Authorize(Policy = LoyaltyPermissions.PlumbersExport)]
    public async Task<IActionResult> Export([FromQuery] PlumberExportQuery query, CancellationToken cancellationToken)
        => HandleFile(await plumbers.ExportAsync(query, cancellationToken));

    /// <summary>The plumber who already has a phone number, for the form; null when nobody.</summary>
    [HttpGet("phone-owner")]
    [Authorize(Policy = PermissionPolicies.PlumberWrite)]
    public async Task<IActionResult> PhoneOwner([FromQuery] string? phone, [FromQuery] int? exceptId, CancellationToken cancellationToken)
        => HandleResult(await plumbers.PhoneOwnerAsync(phone, exceptId, cancellationToken));

    /// <summary>The plumber's file.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = LoyaltyPermissions.PlumbersView)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => HandleResult(await plumbers.GetAsync(id, cancellationToken));

    /// <summary>The plumber's points and their history.</summary>
    [HttpGet("{id:int}/points")]
    [Authorize(Policy = LoyaltyPermissions.PlumbersView)]
    public async Task<IActionResult> Points(int id, [FromQuery] LoyaltyPointsQuery query, CancellationToken cancellationToken)
        => HandleResult(await points.ForPlumberAsync(id, query, cancellationToken));

    /// <summary>New plumber, without a login → 201 <c>{ id }</c>.</summary>
    [HttpPost]
    [Authorize(Policy = LoyaltyPermissions.PlumbersCreate)]
    public async Task<IActionResult> Add([FromBody] SavePlumberRequest body, CancellationToken cancellationToken)
        => HandleResult(await plumbers.AddAsync(body, cancellationToken));

    /// <summary>Edits a plumber, and their login with them.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = LoyaltyPermissions.PlumbersUpdate)]
    public async Task<IActionResult> Update(int id, [FromBody] SavePlumberRequest body, CancellationToken cancellationToken)
        => HandleResult(await plumbers.UpdateAsync(id, body, cancellationToken));

    /// <summary>«اعمله حساب»: a login with the plumber's phone → 201.</summary>
    [HttpPost("{id:int}/account")]
    [Authorize(Policy = LoyaltyPermissions.PlumbersUpdate)]
    public async Task<IActionResult> CreateAccount(int id, CancellationToken cancellationToken)
        => HandleResult(await plumbers.CreateAccountAsync(id, cancellationToken));

    /// <summary>«اعملهم حسابات»: logins for the picked plumbers, with what happened to each (D163).</summary>
    [HttpPost("accounts")]
    [Authorize(Policy = LoyaltyPermissions.PlumbersUpdate)]
    public async Task<IActionResult> CreateAccounts([FromBody] CreatePlumberAccountsRequest body, CancellationToken cancellationToken)
        => HandleResult(await plumbers.CreateAccountsAsync(body.Ids, cancellationToken));

    /// <summary>Deactivates a plumber; the reason is required when they have a login.</summary>
    [HttpPost("{id:int}/deactivate")]
    [Authorize(Policy = LoyaltyPermissions.PlumbersDeactivate)]
    public async Task<IActionResult> Deactivate(
        int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] DeactivatePlumberRequest? body, CancellationToken cancellationToken)
        => HandleResult(await plumbers.DeactivateAsync(id, body ?? new DeactivatePlumberRequest(), cancellationToken));

    /// <summary>Brings a plumber back.</summary>
    [HttpPost("{id:int}/activate")]
    [Authorize(Policy = LoyaltyPermissions.PlumbersDeactivate)]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
        => HandleResult(await plumbers.ActivateAsync(id, cancellationToken));

    /// <summary>The empty import sheet.</summary>
    [HttpGet("import/template")]
    [Authorize(Policy = LoyaltyPermissions.PlumbersImport)]
    public async Task<IActionResult> ImportTemplate(CancellationToken cancellationToken)
        => HandleFile(await import.TemplateAsync(importDefinition, cancellationToken));

    /// <summary>Checks an uploaded file; nothing is saved (D61).</summary>
    [HttpPost("import/preview")]
    [Authorize(Policy = LoyaltyPermissions.PlumbersImport)]
    public async Task<IActionResult> ImportPreview([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await import.PreviewAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>Adds the valid rows in one transaction; the rest come back as skipped (D62).</summary>
    [HttpPost("import")]
    [Authorize(Policy = LoyaltyPermissions.PlumbersImport)]
    public async Task<IActionResult> Import([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await import.ImportAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>The file's wrong rows with their reasons, as Excel.</summary>
    [HttpPost("import/errors")]
    [Authorize(Policy = LoyaltyPermissions.PlumbersImport)]
    public async Task<IActionResult> ImportErrors([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleFile(await import.ErrorsFileAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }
}
