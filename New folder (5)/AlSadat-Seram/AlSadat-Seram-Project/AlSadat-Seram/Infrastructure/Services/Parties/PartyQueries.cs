using Application.Common;
using Application.CommonPagination;
using Application.DTOs.Export;
using Application.DTOs.Parties;
using Application.Services.contract.LocalizationService;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services.Parties;

/// <summary>What the customers, suppliers and purchases services share.</summary>
internal static class PartyQueries
{
    /// <summary>
    /// True when <paramref name="cityId"/> can be saved: no city, the one the party already has, or an active
    /// city in an active governorate.
    /// </summary>
    public static async Task<bool> IsCityAllowedAsync(
        AppDbContext context, int? cityId, int? currentCityId, CancellationToken cancellationToken)
        => cityId is null || cityId == currentCityId
           || await context.City.AnyAsync(c => c.Id == cityId && c.IsActive && c.Governrate.IsActive, cancellationToken);

    /// <summary>The export's column keys in the order asked; all of them when none is named.</summary>
    /// <param name="query">The export request.</param>
    /// <param name="all">Every key the list has.</param>
    /// <param name="unknown">A key the list doesn't have, or null.</param>
    public static List<string> Columns(ListExportQuery query, IReadOnlyList<string> all, out string? unknown)
    {
        var keys = Split(query.Columns).Distinct(StringComparer.Ordinal).ToList();
        if (keys.Count == 0)
            keys = [.. all];
        unknown = keys.FirstOrDefault(k => !all.Contains(k));
        return keys;
    }

    /// <summary>The picked ids; empty when the export isn't of picked rows.</summary>
    public static List<int> Ids(ListExportQuery query) => Ids(query.Ids);

    /// <summary>The numbers of a comma-separated list; anything else in it is skipped.</summary>
    public static List<int> Ids(string? list)
        => Split(list).Select(text => int.TryParse(text, out var id) ? id : (int?)null).OfType<int>().ToList();

    /// <summary>The asked page of <paramref name="rows"/>, or all of them when no page is asked.</summary>
    public static IQueryable<T> PageOf<T>(IQueryable<T> rows, ListExportQuery query)
    {
        if (query.Page is not { } page || query.PageSize is not { } size)
            return rows;
        var paging = new PageRequest { Page = page, PageSize = size };
        return rows.Skip((paging.Page - 1) * paging.PageSize).Take(paging.PageSize);
    }

    /// <summary>The governorate and city filters as printed above an export.</summary>
    public static async Task<IReadOnlyList<ExportFilter>> RegionFiltersAsync(
        AppDbContext context, ILocalizationService localization, int? governorateId, int? cityId, CancellationToken cancellationToken)
    {
        var list = new List<ExportFilter>();
        if (governorateId is not null
            && await context.Governrate.Where(g => g.Id == governorateId).Select(g => new { g.NameAr, g.NameEn }).FirstOrDefaultAsync(cancellationToken) is { } governorate)
            list.Add(new ExportFilter(localization.Resolve("Parties.Filter.Governorate"),
                LocalizedNames.Pick(governorate.NameAr, governorate.NameEn, localization.CurrentLanguage)));
        if (cityId is not null
            && await context.City.Where(c => c.Id == cityId).Select(c => new { c.NameAr, c.NameEn }).FirstOrDefaultAsync(cancellationToken) is { } city)
            list.Add(new ExportFilter(localization.Resolve("Parties.Filter.City"),
                LocalizedNames.Pick(city.NameAr, city.NameEn, localization.CurrentLanguage)));
        return list;
    }

    /// <summary>A trimmed text, or null when it is empty.</summary>
    public static string? Clean(string? text) => text?.Trim() is { Length: > 0 } value ? value : null;

    private static string[] Split(string? list)
        => (list ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
