using Domain.Entities.Users;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.DTOs.Users;

/// <summary><c>GET /api/me/preferences</c> (screen 7, contract M1 §1.5): the defaults when nothing was saved.</summary>
/// <param name="isSaved">False until the first save: the rest are defaults, not the user's choice (D83).</param>
/// <param name="language"><c>ar</c> or <c>en</c>.</param>
/// <param name="lastPaperByDocument">Last paper per document type: <c>{ "SalesInvoice": "A5" }</c>.</param>
/// <param name="dashboardLayout">The dashboard's card order and hidden cards, as M14 writes it; null when never saved.</param>
public sealed record MyPreferencesDto(
    bool isSaved,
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

/// <summary><c>GET /api/me</c> (screen 7): «الإدارة · hesham.adel · آخر دخول النهارده ٨:٣١ ص».</summary>
/// <param name="categoryName">The permission category in the reader's language; null for none.</param>
/// <param name="department">The employee's department; null for other user types.</param>
/// <param name="lastLoginAt">UTC.</param>
public sealed record MyProfileDto(
    string id,
    string fullName,
    string? userName,
    string? phoneNumber,
    string? email,
    [property: JsonConverter(typeof(JsonStringEnumConverter<UserType>))] UserType userType,
    string? categoryName,
    bool isSuperAdmin,
    string? department,
    DateTime? lastLoginAt);

/// <summary>
/// <c>PUT /api/me</c>: what I sign in with. A new username or phone ends every session
/// (<see cref="UpdateMyProfileResultDto.signedOut"/>).
/// </summary>
public sealed class UpdateMyProfileRequest
{
    /// <summary>Longest username or email (Identity's column).</summary>
    public const int NameMaxLength = 256;

    /// <summary>Longest phone (the column).</summary>
    public const int PhoneMaxLength = 20;

    /// <summary>A customer's or plumber's is their phone, so what they send here is not read.</summary>
    [Required(ErrorMessage = "Common.Required")]
    [StringLength(NameMaxLength, ErrorMessage = "Common.TooLong")]
    [RegularExpression(@"^[a-zA-Z0-9\-._@+]+$", ErrorMessage = "User.InvalidUserName")]
    public string userName { get; set; } = string.Empty;

    /// <summary>Checked in the service: a customer's or plumber's follows <c>PhoneNumbers</c>.</summary>
    [Required(ErrorMessage = "Common.Required")]
    [StringLength(PhoneMaxLength, ErrorMessage = "Common.TooLong")]
    public string phoneNumber { get; set; } = string.Empty;

    /// <summary>Unique when set; only customers and plumbers may leave it empty (contract M5 §1.2).</summary>
    [StringLength(NameMaxLength, ErrorMessage = "Common.TooLong")]
    [EmailAddress(ErrorMessage = "User.InvalidEmail")]
    public string? email { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value; }

    /// <summary>
    /// Needed only when the username or the phone changes (D85): whoever finds the session open can't
    /// move the account to their own phone.
    /// </summary>
    [StringLength(ChangeMyPasswordRequest.PasswordMaxLength, ErrorMessage = "Common.TooLong")]
    public string? currentPassword { get; set; }
}

/// <param name="signedOut">True when the username or phone changed: every session ended, sign in again.</param>
public sealed record UpdateMyProfileResultDto(bool signedOut);

/// <summary>
/// <c>PUT /api/me/password</c>. <see cref="client"/> and <see cref="rememberMe"/> say how to hand over the
/// new session, as at sign-in: the web's refresh cookie is not sent to <c>/api/me</c>.
/// </summary>
public sealed class ChangeMyPasswordRequest
{
    /// <summary>Longest password accepted.</summary>
    public const int PasswordMaxLength = 128;

    [Required(ErrorMessage = "Common.Required")]
    [StringLength(PasswordMaxLength, ErrorMessage = "Common.TooLong")]
    public string currentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Common.Required")]
    [StringLength(PasswordMaxLength, ErrorMessage = "Common.TooLong")]
    public string newPassword { get; set; } = string.Empty;

    [EnumDataType(typeof(LoginClient), ErrorMessage = "Common.InvalidValue")]
    [JsonConverter(typeof(JsonStringEnumConverter<LoginClient>))]
    public LoginClient client { get; set; } = LoginClient.Web;

    public bool rememberMe { get; set; }
}

/// <summary><c>GET /api/me/badges</c>: <c>{ approvals: 6, notifications: 3, groups: { "sales": 3 } }</c>.</summary>
/// <param name="approvals">Requests waiting for my decision.</param>
/// <param name="notifications">My unread notifications.</param>
/// <param name="groups">Sidebar group → its number; a group without a provider is absent.</param>
public sealed record MyBadgesDto(int approvals, int notifications, IReadOnlyDictionary<string, int> groups);
