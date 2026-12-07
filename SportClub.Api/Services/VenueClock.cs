using System.Collections.Concurrent;

namespace SportClub.Api.Services;

// UTC (stored, sent) <-> the venue's local time (opening hours, prices, dates people say).
public static class VenueClock
{
    private static readonly ConcurrentDictionary<string, TimeZoneInfo> Zones = new();

    private static TimeZoneInfo Zone(string timeZone) => Zones.GetOrAdd(timeZone, TimeZoneInfo.FindSystemTimeZoneById);

    public static DateTime ToLocal(DateTime utc, string timeZone) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(utc, Zone(timeZone)), DateTimeKind.Unspecified);

    public static DateTime ToUtc(DateTime local, string timeZone) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Zone(timeZone));

    public static DateOnly Today(DateTime utcNow, string timeZone) => DateOnly.FromDateTime(ToLocal(utcNow, timeZone));

    // [start, end) in UTC of a local date.
    public static (DateTime Start, DateTime End) DayInUtc(DateOnly date, string timeZone) =>
        (ToUtc(date.ToDateTime(TimeOnly.MinValue), timeZone), ToUtc(date.AddDays(1).ToDateTime(TimeOnly.MinValue), timeZone));
}
