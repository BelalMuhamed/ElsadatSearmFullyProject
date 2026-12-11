using Application.DTOs.Printing;
using Application.Services.contract.Files;
using Application.Services.contract.Printing;
using Domain.Entities.Settings;
using Infrastructure.Data;
using Infrastructure.Printing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Hosting;
using System.Globalization;

namespace Infrastructure.Services.PrintingServices;

/// <summary>
/// The printed header from the <c>CompanyProfile</c> row, with the logo shrunk once by
/// <see cref="LogoImage"/> (contract M2 §1.3). Kept in the cache and dropped on every save.
/// </summary>
public sealed class CompanyProfileProvider(
    AppDbContext context,
    HybridCache cache,
    IAttachmentService attachments,
    IHostEnvironment environment) : ICompanyProfileProvider
{
    /// <summary>The owner of the uploaded logo in <c>Attachments</c>.</summary>
    public const string LogoOwnerType = nameof(CompanyProfile);

    /// <summary>The owner's id.</summary>
    public static readonly string LogoOwnerId = CompanyProfile.SingleId.ToString(CultureInfo.InvariantCulture);

    private const string CacheKey = "company-profile";
    private const string OriginalLogoPath = "Assets/Images/logo.png";

    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private static readonly HybridCacheEntryOptions EntryOptions = new()
    {
        Expiration = Lifetime,
        LocalCacheExpiration = Lifetime
    };

    /// <inheritdoc />
    public async Task<CompanyPrintProfile> GetAsync(CancellationToken cancellationToken = default)
        => await cache.GetOrCreateAsync(
            CacheKey,
            this,
            static (provider, ct) => new ValueTask<CompanyPrintProfile>(provider.ReadAsync(ct)),
            EntryOptions,
            cancellationToken: cancellationToken);

    /// <inheritdoc />
    public async Task InvalidateAsync(CancellationToken cancellationToken = default)
        => await cache.RemoveAsync(CacheKey, cancellationToken);

    /// <inheritdoc />
    public Task<byte[]> OriginalLogoAsync(CancellationToken cancellationToken = default)
        => File.ReadAllBytesAsync(Path.Combine(environment.ContentRootPath, OriginalLogoPath), cancellationToken);

    private async Task<CompanyPrintProfile> ReadAsync(CancellationToken cancellationToken)
    {
        var profile = await context.CompanyProfiles.AsNoTracking().SingleAsync(cancellationToken);

        var logo = profile.LogoAttachmentId is { } logoId
            ? (await attachments.OpenAsync(logoId, LogoOwnerType, LogoOwnerId, cancellationToken)).Data?.Content
            : null;
        logo ??= await OriginalLogoAsync(cancellationToken);

        return new CompanyPrintProfile(profile.NameAr, profile.NameEn, profile.CommercialRegister, profile.TaxCard,
            profile.Address, profile.Phone, profile.Phone2, profile.InvoiceFooter, LogoImage.Shrink(logo));
    }
}
