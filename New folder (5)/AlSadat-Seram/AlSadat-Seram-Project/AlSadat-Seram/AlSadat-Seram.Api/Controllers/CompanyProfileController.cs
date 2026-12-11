using Application.DTOs.Files;
using Application.DTOs.Settings;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Settings;
using Domain.Common;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace AlSadat_Seram.Api.Controllers;

/// <summary>The company's details and logo, screen 75 (contract M2 §2.2).</summary>
[Route("api/company-profile")]
public sealed class CompanyProfileController(
    ICompanyProfileService companyProfile,
    ILocalizationService localization,
    ICurrentUserService currentUser) : BaseApiController(localization, currentUser)
{
    /// <summary>The saved details.</summary>
    [HttpGet]
    [Authorize(Policy = AdminPermissions.CompanyProfileView)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
        => HandleResult(await companyProfile.GetAsync(cancellationToken));

    /// <summary>Saves the details; the answer carries the new version.</summary>
    [HttpPut]
    [Authorize(Policy = AdminPermissions.CompanyProfileUpdate)]
    public async Task<IActionResult> Update([FromBody] UpdateCompanyProfileRequest body, CancellationToken cancellationToken)
        => HandleResult(await companyProfile.UpdateAsync(body, cancellationToken));

    /// <summary>The logo picture.</summary>
    [HttpGet("logo")]
    [Authorize(Policy = AdminPermissions.CompanyProfileView)]
    public async Task<IActionResult> GetLogo(CancellationToken cancellationToken)
        => HandleFile(await companyProfile.GetLogoAsync(cancellationToken));

    /// <summary>Replaces the logo with a PNG, JPEG or WEBP picture.</summary>
    [HttpPut("logo")]
    [Authorize(Policy = AdminPermissions.CompanyProfileUpdate)]
    public async Task<IActionResult> SetLogo([Required(ErrorMessage = "Common.Required")] IFormFile file, CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        return HandleResult(await companyProfile.SetLogoAsync(new AttachmentUpload(content, file.FileName), cancellationToken));
    }

    /// <summary>Back to the original logo.</summary>
    [HttpDelete("logo")]
    [Authorize(Policy = AdminPermissions.CompanyProfileUpdate)]
    public async Task<IActionResult> RemoveLogo(CancellationToken cancellationToken)
        => HandleResult(await companyProfile.RemoveLogoAsync(cancellationToken));

    /// <summary>A PNG of a page printed with these unsaved details.</summary>
    [HttpPost("preview")]
    [Authorize(Policy = AdminPermissions.CompanyProfileView)]
    public async Task<IActionResult> Preview([FromBody] CompanyProfileRequest body, CancellationToken cancellationToken,
        [FromQuery] PaperSize paper = PaperSize.A4)
        => HandleFile(await companyProfile.PreviewAsync(body, paper, cancellationToken));
}
