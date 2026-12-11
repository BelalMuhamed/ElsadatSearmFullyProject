using System.ComponentModel.DataAnnotations;
using Domain.Common;

namespace Application.DTOs.Settings;

/// <summary>The two names of a reference record (contract M2 §1.1), as every settings form sends them.</summary>
public class ReferenceNameRequest
{
    /// <summary>Arabic name.</summary>
    [Required(ErrorMessage = "Common.Required")]
    [MaxLength(ILocalizedName.MaxLength, ErrorMessage = "Common.TooLong")]
    public string NameAr { get; set; } = string.Empty;

    /// <summary>English name; empty shows the Arabic one.</summary>
    [MaxLength(ILocalizedName.MaxLength, ErrorMessage = "Common.TooLong")]
    public string? NameEn { get; set; }
}
