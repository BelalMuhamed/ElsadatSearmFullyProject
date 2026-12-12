using Domain.Common;
using System.ComponentModel.DataAnnotations;

namespace Domain.Entities.Settings;

/// <summary>The company's details on every print (screen 75, contract M2 §1.3). One row, made by the migration.</summary>
[Audited(AuditAreas.CompanyProfile, ReferenceProperty = nameof(NameAr))]
public class CompanyProfile : IAuditedEntity
{
    /// <summary>The only row's id.</summary>
    public const byte SingleId = 1;

    /// <summary>Longest company name.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Longest commercial register or tax card.</summary>
    public const int RegisterMaxLength = 50;

    /// <summary>Longest address or invoice line.</summary>
    public const int LineMaxLength = 300;

    /// <summary>Longest phone.</summary>
    public const int PhoneMaxLength = 20;

    /// <summary>The VAT rate before anyone edits it (Egypt's standard rate).</summary>
    public const decimal DefaultVatRate = 14m;

    /// <summary>Highest VAT rate.</summary>
    public const decimal MaxVatRate = 100m;

    /// <summary>Decimals the rate keeps.</summary>
    public const int VatRateDecimals = 2;

    public byte Id { get; set; } = SingleId;

    /// <summary>Arabic name. Both names are required, unlike other two-language records.</summary>
    public string NameAr { get; set; } = string.Empty;

    /// <summary>English name.</summary>
    public string NameEn { get; set; } = string.Empty;

    /// <summary>السجل التجاري.</summary>
    public string? CommercialRegister { get; set; }

    /// <summary>البطاقة الضريبية.</summary>
    public string? TaxCard { get; set; }

    /// <summary>The VAT rate a new invoice starts with, 0–100 (D10 b, contract M3 §1.7).</summary>
    public decimal VatRate { get; set; } = DefaultVatRate;

    /// <summary>True for 0–100 with at most two decimals (the column is <c>decimal(5,2)</c>).</summary>
    public static bool IsValidVatRate(decimal rate)
        => rate >= 0m && rate <= MaxVatRate && decimal.Round(rate, VatRateDecimals) == rate;

    /// <summary>Address line.</summary>
    public string? Address { get; set; }

    /// <summary>First phone.</summary>
    public string? Phone { get; set; }

    /// <summary>Second phone.</summary>
    public string? Phone2 { get; set; }

    /// <summary>The line at the bottom of an invoice.</summary>
    public string? InvoiceFooter { get; set; }

    /// <summary>The uploaded logo; null = the one that ships with the program. Logged as an event.</summary>
    [NotAudited]
    public Guid? LogoAttachmentId { get; set; }

    /// <inheritdoc />
    public string? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public string? UpdatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }

    /// <summary>Two edits at the same moment: the second save fails with 409 (D33).</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}
