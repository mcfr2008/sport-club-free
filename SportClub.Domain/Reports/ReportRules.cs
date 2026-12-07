using SportClub.Domain.Scheduling;

namespace SportClub.Domain.Reports;

public static class ReportRules
{
    // [from, to] in local dates, both included, at most maxDays of them.
    public static bool IsValidRange(DateOnly from, DateOnly to, int maxDays) =>
        to >= from && to.DayNumber - from.DayNumber < maxDays;

    // How long a field is open on a day; closed or no hours: 0.
    public static int OpenMinutes(DayWindow? window) => window is { } open ? open.Close - open.Open : 0;

    // Percent of the open time that was booked, 2 decimals; nothing open: 0.
    public static decimal Rate(int bookedMinutes, int openMinutes) =>
        openMinutes <= 0 ? 0 : Math.Round(bookedMinutes * 100m / openMinutes, 2, MidpointRounding.AwayFromZero);

    // The period just before [from, to], as long as it (A71): 1-30 Nov compares with 2-31 Oct.
    public static (DateOnly From, DateOnly To) PreviousRange(DateOnly from, DateOnly to)
    {
        var days = to.DayNumber - from.DayNumber + 1;
        return (from.AddDays(-days), from.AddDays(-1));
    }

    // How much now differs from before, in percent, 1 decimal; nothing before: null (no percent of 0).
    public static decimal? Change(decimal now, decimal before) =>
        before == 0 ? null : Math.Round((now - before) * 100m / Math.Abs(before), 1, MidpointRounding.AwayFromZero);
}
