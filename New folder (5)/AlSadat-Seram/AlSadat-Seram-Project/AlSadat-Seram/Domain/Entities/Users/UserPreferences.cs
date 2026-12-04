using Domain.Enums;

namespace Domain.Entities.Users;

/// <summary>
/// One user's interface settings (screen 7, contract M1 §1.5). The row is made on the first save;
/// until then the API answers with the defaults. Muting notifications lives in <c>NotificationMutes</c> (F8).
/// </summary>
public class UserPreferences
{
    /// <summary>The default language.</summary>
    public const string DefaultLanguage = "ar";

    /// <summary>The languages there is a build for (D48).</summary>
    public static readonly IReadOnlyList<string> Languages = ["ar", "en"];

    /// <summary>Longest <see cref="LastPaperByDocument"/> JSON.</summary>
    public const int LastPaperByDocumentMaxLength = 1000;

    /// <summary>Longest <see cref="DashboardLayout"/> JSON.</summary>
    public const int DashboardLayoutMaxLength = 2000;

    /// <summary>The user; also the key.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary><c>ar</c> or <c>en</c>. Wins after sign-in: the frontend reloads into that build (D48).</summary>
    public string Language { get; set; } = DefaultLanguage;

    public ThemePreference Theme { get; set; } = ThemePreference.Dark;

    public DigitStyle Digits { get; set; } = DigitStyle.Arabic;

    public PaperSize DefaultPaper { get; set; } = PaperSize.A4;

    /// <summary>JSON of the last paper per document type: <c>{"SalesInvoice":"A5"}</c>.</summary>
    public string? LastPaperByDocument { get; set; }

    /// <summary>JSON of the dashboard's card order and hidden cards (M14 reads it).</summary>
    public string? DashboardLayout { get; set; }

    /// <summary>UTC.</summary>
    public DateTime UpdatedAt { get; set; }
}
