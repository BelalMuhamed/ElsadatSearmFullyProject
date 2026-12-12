using Application.Common;
using Application.DTOs.Audit;
using Application.DTOs.Files;
using Application.DTOs.Settings;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.Files;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Printing;
using Application.Services.contract.Settings;
using Domain.Common;
using Domain.Entities.Settings;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Printing;
using Infrastructure.Services.PrintingServices;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using System.Net;

namespace Infrastructure.Services.Settings;

/// <inheritdoc cref="ICompanyProfileService" />
public sealed class CompanyProfileService(
    AppDbContext context,
    ICompanyProfileProvider printProfile,
    IAttachmentService attachments,
    IAuditTrail auditTrail,
    IPrintContextFactory printContexts,
    ILocalizationService localization) : ICompanyProfileService
{
    private const string LogoUnreadable = "Company.LogoUnreadable";
    private const string LogoSaved = "Company.LogoSaved";
    private const string LogoRemoved = "Company.LogoRemoved";
    private const string PngContentType = "image/png";
    private const string OriginalLogoName = "logo.png";
    private const string PreviewName = "preview.png";

    /// <summary>Sharp enough to read the header on a screen, without a heavy picture.</summary>
    private const int PreviewDpi = 110;

    /// <inheritdoc />
    public async Task<Result<CompanyProfileDto>> GetAsync(CancellationToken cancellationToken = default)
        => Result<CompanyProfileDto>.Success(await ReadAsync(cancellationToken), HttpStatusCode.OK);

    /// <inheritdoc />
    public async Task<Result<CompanyProfileDto>> UpdateAsync(UpdateCompanyProfileRequest request, CancellationToken cancellationToken = default)
    {
        if (!RowVersions.TryRead(request.RowVersion, out var rowVersion))
            return Result<CompanyProfileDto>.ValidationFailure(new Dictionary<string, string[]> { ["rowVersion"] = ["Common.InvalidBody"] });

        if (request.VatRate is { } rate && !CompanyProfile.IsValidVatRate(rate))
            return Result<CompanyProfileDto>.ValidationFailure(new Dictionary<string, string[]> { ["vatRate"] = ["Company.InvalidVatRate"] });

        var profile = await context.CompanyProfiles.SingleAsync(cancellationToken);
        context.Entry(profile).Property(p => p.RowVersion).OriginalValue = rowVersion;
        profile.NameAr = request.NameAr.Trim();
        profile.NameEn = request.NameEn.Trim();
        profile.CommercialRegister = Blank(request.CommercialRegister);
        profile.TaxCard = Blank(request.TaxCard);
        profile.Address = Blank(request.Address);
        profile.Phone = Blank(request.Phone);
        profile.Phone2 = Blank(request.Phone2);
        profile.InvoiceFooter = Blank(request.InvoiceFooter);
        if (request.VatRate is { } vatRate)
            profile.VatRate = vatRate;
        await context.SaveChangesAsync(cancellationToken);
        await printProfile.InvalidateAsync(CancellationToken.None);

        return Result<CompanyProfileDto>.SuccessKey("Company.Saved", await ReadAsync(cancellationToken));
    }

    /// <inheritdoc />
    public async Task<Result<FileDownload>> GetLogoAsync(CancellationToken cancellationToken = default)
    {
        var logoId = await context.CompanyProfiles.Select(p => p.LogoAttachmentId).SingleAsync(cancellationToken);
        if (logoId is { } id)
            return await attachments.OpenAsync(id, CompanyProfileProvider.LogoOwnerType, CompanyProfileProvider.LogoOwnerId, cancellationToken);

        var original = await printProfile.OriginalLogoAsync(cancellationToken);
        return Result<FileDownload>.Success(new FileDownload(original, OriginalLogoName, PngContentType));
    }

    /// <inheritdoc />
    public async Task<Result<CompanyProfileDto>> SetLogoAsync(AttachmentUpload upload, CancellationToken cancellationToken = default)
    {
        var added = await attachments.AddAsync(CompanyProfileProvider.LogoOwnerType, CompanyProfileProvider.LogoOwnerId,
            upload, AllowedFileKinds.Image, cancellationToken);
        if (!added.IsSuccess || added.Data is null)
            return Result<CompanyProfileDto>.FailureKey(added.MessageKey!, added.StatusCode);

        if (await OpensAsync(added.Data.Id, cancellationToken))
            return await ChangeLogoAsync(added.Data.Id, LogoSaved, cancellationToken);

        await DeleteLogoFileAsync(added.Data.Id);
        return Result<CompanyProfileDto>.FailureKey(LogoUnreadable);
    }

    /// <inheritdoc />
    public Task<Result<CompanyProfileDto>> RemoveLogoAsync(CancellationToken cancellationToken = default)
        => ChangeLogoAsync(logoId: null, LogoRemoved, cancellationToken);

    /// <inheritdoc />
    public async Task<Result<FileDownload>> PreviewAsync(CompanyProfileRequest request, PaperSize paper, CancellationToken cancellationToken = default)
    {
        var title = localization.Resolve(paper == PaperSize.A4 ? "Company.PreviewA4Title" : "Company.PreviewA5Title");
        var saved = await printContexts.CreateAsync(title, documentNumber: null, paper, cancellationToken: cancellationToken);
        var draft = saved with
        {
            Company = saved.Company with
            {
                NameAr = request.NameAr.Trim(),
                NameEn = request.NameEn.Trim(),
                CommercialRegister = Blank(request.CommercialRegister),
                TaxCard = Blank(request.TaxCard),
                Address = Blank(request.Address),
                Phone = Blank(request.Phone),
                Phone2 = Blank(request.Phone2),
                InvoiceFooter = Blank(request.InvoiceFooter)
            }
        };

        var page = new HeaderPreviewDocument(draft)
            .GenerateImages(new ImageGenerationSettings { ImageFormat = ImageFormat.Png, RasterDpi = PreviewDpi })
            .First();
        return Result<FileDownload>.Success(new FileDownload(page, PreviewName, PngContentType));
    }

    /// <summary>Points the profile at a logo, logs it, and deletes the old file once the save is in.</summary>
    private async Task<Result<CompanyProfileDto>> ChangeLogoAsync(Guid? logoId, string messageKey, CancellationToken cancellationToken)
    {
        var profile = await context.CompanyProfiles.SingleAsync(cancellationToken);
        var oldLogoId = profile.LogoAttachmentId;
        if (oldLogoId != logoId)
        {
            profile.LogoAttachmentId = logoId;
            auditTrail.Record(new AuditEvent(AuditAreas.CompanyProfile, "Audit.LogoChanged", nameof(CompanyProfile),
                CompanyProfileProvider.LogoOwnerId, profile.NameAr));
            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                // Nothing points at the new file: don't leave it behind.
                context.ChangeTracker.Clear();
                if (logoId is { } unused)
                    await DeleteLogoFileAsync(unused);
                throw;
            }
            await printProfile.InvalidateAsync(CancellationToken.None);
        }

        var result = Result<CompanyProfileDto>.SuccessKey(messageKey, await ReadAsync(CancellationToken.None));
        if (oldLogoId is { } old && old != logoId)
            await DeleteLogoFileAsync(old);
        return result;
    }

    /// <summary>True when the printer can draw the uploaded picture; its first bytes alone don't say so.</summary>
    private async Task<bool> OpensAsync(Guid logoId, CancellationToken cancellationToken)
    {
        var file = await attachments.OpenAsync(logoId, CompanyProfileProvider.LogoOwnerType, CompanyProfileProvider.LogoOwnerId, cancellationToken);
        try
        {
            LogoImage.Shrink(file.Data!.Content);
            return true;
        }
        catch (Exception)
        {
            // QuestPDF has no single exception for a damaged picture, and Shrink does nothing but draw it.
            return false;
        }
    }

    private Task DeleteLogoFileAsync(Guid logoId)
        => attachments.DeleteAsync(logoId, CompanyProfileProvider.LogoOwnerType, CompanyProfileProvider.LogoOwnerId, CancellationToken.None);

    private async Task<CompanyProfileDto> ReadAsync(CancellationToken cancellationToken)
    {
        var row = await context.CompanyProfiles
            .AsNoTracking()
            .Select(p => new
            {
                Profile = p,
                UpdatedByName = context.Users.Where(u => u.Id == p.UpdatedBy).Select(u => u.FullName).FirstOrDefault()
            })
            .SingleAsync(cancellationToken);
        var profile = row.Profile;
        return new CompanyProfileDto(profile.NameAr, profile.NameEn, profile.CommercialRegister, profile.TaxCard, profile.Address,
            profile.Phone, profile.Phone2, profile.InvoiceFooter, profile.LogoAttachmentId is not null, profile.VatRate,
            RowVersions.ToText(profile.RowVersion), row.UpdatedByName,
            profile.UpdatedAt is { } at ? DateTime.SpecifyKind(at, DateTimeKind.Utc) : null);
    }

    private static string? Blank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
