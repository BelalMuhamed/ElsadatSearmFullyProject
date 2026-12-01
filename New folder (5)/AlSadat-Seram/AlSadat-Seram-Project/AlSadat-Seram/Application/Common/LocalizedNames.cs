using System.Linq.Expressions;
using Domain.Common;

namespace Application.Common;

/// <summary>
/// Reading and writing two-language names (F13). Lists return one <c>name</c> in the request's
/// language, chosen inside the SQL projection; edit forms return both <c>nameAr</c> and <c>nameEn</c>.
/// In a projection write the choice inline so it runs in SQL:
/// <code>var en = LocalizedNames.IsEnglish(localization.CurrentLanguage);
/// query.Select(p => new ProductRow(p.Id, en ? p.NameEn ?? p.NameAr : p.NameAr))</code>
/// </summary>
public static class LocalizedNames
{
    /// <summary>The language code that shows English names.</summary>
    public const string English = "en";

    /// <summary>True when <paramref name="language"/> shows English names.</summary>
    /// <param name="language"><c>ar</c> or <c>en</c> (from <c>ILocalizationService.CurrentLanguage</c>).</param>
    public static bool IsEnglish(string? language) => string.Equals(language, English, StringComparison.OrdinalIgnoreCase);

    /// <summary>The name to show, in memory: English when asked for and given, otherwise Arabic.</summary>
    /// <param name="nameAr">Arabic name.</param>
    /// <param name="nameEn">English name, may be null.</param>
    /// <param name="language">The request's language.</param>
    public static string Pick(string nameAr, string? nameEn, string? language)
        => IsEnglish(language) && !string.IsNullOrWhiteSpace(nameEn) ? nameEn : nameAr;

    /// <summary>The name to show as an expression EF translates to SQL, for <c>OrderBy</c> or a name-only <c>Select</c>.</summary>
    /// <typeparam name="T">An entity with two names.</typeparam>
    /// <param name="language">The request's language.</param>
    public static Expression<Func<T, string>> Selector<T>(string? language) where T : ILocalizedName
        => IsEnglish(language) ? x => x.NameEn ?? x.NameAr : x => x.NameAr;

    /// <summary>Sorts by the shown name.</summary>
    /// <param name="query">The rows.</param>
    /// <param name="language">The request's language.</param>
    public static IOrderedQueryable<T> OrderByName<T>(this IQueryable<T> query, string? language) where T : ILocalizedName
        => query.OrderBy(Selector<T>(language));

    /// <summary>Keeps rows whose Arabic or English name contains <paramref name="term"/>; no filter for an empty term.</summary>
    /// <param name="query">The rows.</param>
    /// <param name="term">What the user typed in the search box.</param>
    public static IQueryable<T> WhereNameContains<T>(this IQueryable<T> query, string? term) where T : ILocalizedName
    {
        if (string.IsNullOrWhiteSpace(term))
            return query;

        var text = term.Trim();
        return query.Where(x => x.NameAr.Contains(text) || (x.NameEn != null && x.NameEn.Contains(text)));
    }

    /// <summary>Cleans names before they are saved: trims both, and stores a blank English name as null.</summary>
    /// <param name="entity">The entity being created or edited.</param>
    /// <param name="nameAr">Arabic name from the form (required by the DTO's validation).</param>
    /// <param name="nameEn">English name from the form.</param>
    public static void Apply(ILocalizedName entity, string nameAr, string? nameEn)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentException.ThrowIfNullOrWhiteSpace(nameAr);
        entity.NameAr = nameAr.Trim();
        entity.NameEn = string.IsNullOrWhiteSpace(nameEn) ? null : nameEn.Trim();
    }
}
