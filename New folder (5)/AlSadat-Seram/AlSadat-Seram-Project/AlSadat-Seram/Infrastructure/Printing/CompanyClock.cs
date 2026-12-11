namespace Infrastructure.Printing;

/// <summary>
/// The company's local time (Egypt). The database stores UTC; printed and exported times are shown
/// in this zone. Uses the Windows id, which .NET also resolves on Linux.
/// </summary>
public static class CompanyClock
{
    private const string TimeZoneId = "Egypt Standard Time";

    /// <summary>The company's time zone.</summary>
    public static TimeZoneInfo TimeZone { get; } = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    /// <summary>The current company-local time.</summary>
    /// <param name="timeProvider">The clock.</param>
    public static DateTime Now(TimeProvider timeProvider)
        => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), TimeZone).DateTime;

    /// <summary>The UTC moment a company-local day starts.</summary>
    /// <param name="day">The day.</param>
    public static DateTime StartOfDayUtc(DateOnly day)
    {
        var midnight = day.ToDateTime(TimeOnly.MinValue);
        // The clocks go forward at midnight in April: that day starts at 01:00.
        if (TimeZone.IsInvalidTime(midnight))
            midnight = midnight.AddHours(1);
        return TimeZoneInfo.ConvertTimeToUtc(midnight, TimeZone);
    }

    /// <summary>Converts a stored UTC time (any <see cref="DateTimeKind"/> is read as UTC) to company-local time.</summary>
    /// <param name="utc">A time as stored in the database.</param>
    public static DateTime ToLocal(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZone);
}
