namespace PizzaTracking.Domain.Insights;

/// <summary>"Today" and "peak hour" mean the restaurant's local time, not UTC.</summary>
public sealed class RestaurantClock(TimeZoneInfo zone)
{
    public DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);

    public DateTime StartOfDayUtc(DateOnly localDay)
    {
        var local = localDay.ToDateTime(TimeOnly.MinValue);
        // DST can skip midnight (Egypt does): that instant does not exist.
        while (zone.IsInvalidTime(local)) local = local.AddMinutes(30);
        return TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }
}
