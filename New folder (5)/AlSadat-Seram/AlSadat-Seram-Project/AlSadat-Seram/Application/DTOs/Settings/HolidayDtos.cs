using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Settings;

/// <summary>A public holiday on screen 77 (contract M2 §2.3).</summary>
/// <param name="Id">The holiday.</param>
/// <param name="Name">Its name in the request's language.</param>
/// <param name="NameAr">Arabic name, for the form.</param>
/// <param name="NameEn">English name, for the form.</param>
/// <param name="FromDate">First day off.</param>
/// <param name="ToDate">Last day off.</param>
/// <param name="Days">How many days.</param>
public sealed record HolidayDto(
    int Id, string Name, string NameAr, string? NameEn, DateOnly FromDate, DateOnly ToDate, int Days);

/// <summary>The holidays with a day in one year.</summary>
/// <param name="Year">The year.</param>
/// <param name="Items">The holidays, earliest first.</param>
public sealed record HolidayYearDto(int Year, IReadOnlyList<HolidayDto> Items);

/// <summary>Adding or editing a holiday.</summary>
public sealed class HolidayRequest : ReferenceNameRequest
{
    /// <summary>First day off.</summary>
    [Required(ErrorMessage = "Common.Required")]
    public DateOnly? FromDate { get; set; }

    /// <summary>Last day off; empty = one day.</summary>
    public DateOnly? ToDate { get; set; }
}
