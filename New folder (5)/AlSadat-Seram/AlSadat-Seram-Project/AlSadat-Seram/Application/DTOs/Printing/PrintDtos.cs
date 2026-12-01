using Domain.Enums;

namespace Application.DTOs.Printing;

/// <summary>
/// The company data printed in the header of every document (screen 75). Until M2 adds
/// <c>CompanyProfile</c> it comes from the <c>Company</c> configuration section.
/// </summary>
/// <param name="NameAr">Arabic name (required).</param>
/// <param name="NameEn">English name.</param>
/// <param name="CommercialRegister">السجل التجاري.</param>
/// <param name="TaxCard">البطاقة الضريبية.</param>
/// <param name="Address">Address line.</param>
/// <param name="Phone">First phone.</param>
/// <param name="Phone2">Second phone.</param>
/// <param name="InvoiceFooter">The line at the bottom of an invoice.</param>
/// <param name="Logo">Logo image bytes (PNG/JPEG), or null when there is none.</param>
public sealed record CompanyPrintProfile(
    string NameAr,
    string? NameEn,
    string? CommercialRegister,
    string? TaxCard,
    string? Address,
    string? Phone,
    string? Phone2,
    string? InvoiceFooter,
    byte[]? Logo);

/// <summary>One line of «آخر طباعة» on a document (screen 18): the latest print of each form.</summary>
/// <param name="Template">The printed form.</param>
/// <param name="PaperSize">The paper it was printed on.</param>
/// <param name="PrintedByName">Who printed it (name at the time).</param>
/// <param name="PrintedAt">When (UTC).</param>
public sealed record PrintLogItemDto(PrintTemplate Template, PaperSize PaperSize, string? PrintedByName, DateTime PrintedAt);
