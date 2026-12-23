using Application.CommonPagination;
using Application.DTOs.Export;
using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Parties;

/// <summary>The filters every party list has (contract M5 §2); all optional, all in the URL (D58).</summary>
public abstract class PartyListQuery : PageRequest
{
    /// <summary>Longest search text.</summary>
    public const int SearchMaxLength = 100;

    /// <summary>Part of the name or of the phone number.</summary>
    [StringLength(SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    public int? GovernorateId { get; set; }

    public int? CityId { get; set; }
}

/// <summary>A party list as Excel or PDF (D59), with the list's filters.</summary>
public abstract class PartyExportQuery : ListExportQuery
{
    [StringLength(PartyListQuery.SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    public int? GovernorateId { get; set; }

    public int? CityId { get; set; }
}
