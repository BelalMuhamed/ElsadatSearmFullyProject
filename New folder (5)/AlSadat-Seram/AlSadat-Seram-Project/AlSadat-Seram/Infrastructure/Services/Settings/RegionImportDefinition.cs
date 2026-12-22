using Application.Common;
using Application.Common.Import;
using Application.Services.contract.Import;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Settings;

/// <summary>A city read from the file.</summary>
/// <param name="Governorate">The governorate's name as written.</param>
/// <param name="NameAr">Arabic name.</param>
/// <param name="NameEn">English name, if any.</param>
public sealed record ImportedCity(string Governorate, string NameAr, string? NameEn);

/// <summary>
/// Importing cities (contract M2 §2.1). It never adds a governorate: an unknown one is a row error, so
/// a spelling mistake can't make a second «الغربية» (D102).
/// </summary>
public sealed class RegionImportDefinition(AppDbContext context, ILocalizationService localization) : IImportDefinition<ImportedCity>
{
    private const string GovernorateColumn = "governorate";
    private const string NameArColumn = "nameAr";
    private const string NameEnColumn = "nameEn";

    /// <inheritdoc />
    public string FileNamePrefix => "regions";

    /// <inheritdoc />
    public string TitleKey => "Region.ImportTitle";

    /// <inheritdoc />
    public IReadOnlyList<ImportField> Fields { get; } =
    [
        new(GovernorateColumn, "Region.ImportGovernorate", Required: true),
        new(NameArColumn, "Region.ImportNameAr", Required: true),
        new(NameEnColumn, "Region.ImportNameEn", Required: false),
    ];

    /// <inheritdoc />
    public async Task<IReadOnlyList<ImportList>> ListsAsync(string language, CancellationToken cancellationToken)
    {
        var governorates = await context.Governrate
            .AsNoTracking()
            .Where(g => g.IsActive)
            .Select(g => new { g.NameAr, g.NameEn })
            .ToListAsync(cancellationToken);
        var names = governorates.Select(g => LocalizedNames.Pick(g.NameAr, g.NameEn, language)).Order(StringComparer.CurrentCulture);
        return [new ImportList(GovernorateColumn, [.. names.Select(name => new ImportListItem(name))])];
    }

    /// <inheritdoc />
    public ImportedCity? Parse(ImportRowContext row)
    {
        var governorate = row.Text(GovernorateColumn, ILocalizedName.MaxLength);
        var nameAr = row.Text(NameArColumn, ILocalizedName.MaxLength);
        var nameEn = row.Text(NameEnColumn, ILocalizedName.MaxLength);
        return row.IsValid && governorate is not null && nameAr is not null ? new ImportedCity(governorate, nameAr, nameEn) : null;
    }

    /// <inheritdoc />
    public async Task CheckAsync(IReadOnlyList<ImportCandidate<ImportedCity>> rows, CancellationToken cancellationToken)
    {
        var governorates = await GovernoratesAsync(cancellationToken);
        var existing = (await context.City
                .AsNoTracking()
                .Select(c => new { c.GovernrateId, c.NameAr })
                .ToListAsync(cancellationToken))
            .Select(c => (c.GovernrateId, Key(c.NameAr)))
            .ToHashSet();

        var firstRow = new Dictionary<(int GovernorateId, string Name), int>();
        foreach (var (row, city) in rows)
        {
            if (!governorates.TryGetValue(Key(city.Governorate), out var governorate))
            {
                row.AddError(GovernorateColumn, "Region.ImportUnknownGovernorate", city.Governorate);
                continue;
            }

            var key = (governorate.Id, Key(city.NameAr));
            if (existing.Contains(key))
                row.AddError(NameArColumn, "Region.ImportCityExists", governorate.Name);
            else if (!firstRow.TryAdd(key, row.Row))
                row.AddError(NameArColumn, ImportErrorCodes.DuplicateInFile, firstRow[key]);
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync(IReadOnlyList<ImportedCity> rows, CancellationToken cancellationToken)
    {
        var governorates = await GovernoratesAsync(cancellationToken);
        foreach (var row in rows)
        {
            var city = new City { GovernrateId = governorates[Key(row.Governorate)].Id };
            LocalizedNames.Apply(city, row.NameAr, row.NameEn);
            context.City.Add(city);
        }
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The governorates by their Arabic and their English name.</summary>
    private async Task<Dictionary<string, (int Id, string Name)>> GovernoratesAsync(CancellationToken cancellationToken)
    {
        var language = localization.CurrentLanguage;
        var rows = await context.Governrate
            .AsNoTracking()
            .Select(g => new { g.Id, g.NameAr, g.NameEn })
            .ToListAsync(cancellationToken);

        var byName = new Dictionary<string, (int Id, string Name)>();
        foreach (var row in rows)
            byName[Key(row.NameAr)] = (row.Id, LocalizedNames.Pick(row.NameAr, row.NameEn, language));
        // An English name never hides another governorate's Arabic one.
        foreach (var row in rows.Where(r => r.NameEn is not null))
            byName.TryAdd(Key(row.NameEn!), (row.Id, LocalizedNames.Pick(row.NameAr, row.NameEn, language)));
        return byName;
    }

    private static string Key(string name) => name.Trim().ToUpperInvariant();
}
