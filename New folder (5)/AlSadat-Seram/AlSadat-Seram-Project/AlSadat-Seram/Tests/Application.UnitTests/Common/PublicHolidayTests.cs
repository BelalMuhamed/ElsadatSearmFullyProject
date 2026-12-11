using Application.Helper;
using Domain.Entities.HR;
using Domain.Enums;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>A holiday of several days in one row (D98, contract M2 §1.5).</summary>
public class PublicHolidayTests
{
    private static readonly PublicHoliday Eid = Holiday(new DateOnly(2026, 4, 29), new DateOnly(2026, 5, 2));
    private static readonly PublicHoliday LaborDay = Holiday(new DateOnly(2026, 5, 1), new DateOnly(2026, 5, 1));

    private static PublicHoliday Holiday(DateOnly from, DateOnly to) => new() { FromDate = from, ToDate = to };

    [Theory]
    [InlineData(4, 28, false)]
    [InlineData(4, 29, true)]
    [InlineData(4, 30, true)]
    [InlineData(5, 2, true)]
    [InlineData(5, 3, false)]
    public void Covers_every_day_from_the_first_to_the_last(int month, int day, bool expected)
        => Assert.Equal(expected, Eid.Covers(new DateOnly(2026, month, day)));

    [Theory]
    [InlineData(4, 30, false)]
    [InlineData(5, 1, true)]
    [InlineData(5, 2, false)]
    public void A_one_day_holiday_covers_that_day_only(int month, int day, bool expected)
        => Assert.Equal(expected, LaborDay.Covers(new DateOnly(2026, month, day)));

    [Theory]
    [InlineData(2026, 3, false)]
    [InlineData(2026, 4, true)]
    [InlineData(2026, 5, true)]
    [InlineData(2026, 6, false)]
    [InlineData(2025, 4, false)]
    public void A_holiday_over_two_months_is_in_both(int year, int month, bool expected)
        => Assert.Equal(expected, PublicHoliday.InMonth(year, month).Compile()(Eid));

    [Fact]
    public void Overlapping_holidays_take_each_day_off_once()
    {
        var none = WorkingDays([]);

        Assert.Equal(none - 2, WorkingDays([Eid]));
        Assert.Equal(none - 2, WorkingDays([Eid, LaborDay]));
    }

    /// <summary>May 2026 with Sundays off only: May 1 and 2 are working days without holidays.</summary>
    private static int WorkingDays(List<PublicHoliday> holidays)
        => EmployeeWorkingDaysCalculate.CalculateWorkingDays(2026, 5, WeekDays.Sunday, null, holidays);
}
