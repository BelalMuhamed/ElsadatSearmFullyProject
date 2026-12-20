using System.Globalization;
using System.Text;

namespace Application.Common;

/// <summary>Egyptian phone numbers of customers, suppliers and plumbers (contract M5 §1.1), stored in one form.</summary>
public static class PhoneNumbers
{
    private const int MobileLength = 11;
    private const int LandlineMinLength = 9;
    private const int LandlineMaxLength = 10;
    private const string CountryCode = "20";

    private static readonly string[] MobilePrefixes = ["010", "011", "012", "015"];

    /// <summary>
    /// The number as stored: Arabic digits become 0–9, spaces, dashes and invisible direction marks (pasted
    /// from WhatsApp or Excel) go, and a leading <c>+20</c>, <c>0020</c> or <c>20</c> becomes <c>0</c>.
    /// Anything else stays, so <see cref="IsMobile"/> refuses it.
    /// </summary>
    public static string Normalize(string? phone)
    {
        var number = Clean(phone);
        if (number.StartsWith('+'))
            number = number[1..];
        else if (number.StartsWith("00", StringComparison.Ordinal))
            number = number[2..];
        // A local number starts with 0, so a leading 20 is always the country code; +20 (0)10… is written too.
        return number.StartsWith(CountryCode, StringComparison.Ordinal)
            ? "0" + number[CountryCode.Length..].TrimStart('0')
            : number;
    }

    /// <summary>
    /// <see cref="Normalize"/> for an Excel cell: a phone typed as a number loses its leading zero
    /// (<c>1001234567</c>), and every Egyptian number starts with one, so it is put back.
    /// </summary>
    public static string FromCell(string cell)
    {
        var number = Normalize(cell);
        return !number.StartsWith('0') && IsMobileOrLandline("0" + number) ? "0" + number : number;
    }

    /// <summary>
    /// What a search box text looks for inside stored numbers, or null when it isn't part of a number. A bare
    /// leading <c>20</c> stays: it may be the middle of a number.
    /// </summary>
    public static string? SearchText(string text)
    {
        var part = Clean(text);
        if (part.StartsWith("+" + CountryCode, StringComparison.Ordinal) || part.StartsWith("00" + CountryCode, StringComparison.Ordinal))
            part = Normalize(part);
        return part.Length > 0 && part.All(char.IsAsciiDigit) ? part : null;
    }

    /// <summary>English digits, without spaces, dashes and invisible marks.</summary>
    private static string Clean(string? phone)
    {
        var text = new StringBuilder();
        foreach (var c in phone ?? string.Empty)
        {
            if (char.IsDigit(c))
                text.Append((char)('0' + CharUnicodeInfo.GetDecimalDigitValue(c)));
            else if (!char.IsWhiteSpace(c) && c != '-' && char.GetUnicodeCategory(c) != UnicodeCategory.Format)
                text.Append(c);
        }

        return text.ToString();
    }

    /// <summary>True for a normalized 11-digit mobile number starting with 010, 011, 012 or 015.</summary>
    public static bool IsMobile(string normalized)
        => normalized.Length == MobileLength && HasMobilePrefix(normalized) && normalized.All(char.IsAsciiDigit);

    /// <summary>
    /// True for a mobile number, or a landline with its area code (9 or 10 digits). A shorter number with a
    /// mobile prefix is a mobile number missing digits, not a landline.
    /// </summary>
    public static bool IsMobileOrLandline(string normalized)
        => IsMobile(normalized)
           || (normalized.Length is >= LandlineMinLength and <= LandlineMaxLength
               && normalized[0] == '0' && normalized[1] != '0'
               && !HasMobilePrefix(normalized) && normalized.All(char.IsAsciiDigit));

    private static bool HasMobilePrefix(string number)
        => MobilePrefixes.Any(prefix => number.StartsWith(prefix, StringComparison.Ordinal));
}
