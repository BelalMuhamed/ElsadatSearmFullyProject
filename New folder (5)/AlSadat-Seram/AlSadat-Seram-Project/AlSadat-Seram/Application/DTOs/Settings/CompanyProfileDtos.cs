using System.ComponentModel.DataAnnotations;
using Domain.Entities.Settings;

namespace Application.DTOs.Settings;

/// <summary>The company's details on screen 75 (contract M2 §2.2).</summary>
/// <param name="NameAr">Arabic name.</param>
/// <param name="NameEn">English name.</param>
/// <param name="CommercialRegister">السجل التجاري.</param>
/// <param name="TaxCard">البطاقة الضريبية.</param>
/// <param name="Address">Address line.</param>
/// <param name="Phone">First phone.</param>
/// <param name="Phone2">Second phone.</param>
/// <param name="InvoiceFooter">The line at the bottom of an invoice.</param>
/// <param name="HasCustomLogo">False = the logo that ships with the program.</param>
/// <param name="VatRate">The VAT rate every new invoice starts with, 0–100 (D10).</param>
/// <param name="RowVersion">Send it back on save; someone else's save in between → 409.</param>
/// <param name="UpdatedByName">Who saved it last.</param>
/// <param name="UpdatedAt">When (UTC).</param>
public sealed record CompanyProfileDto(
    string NameAr, string NameEn, string? CommercialRegister, string? TaxCard, string? Address,
    string? Phone, string? Phone2, string? InvoiceFooter,
    bool HasCustomLogo, decimal VatRate, string RowVersion, string? UpdatedByName, DateTime? UpdatedAt);

/// <summary>The form's fields, as the preview sends them before saving.</summary>
public class CompanyProfileRequest
{
    private const string PhonePattern = @"^[\d\s+\-]{5,20}$";

    /// <summary>Arabic name.</summary>
    [Required(ErrorMessage = "Common.Required")]
    [MaxLength(CompanyProfile.NameMaxLength, ErrorMessage = "Common.TooLong")]
    public string NameAr { get; set; } = string.Empty;

    /// <summary>English name.</summary>
    [Required(ErrorMessage = "Common.Required")]
    [MaxLength(CompanyProfile.NameMaxLength, ErrorMessage = "Common.TooLong")]
    public string NameEn { get; set; } = string.Empty;

    /// <summary>السجل التجاري.</summary>
    [MaxLength(CompanyProfile.RegisterMaxLength, ErrorMessage = "Common.TooLong")]
    public string? CommercialRegister { get; set; }

    /// <summary>البطاقة الضريبية.</summary>
    [MaxLength(CompanyProfile.RegisterMaxLength, ErrorMessage = "Common.TooLong")]
    public string? TaxCard { get; set; }

    /// <summary>Address line.</summary>
    [MaxLength(CompanyProfile.LineMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Address { get; set; }

    /// <summary>First phone: digits, spaces, + and -.</summary>
    [RegularExpression(PhonePattern, ErrorMessage = "Company.InvalidPhone")]
    public string? Phone { get; set; }

    /// <summary>Second phone.</summary>
    [RegularExpression(PhonePattern, ErrorMessage = "Company.InvalidPhone")]
    public string? Phone2 { get; set; }

    /// <summary>The line at the bottom of an invoice.</summary>
    [MaxLength(CompanyProfile.LineMaxLength, ErrorMessage = "Common.TooLong")]
    public string? InvoiceFooter { get; set; }
}

/// <summary>Saving the form.</summary>
public sealed class UpdateCompanyProfileRequest : CompanyProfileRequest
{
    /// <summary>The version the form was read at.</summary>
    [Required(ErrorMessage = "Common.Required")]
    public string RowVersion { get; set; } = string.Empty;

    /// <summary>
    /// The VAT rate (D10), 0–100 with at most two decimals. Empty keeps the saved rate until screen 75
    /// gets its field in M3's frontend, which then makes it required (contract M3 §2.5).
    /// </summary>
    public decimal? VatRate { get; set; }
}
