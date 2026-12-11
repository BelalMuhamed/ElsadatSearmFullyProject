using System.Linq.Expressions;
using Domain.Common;
using Domain.Entities.Commonitems;

namespace Domain.Entities.HR;

/// <summary>A public holiday, one row from its first day to its last (D98, contract M2 §1.5).</summary>
[Audited(AuditAreas.LeaveTypes, ReferenceProperty = nameof(NameAr))]
public class PublicHoliday : BaseEntity, ILocalizedName, IAuditedEntity
{
    /// <summary>The longest holiday, in days.</summary>
    public const int MaxDays = 30;

    /// <inheritdoc />
    public string NameAr { get; set; } = string.Empty;

    /// <inheritdoc />
    public string? NameEn { get; set; }

    /// <summary>First day off.</summary>
    public DateOnly FromDate { get; set; }

    /// <summary>Last day off; the same as the first for a one-day holiday.</summary>
    public DateOnly ToDate { get; set; }

    /// <inheritdoc />
    public string? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public string? UpdatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }

    /// <summary>True when <paramref name="day"/> is off because of this holiday.</summary>
    /// <param name="day">The day.</param>
    public bool Covers(DateOnly day) => FromDate <= day && day <= ToDate;

    /// <summary>The holidays with at least one day in a period; EF translates it to SQL.</summary>
    /// <param name="first">The period's first day.</param>
    /// <param name="last">The period's last day.</param>
    public static Expression<Func<PublicHoliday, bool>> Touches(DateOnly first, DateOnly last)
        => holiday => holiday.FromDate <= last && holiday.ToDate >= first;

    /// <summary>The holidays with at least one day in a month; EF translates it to SQL.</summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month, 1 to 12.</param>
    public static Expression<Func<PublicHoliday, bool>> InMonth(int year, int month)
        => Touches(new DateOnly(year, month, 1), new DateOnly(year, month, DateTime.DaysInMonth(year, month)));
}
