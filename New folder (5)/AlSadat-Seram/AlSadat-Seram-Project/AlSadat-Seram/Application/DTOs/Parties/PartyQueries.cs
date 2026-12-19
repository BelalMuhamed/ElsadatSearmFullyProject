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

/// <summary>A party list as Excel or PDF (D59): the list filters, the columns, and the picked ids or one page.</summary>
public abstract class PartyExportQuery
{
    [StringLength(PartyListQuery.SearchMaxLength, ErrorMessage = "Common.TooLong")]
    public string? Search { get; set; }

    public int? GovernorateId { get; set; }

    public int? CityId { get; set; }

    public ExportFormat Format { get; set; } = ExportFormat.Excel;

    /// <summary>Column keys separated by commas; empty = all.</summary>
    public string? Columns { get; set; }

    /// <summary>Picked ids separated by commas.</summary>
    public string? Ids { get; set; }

    /// <summary>With <see cref="PageSize"/>: that page of the list only.</summary>
    public int? Page { get; set; }

    public int? PageSize { get; set; }
}
