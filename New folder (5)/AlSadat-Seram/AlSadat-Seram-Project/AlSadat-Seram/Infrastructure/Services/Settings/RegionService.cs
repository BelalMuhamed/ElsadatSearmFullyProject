using Application.Common;
using Application.DTOs.Authorization;
using Application.DTOs.Settings;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Settings;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Settings;

/// <inheritdoc cref="IRegionService" />
public sealed class RegionService(AppDbContext context, ILocalizationService localization) : IRegionService
{
    private const string GovernorateNotFound = "Region.GovernorateNotFound";
    private const string GovernorateNameTaken = "Region.GovernorateNameTaken";
    private const string GovernorateHasCities = "Region.GovernorateHasCities";
    private const string CityNotFound = "Region.CityNotFound";
    private const string CityNameTaken = "Region.CityNameTaken";
    private const string CityInUse = "Region.CityInUse";

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<GovernorateDto>>> ListAsync(CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var governorates = await context.Governrate
            .AsNoTracking()
            .OrderByName(language)
            .Select(g => new { g.Id, g.NameAr, g.NameEn, g.IsActive })
            .ToListAsync(cancellationToken);
        var cities = await context.City
            .AsNoTracking()
            .OrderByName(language)
            .Select(c => new
            {
                c.Id,
                c.GovernrateId,
                c.NameAr,
                c.NameEn,
                c.IsActive,
                Customers = c.Users.Count(u => u.UserType == UserType.Customer && !u.IsDeleted),
                Representatives = c.SpecialRepresentiveCity
                    .Where(s => !s.Representive!.IsDeleted)
                    .Select(s => s.RepresentiveCode)
                    .Distinct()
                    .Count(),
                InUse = c.Users.Any() || c.SpecialRepresentiveCity.Any() || c.Previews.Any()
                        || context.Suppliers.Any(s => s.cityId == c.Id) || context.Plumbers.Any(p => p.cityId == c.Id)
            })
            .ToListAsync(cancellationToken);

        var byGovernorate = cities.ToLookup(c => c.GovernrateId, c => new CityDto(
            c.Id, LocalizedNames.Pick(c.NameAr, c.NameEn, language), c.NameAr, c.NameEn, c.IsActive,
            c.Customers, c.Representatives, !c.InUse));
        IReadOnlyList<GovernorateDto> list = governorates
            .Select(g => new GovernorateDto(
                g.Id, LocalizedNames.Pick(g.NameAr, g.NameEn, language), g.NameAr, g.NameEn, g.IsActive, [.. byGovernorate[g.Id]]))
            .ToList();
        return Result<IReadOnlyList<GovernorateDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> AddGovernorateAsync(ReferenceNameRequest request, CancellationToken cancellationToken = default)
    {
        if (await GovernorateNameExistsAsync(request, exceptId: null, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(GovernorateNameTaken, HttpStatusCode.Conflict);

        var governorate = new Governrate();
        LocalizedNames.Apply(governorate, request.NameAr, request.NameEn);
        context.Governrate.Add(governorate);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey("Region.GovernorateSaved", new CreatedIdDto(governorate.Id), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateGovernorateAsync(int id, ReferenceNameRequest request, CancellationToken cancellationToken = default)
    {
        var governorate = await context.Governrate.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
        if (governorate is null)
            return Result<CreatedIdDto>.FailureKey(GovernorateNotFound, HttpStatusCode.NotFound);
        if (await GovernorateNameExistsAsync(request, exceptId: id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(GovernorateNameTaken, HttpStatusCode.Conflict);

        LocalizedNames.Apply(governorate, request.NameAr, request.NameEn);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey("Region.GovernorateSaved", new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> SetGovernorateActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var governorate = await context.Governrate.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
        if (governorate is null)
            return Result<CreatedIdDto>.FailureKey(GovernorateNotFound, HttpStatusCode.NotFound);

        governorate.IsActive = isActive;
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(
            isActive ? "Region.GovernorateActivated" : "Region.GovernorateDeactivated", new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> DeleteGovernorateAsync(int id, CancellationToken cancellationToken = default)
    {
        var governorate = await context.Governrate.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
        if (governorate is null)
            return Result<CreatedIdDto>.FailureKey(GovernorateNotFound, HttpStatusCode.NotFound);
        if (await context.City.AnyAsync(c => c.GovernrateId == id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(GovernorateHasCities, HttpStatusCode.Conflict);

        context.Governrate.Remove(governorate);
        return await DeleteAsync(id, "Region.GovernorateDeleted", GovernorateHasCities, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> AddCityAsync(int governorateId, ReferenceNameRequest request, CancellationToken cancellationToken = default)
    {
        if (!await context.Governrate.AnyAsync(g => g.Id == governorateId, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(GovernorateNotFound, HttpStatusCode.NotFound);
        if (await CityNameExistsAsync(governorateId, request, exceptId: null, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(CityNameTaken, HttpStatusCode.Conflict);

        var city = new City { GovernrateId = governorateId };
        LocalizedNames.Apply(city, request.NameAr, request.NameEn);
        context.City.Add(city);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey("Region.CitySaved", new CreatedIdDto(city.Id), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateCityAsync(int id, ReferenceNameRequest request, CancellationToken cancellationToken = default)
    {
        var city = await context.City.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (city is null)
            return Result<CreatedIdDto>.FailureKey(CityNotFound, HttpStatusCode.NotFound);
        if (await CityNameExistsAsync(city.GovernrateId, request, exceptId: id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(CityNameTaken, HttpStatusCode.Conflict);

        LocalizedNames.Apply(city, request.NameAr, request.NameEn);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey("Region.CitySaved", new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> SetCityActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var city = await context.City.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (city is null)
            return Result<CreatedIdDto>.FailureKey(CityNotFound, HttpStatusCode.NotFound);

        city.IsActive = isActive;
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(
            isActive ? "Region.CityActivated" : "Region.CityDeactivated", new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> DeleteCityAsync(int id, CancellationToken cancellationToken = default)
    {
        var city = await context.City.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (city is null)
            return Result<CreatedIdDto>.FailureKey(CityNotFound, HttpStatusCode.NotFound);
        var inUse = await context.Users.AnyAsync(u => u.CityID == id, cancellationToken)
                    || await context.SpecialRepresentiveCity.AnyAsync(s => s.CityID == id, cancellationToken)
                    || await context.Previews.AnyAsync(p => p.CityID == id, cancellationToken)
                    || await context.Suppliers.AnyAsync(s => s.cityId == id, cancellationToken)
                    || await context.Plumbers.AnyAsync(p => p.cityId == id, cancellationToken);
        if (inUse)
            return Result<CreatedIdDto>.FailureKey(CityInUse, HttpStatusCode.Conflict);

        context.City.Remove(city);
        return await DeleteAsync(id, "Region.CityDeleted", CityInUse, cancellationToken);
    }

    /// <summary>Saves a delete; a row added meanwhile makes the database refuse it, with the same answer.</summary>
    private async Task<Result<CreatedIdDto>> DeleteAsync(int id, string deletedKey, string refusedKey, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (SqlErrors.IsForeignKeyViolation(exception))
        {
            return Result<CreatedIdDto>.FailureKey(refusedKey, HttpStatusCode.Conflict);
        }
        return Result<CreatedIdDto>.SuccessKey(deletedKey, new CreatedIdDto(id));
    }

    private Task<bool> GovernorateNameExistsAsync(ReferenceNameRequest request, int? exceptId, CancellationToken cancellationToken)
    {
        var name = request.NameAr.Trim();
        return context.Governrate.AnyAsync(g => g.NameAr == name && g.Id != exceptId, cancellationToken);
    }

    private Task<bool> CityNameExistsAsync(int governorateId, ReferenceNameRequest request, int? exceptId, CancellationToken cancellationToken)
    {
        var name = request.NameAr.Trim();
        return context.City.AnyAsync(c => c.GovernrateId == governorateId && c.NameAr == name && c.Id != exceptId, cancellationToken);
    }
}
