using Infrastructure.Printing;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>Where a company day starts, in UTC.</summary>
public class CompanyClockTests
{
    [Fact]
    public void A_winter_day_starts_two_hours_before_utc_midnight()
        => Assert.Equal(new DateTime(2026, 12, 10, 22, 0, 0), CompanyClock.StartOfDayUtc(new DateOnly(2026, 12, 11)));

    [Fact]
    public void A_summer_day_starts_three_hours_before_utc_midnight()
        => Assert.Equal(new DateTime(2026, 7, 9, 21, 0, 0), CompanyClock.StartOfDayUtc(new DateOnly(2026, 7, 10)));

    [Fact]
    public void Every_day_of_the_year_has_a_start_even_when_the_clocks_change_at_midnight()
    {
        for (var day = new DateOnly(2026, 1, 1); day.Year == 2026; day = day.AddDays(1))
            Assert.Equal(day, DateOnly.FromDateTime(CompanyClock.ToLocal(CompanyClock.StartOfDayUtc(day))));
    }
}
