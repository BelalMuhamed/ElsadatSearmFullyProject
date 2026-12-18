using System.Globalization;
using Application.Common;
using Application.DTOs.Printing;
using Domain.Enums;

namespace Infrastructure.Printing;

/// <summary>
/// Everything the shared header and footer need (F12), resolved once before the PDF is drawn:
/// the company, the paper, the title and number, who prints and when, and the labels in the
/// request's language. Built by <see cref="IPrintContextFactory"/>.
/// </summary>
/// <param name="Company">The company header data.</param>
/// <param name="PaperSize">A4 (full header) or A5 (short header).</param>
/// <param name="Title">The form's title, e.g. «فاتورة بيع».</param>
/// <param name="DocumentNumber">The document number, e.g. <c>INV-1040</c>; null for a report.</param>
/// <param name="Language"><c>ar</c> or <c>en</c>.</param>
/// <param name="PrintedByLine">«طبعها هشام عادل · ١٩ / ١٠ / ٢٠٢٦ ١١:٤٠».</param>
/// <param name="PageLabelFormat">«صفحة {0} من {1}».</param>
/// <param name="CommercialRegisterLabel">«س.ت {0}».</param>
/// <param name="TaxCardLabel">«بطاقة ضريبية {0}».</param>
public sealed record PrintContext(
    CompanyPrintProfile Company,
    PaperSize PaperSize,
    string Title,
    string? DocumentNumber,
    string Language,
    string PrintedByLine,
    string PageLabelFormat,
    string CommercialRegisterLabel,
    string TaxCardLabel)
{
    private const char LeftToRightIsolate = '\u2066';
    private const char PopDirectionalIsolate = '\u2069';
    private const char LeftToRightMark = '\u200E';

    /// <summary>True for Arabic: the page flows right to left and digits are Arabic-Indic.</summary>
    public bool IsArabic => Language != "en";

    /// <summary>The company name in the print language (English falls back to Arabic).</summary>
    public string CompanyName => IsArabic ? Company.NameAr : Company.NameEn ?? Company.NameAr;

    /// <summary>Text with its digits in the print language's form.</summary>
    /// <param name="text">Any text.</param>
    public string Digits(string? text) => IsArabic ? ArabicDigits.Convert(text) : text ?? string.Empty;

    /// <summary>
    /// Keeps a left-to-right value (phone, tax id, product code) in its own order inside an Arabic
    /// line: «048 260 1122» would otherwise show as «1122 260 048». Wraps it in Unicode isolates, with
    /// a left-to-right mark first: the PDF engine ignores the isolates inside a longer Arabic line, and
    /// without the mark a leading «+» jumps to the far end («201008319684+»).
    /// </summary>
    /// <param name="text">A Latin-script value.</param>
    public string Ltr(string? text)
        => string.IsNullOrEmpty(text) ? string.Empty : IsArabic ? $"{LeftToRightIsolate}{LeftToRightMark}{text}{LeftToRightMark}{PopDirectionalIsolate}" : text;

    /// <summary>A grouped number in the print language's digits (١٢١٬٨٥٩ / 121,859).</summary>
    /// <param name="value">The number.</param>
    public string FormatNumber(decimal value)
        => IsArabic
            ? ArabicDigits.FormatNumber(value)
            : value.ToString(decimal.Truncate(value) == value ? "#,0" : "#,0.00", CultureInfo.InvariantCulture);

    /// <summary>A grouped quantity, up to three decimals and none when whole (١٢ / 12.5), in the print language's digits.</summary>
    /// <param name="value">The quantity.</param>
    public string FormatQuantity(decimal value)
        => IsArabic ? ArabicDigits.FormatQuantity(value) : value.ToString(ArabicDigits.QuantityFormat, CultureInfo.InvariantCulture);
}
