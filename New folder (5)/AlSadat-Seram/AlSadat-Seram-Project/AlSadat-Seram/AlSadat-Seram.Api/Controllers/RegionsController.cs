using Application.DTOs.Files;
using Application.DTOs.Settings;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Import;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Settings;
using Domain.Common;
using Infrastructure.Services.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>Governorates and cities, screen 76 (contract M2 §2.1).</summary>
[Route("api/regions")]
public sealed class RegionsController(
    IRegionService regions,
    IImportService import,
    RegionImportDefinition importDefinition,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>Every governorate with its cities.</summary>
    [HttpGet]
    [Authorize(Policy = AdminPermissions.RegionsView)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
        => HandleResult(await regions.ListAsync(cancellationToken));

    /// <summary>New governorate → 201 <c>{ id }</c>.</summary>
    [HttpPost("governorates")]
    [Authorize(Policy = AdminPermissions.RegionsCreate)]
    public async Task<IActionResult> AddGovernorate([FromBody] ReferenceNameRequest body, CancellationToken cancellationToken)
        => HandleResult(await regions.AddGovernorateAsync(body, cancellationToken));

    /// <summary>Renames a governorate.</summary>
    [HttpPut("governorates/{id:int}")]
    [Authorize(Policy = AdminPermissions.RegionsUpdate)]
    public async Task<IActionResult> UpdateGovernorate(int id, [FromBody] ReferenceNameRequest body, CancellationToken cancellationToken)
        => HandleResult(await regions.UpdateGovernorateAsync(id, body, cancellationToken));

    /// <summary>Takes a governorate's cities out of new choices.</summary>
    [HttpPost("governorates/{id:int}/deactivate")]
    [Authorize(Policy = AdminPermissions.RegionsUpdate)]
    public async Task<IActionResult> DeactivateGovernorate(int id, CancellationToken cancellationToken)
        => HandleResult(await regions.SetGovernorateActiveAsync(id, isActive: false, cancellationToken));

    /// <summary>Puts them back.</summary>
    [HttpPost("governorates/{id:int}/activate")]
    [Authorize(Policy = AdminPermissions.RegionsUpdate)]
    public async Task<IActionResult> ActivateGovernorate(int id, CancellationToken cancellationToken)
        => HandleResult(await regions.SetGovernorateActiveAsync(id, isActive: true, cancellationToken));

    /// <summary>Deletes a governorate without cities.</summary>
    [HttpDelete("governorates/{id:int}")]
    [Authorize(Policy = AdminPermissions.RegionsDelete)]
    public async Task<IActionResult> DeleteGovernorate(int id, CancellationToken cancellationToken)
        => HandleResult(await regions.DeleteGovernorateAsync(id, cancellationToken));

    /// <summary>New city in a governorate → 201 <c>{ id }</c>.</summary>
    [HttpPost("governorates/{id:int}/cities")]
    [Authorize(Policy = AdminPermissions.RegionsCreate)]
    public async Task<IActionResult> AddCity(int id, [FromBody] ReferenceNameRequest body, CancellationToken cancellationToken)
        => HandleResult(await regions.AddCityAsync(id, body, cancellationToken));

    /// <summary>Renames a city.</summary>
    [HttpPut("cities/{id:int}")]
    [Authorize(Policy = AdminPermissions.RegionsUpdate)]
    public async Task<IActionResult> UpdateCity(int id, [FromBody] ReferenceNameRequest body, CancellationToken cancellationToken)
        => HandleResult(await regions.UpdateCityAsync(id, body, cancellationToken));

    /// <summary>Takes a city out of new choices.</summary>
    [HttpPost("cities/{id:int}/deactivate")]
    [Authorize(Policy = AdminPermissions.RegionsUpdate)]
    public async Task<IActionResult> DeactivateCity(int id, CancellationToken cancellationToken)
        => HandleResult(await regions.SetCityActiveAsync(id, isActive: false, cancellationToken));

    /// <summary>Puts it back.</summary>
    [HttpPost("cities/{id:int}/activate")]
    [Authorize(Policy = AdminPermissions.RegionsUpdate)]
    public async Task<IActionResult> ActivateCity(int id, CancellationToken cancellationToken)
        => HandleResult(await regions.SetCityActiveAsync(id, isActive: true, cancellationToken));

    /// <summary>Deletes a city nothing uses.</summary>
    [HttpDelete("cities/{id:int}")]
    [Authorize(Policy = AdminPermissions.RegionsDelete)]
    public async Task<IActionResult> DeleteCity(int id, CancellationToken cancellationToken)
        => HandleResult(await regions.DeleteCityAsync(id, cancellationToken));

    /// <summary>An empty Excel file to fill with cities.</summary>
    [HttpGet("import/template")]
    [Authorize(Policy = AdminPermissions.RegionsCreate)]
    public async Task<IActionResult> ImportTemplate(CancellationToken cancellationToken)
        => HandleFile(await import.TemplateAsync(importDefinition, cancellationToken));

    /// <summary>Checks an uploaded file; nothing is saved (D61).</summary>
    [HttpPost("import/preview")]
    [Authorize(Policy = AdminPermissions.RegionsCreate)]
    public async Task<IActionResult> ImportPreview([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await import.PreviewAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>Adds the file's valid rows (D62).</summary>
    [HttpPost("import")]
    [Authorize(Policy = AdminPermissions.RegionsCreate)]
    public async Task<IActionResult> Import([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await import.ImportAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>The file's bad rows with their errors.</summary>
    [HttpPost("import/errors")]
    [Authorize(Policy = AdminPermissions.RegionsCreate)]
    public async Task<IActionResult> ImportErrors([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleFile(await import.ErrorsFileAsync(importDefinition, new AttachmentUpload(content, file.FileName), cancellationToken));
    }
}
