namespace Domain.Common;

/// <summary>
/// A record named in two languages (F13): products, warehouses, regions, categories, departments,
/// leave types, coupon tiers. Arabic is required; English is optional and falls back to Arabic.
/// People's names are not localized (one name). Each module adds this to its entities when rewritten.
/// </summary>
public interface ILocalizedName
{
    /// <summary>The longest name in either language.</summary>
    const int MaxLength = 200;

    /// <summary>Arabic name (required).</summary>
    string NameAr { get; set; }

    /// <summary>English name; null when not given (never an empty string — see <c>LocalizedNames.Normalize</c>).</summary>
    string? NameEn { get; set; }
}
