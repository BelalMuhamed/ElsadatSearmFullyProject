using Application.DTOs.Files;
using Application.DTOs.Settings;
using Domain.Common;
using Domain.Enums;

namespace Application.Services.contract.Settings;

/// <summary>The company's details and logo (screen 75, contract M2 §2.2).</summary>
public interface ICompanyProfileService
{
    /// <summary>The saved details.</summary>
    Task<Result<CompanyProfileDto>> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves the details; the next print has them. 409 <c>Common.ConcurrencyConflict</c>.</summary>
    Task<Result<CompanyProfileDto>> UpdateAsync(UpdateCompanyProfileRequest request, CancellationToken cancellationToken = default);

    /// <summary>The uploaded logo, or the one that ships with the program.</summary>
    Task<Result<FileDownload>> GetLogoAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the logo. 400 <c>File.*</c> or <c>Company.LogoUnreadable</c>.</summary>
    Task<Result<CompanyProfileDto>> SetLogoAsync(AttachmentUpload upload, CancellationToken cancellationToken = default);

    /// <summary>Goes back to the logo that ships with the program.</summary>
    Task<Result<CompanyProfileDto>> RemoveLogoAsync(CancellationToken cancellationToken = default);

    /// <summary>A PNG of a printed page with these unsaved details; nothing is saved or logged.</summary>
    Task<Result<FileDownload>> PreviewAsync(CompanyProfileRequest request, PaperSize paper, CancellationToken cancellationToken = default);
}
