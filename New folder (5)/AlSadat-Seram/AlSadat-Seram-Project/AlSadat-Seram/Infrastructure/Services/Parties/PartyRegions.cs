using Application.Common;
using Application.Common.Import;
using Application.Services.contract.Import;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Parties;

/// <summary>A city as the imports look it up.</summary>
/// <param name="IsActive">False when the city or its governorate is inactive.</param>
internal sealed record RegionCity(int Id, int GovernorateId, string NameAr, string? NameEn, bool IsActive);

/// <summary>A governorate as the imports look it up.</summary>
internal sealed record RegionGovernorate(int Id, string NameAr, string? NameEn);

/// <summary>
/// Finds an imported row's city by its Arabic or English name (contract M5 §2.4). It never adds one (D131):
/// an unknown city is a row error that suggests the nearest name, so a typo can't make a second «طنطا».
/// </summary>
internal sealed class PartyRegions(IReadOnlyList<RegionGovernorate> governorates, IReadOnlyList<RegionCity> cities)
{
    /// <summary>Reads every governorate and city: a few hundred rows, once per file.</summary>
    public static async Task<PartyRegions> LoadAsync(AppDbContext context, CancellationToken cancellationToken)
        => new(
            await context.Governrate
                .AsNoTracking()
                .Select(g => new RegionGovernorate(g.Id, g.NameAr, g.NameEn))
                .ToListAsync(cancellationToken),
            await context.City
                .AsNoTracking()
                .Select(c => new RegionCity(c.Id, c.GovernrateId, c.NameAr, c.NameEn, c.IsActive && c.Governrate.IsActive))
                .ToListAsync(cancellationToken));

    /// <summary>Sets the party's city, or adds the reason to the row.</summary>
    public void Resolve(ImportRowContext row, ImportedParty party)
    {
        if (party.City is not { } cityName)
        {
            // Only the city is stored, so a governorate alone would be lost without a word.
            if (party.Governorate is not null)
                row.AddError(PartyImport.CityColumn, "Party.CityRequired");
            return;
        }

        var scope = cities;
        if (party.Governorate is { } governorateName)
        {
            var governorate = Named(governorates, governorateName, g => g.NameAr, g => g.NameEn).FirstOrDefault();
            if (governorate is null)
            {
                row.AddError(PartyImport.GovernorateColumn, "Region.ImportUnknownGovernorate", governorateName);
                return;
            }
            scope = [.. cities.Where(c => c.GovernorateId == governorate.Id)];
        }

        var found = Named(scope, cityName, c => c.NameAr, c => c.NameEn);
        var active = found.Where(c => c.IsActive).ToList();
        if (active.Count == 1)
            party.CityId = active[0].Id;
        else if (active.Count > 1)
            row.AddError(PartyImport.GovernorateColumn, "Party.CityAmbiguous", cityName);
        else if (found.Count > 0)
            row.AddError(PartyImport.CityColumn, "Party.CityInactive", cityName);
        else if (NameMatching.Closest(cityName, scope.Where(c => c.IsActive).SelectMany(c => Names(c))) is { } suggestion)
            row.AddError(PartyImport.CityColumn, "Party.CityNotFoundSuggest", cityName, suggestion);
        else
            row.AddError(PartyImport.CityColumn, "Party.CityNotFound", cityName);
    }

    /// <summary>
    /// What the template offers: the governorates with a city to pick, and each one's active cities, so nobody
    /// has to guess how a name is written.
    /// </summary>
    /// <param name="language">The file's language.</param>
    public IReadOnlyList<ImportList> Lists(string language)
    {
        var places = governorates
            .Select(g => (
                Name: LocalizedNames.Pick(g.NameAr, g.NameEn, language),
                Cities: cities.Where(c => c.GovernorateId == g.Id && c.IsActive)
                    .Select(c => LocalizedNames.Pick(c.NameAr, c.NameEn, language))
                    .Order(StringComparer.CurrentCulture)
                    .ToList()))
            .Where(g => g.Cities.Count > 0)
            .OrderBy(g => g.Name, StringComparer.CurrentCulture)
            .ToList();
        return
        [
            new(PartyImport.GovernorateColumn, [.. places.Select(g => new ImportListItem(g.Name))]),
            new(PartyImport.CityColumn, [.. places.SelectMany(g => g.Cities.Select(c => new ImportListItem(c, g.Name)))], PartyImport.GovernorateColumn)
        ];
    }

    /// <summary>
    /// The ones with this Arabic name; failing that, with this English one; failing both, the same name with
    /// the letters people swap («زفتي» for «زفتى»).
    /// </summary>
    private static List<T> Named<T>(IEnumerable<T> all, string name, Func<T, string> nameAr, Func<T, string?> nameEn)
    {
        var list = all.ToList();
        var exact = Same(NameMatching.Key);
        return exact.Count > 0 ? exact : Same(NameMatching.Fold);

        List<T> Same(Func<string, string> form)
        {
            var key = form(name);
            var arabic = list.Where(x => form(nameAr(x)) == key).ToList();
            return arabic.Count > 0 ? arabic : list.Where(x => nameEn(x) is { } en && form(en) == key).ToList();
        }
    }

    private static IEnumerable<string> Names(RegionCity city) => city.NameEn is { } en ? [city.NameAr, en] : [city.NameAr];
}
