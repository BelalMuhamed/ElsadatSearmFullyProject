using Domain.Entities.Users;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.DTOs.Users;

/// <summary><c>GET /api/me/preferences</c> (screen 7, contract M1 §1.5): the defaults when nothing was saved.</summary>
/// <param name="language"><c>ar</c> or <c>en</c>.</param>
/// <param name="lastPaperByDocument">Last paper per document type: <c>{ "SalesInvoice": "A5" }</c>.</param>
/// <param name="dashboardLayout">The dashboard's card order and hidden cards, as M14 writes it; null when never saved.</param>
public sealed record MyPreferencesDto(
    string language,
    [property: JsonConverter(typeof(JsonStringEnumConverter<ThemePreference>))] ThemePreference theme,
    [property: JsonConverter(typeof(JsonStringEnumConverter<DigitStyle>))] DigitStyle digits,
    [property: JsonConverter(typeof(JsonStringEnumConverter<PaperSize>))] PaperSize defaultPaper,
    IReadOnlyDictionary<string, string> lastPaperByDocument,
    JsonElement? dashboardLayout);

/// <summary>
/// <c>PUT /api/me/preferences</c>: any part of the settings; a field left out (or null) keeps its value.
/// </summary>
public sealed class UpdateMyPreferencesRequest
{
    /// <summary><c>ar</c> or <c>en</c>.</summary>
    [RegularExpression("^(ar|en)$", ErrorMessage = "Common.InvalidValue")]
    public string? language { get; set; }

    [EnumDataType(typeof(ThemePreference), ErrorMessage = "Common.InvalidValue")]
    [JsonConverter(typeof(JsonStringEnumConverter<ThemePreference>))]
    public ThemePreference? theme { get; set; }

    [EnumDataType(typeof(DigitStyle), ErrorMessage = "Common.InvalidValue")]
    [JsonConverter(typeof(JsonStringEnumConverter<DigitStyle>))]
    public DigitStyle? digits { get; set; }

    [EnumDataType(typeof(PaperSize), ErrorMessage = "Common.InvalidValue")]
    [JsonConverter(typeof(JsonStringEnumConverter<PaperSize>))]
    public PaperSize? defaultPaper { get; set; }

    /// <summary>
    /// The whole map, replacing the saved one: document type (<see cref="DocumentType"/> name) → paper
    /// (<see cref="PaperSize"/> name).
    /// </summary>
    public Dictionary<string, string>? lastPaperByDocument { get; set; }

    /// <summary>A JSON object or array, at most <see cref="UserPreferences.DashboardLayoutMaxLength"/> characters.</summary>
    public JsonElement? dashboardLayout { get; set; }
}
