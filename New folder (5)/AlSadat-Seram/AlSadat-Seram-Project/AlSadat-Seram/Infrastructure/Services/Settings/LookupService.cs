using Application.Common;
using Application.DTOs.Settings;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Settings;
using Domain.Common;
using Domain.Entities.Settings;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Settings;

/// <inheritdoc cref="ILookupService" />
public sealed class LookupService(AppDbContext context, ILocalizationService localization) : ILookupService
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<RegionLookupDto>>> RegionsAsync(int? includeCityId, CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var governorates = await context.Governrate
            .AsNoTracking()
            .Where(g => g.IsActive || g.Cities.Any(c => c.Id == includeCityId))
            .OrderByName(language)
            .Select(g => new { g.Id, g.NameAr, g.NameEn })
            .ToListAsync(cancellationToken);
        // A city is offered when both it and its governorate are active.
        var cities = await context.City
            .AsNoTracking()
            .Where(c => (c.IsActive && c.Governrate.IsActive) || c.Id == includeCityId)
            .OrderByName(language)
            .Select(c => new { c.Id, c.GovernrateId, c.NameAr, c.NameEn })
            .ToListAsync(cancellationToken);

        var byGovernorate = cities.ToLookup(c => c.GovernrateId,
            c => new LookupDto(c.Id, LocalizedNames.Pick(c.NameAr, c.NameEn, language)));
        IReadOnlyList<RegionLookupDto> list = governorates
            .Select(g => new RegionLookupDto(g.Id, LocalizedNames.Pick(g.NameAr, g.NameEn, language), [.. byGovernorate[g.Id]]))
            .ToList();
        return Result<IReadOnlyList<RegionLookupDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<LeaveTypeLookupDto>>> LeaveTypesAsync(int? includeId, CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var rows = await context.LeaveType
            .AsNoTracking()
            .Where(l => l.IsActive || l.Id == includeId)
            .OrderByName(language)
            .Select(l => new { l.Id, l.NameAr, l.NameEn, l.IsPaid })
            .ToListAsync(cancellationToken);

        IReadOnlyList<LeaveTypeLookupDto> list = rows
            .Select(l => new LeaveTypeLookupDto(l.Id, LocalizedNames.Pick(l.NameAr, l.NameEn, language), l.IsPaid))
            .ToList();
        return Result<IReadOnlyList<LeaveTypeLookupDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<LookupDto>>> DepartmentsAsync(int? includeId, CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var rows = await context.Department
            .AsNoTracking()
            .Where(d => d.IsActive || d.Id == includeId)
            .OrderByName(language)
            .Select(d => new { d.Id, d.NameAr, d.NameEn })
            .ToListAsync(cancellationToken);

        IReadOnlyList<LookupDto> list = rows
            .Select(d => new LookupDto(d.Id, LocalizedNames.Pick(d.NameAr, d.NameEn, language)))
            .ToList();
        return Result<IReadOnlyList<LookupDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<GeneralDiscountsDto>> GeneralDiscountsAsync(CancellationToken cancellationToken = default)
    {
        var general = await context.BillDiscounts
            .AsNoTracking()
            .OrderBy(b => b.Id)
            .Select(b => new { b.FirstDiscount, b.SecondDiscount, b.ThirdDiscount })
            .FirstOrDefaultAsync(cancellationToken);
        return Result<GeneralDiscountsDto>.Success(
            new GeneralDiscountsDto(
                (decimal)(general?.FirstDiscount ?? 0),
                (decimal)(general?.SecondDiscount ?? 0),
                (decimal)(general?.ThirdDiscount ?? 0)),
            HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<VatRateDto>> VatRateAsync(CancellationToken cancellationToken = default)
    {
        var rate = await context.CompanyProfiles
            .AsNoTracking()
            .Where(p => p.Id == CompanyProfile.SingleId)
            .Select(p => (decimal?)p.VatRate)
            .FirstOrDefaultAsync(cancellationToken);
        return Result<VatRateDto>.Success(new VatRateDto(rate ?? CompanyProfile.DefaultVatRate), HttpStatusCode.OK);
    }
}
