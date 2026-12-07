using SportClub.Domain.Reports;
using SportClub.Domain.Scheduling;

namespace SportClub.Tests;

public class ReportRulesTests
{
    private static readonly DateOnly Day = new(2026, 10, 1);

    [Theory]
    [InlineData(0, true)]
    [InlineData(30, true)]
    [InlineData(31, false)]
    [InlineData(-1, false)]
    public void A_range_has_at_most_max_days_both_ends_included(int days, bool expected) =>
        Assert.Equal(expected, ReportRules.IsValidRange(Day, Day.AddDays(days), 31));

    [Fact]
    public void Open_minutes_of_a_day()
    {
        Assert.Equal(480, ReportRules.OpenMinutes(new DayWindow(16 * 60, DayWindow.EndOfDay)));
        Assert.Equal(0, ReportRules.OpenMinutes(null));
    }

    [Theory]
    [InlineData(120, 480, 25.00)]
    [InlineData(60, 480, 12.50)]
    [InlineData(10, 30, 33.33)]
    [InlineData(30, 0, 0)]
    public void Rate_is_a_percent_of_the_open_time(int booked, int open, decimal expected) =>
        Assert.Equal(expected, ReportRules.Rate(booked, open));

    [Fact]
    public void The_period_before_is_as_long_and_ends_the_day_before()
    {
        Assert.Equal((new DateOnly(2026, 10, 2), new DateOnly(2026, 10, 31)), ReportRules.PreviousRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)));
        Assert.Equal((new DateOnly(2026, 11, 14), new DateOnly(2026, 11, 14)), ReportRules.PreviousRange(new DateOnly(2026, 11, 15), new DateOnly(2026, 11, 15)));
    }

    [Theory]
    [InlineData(1500, 1000, 50.0)]
    [InlineData(500, 1000, -50.0)]
    [InlineData(1000, 3000, -66.7)]
    [InlineData(100, -100, 200.0)]
    public void Change_is_a_percent_of_before(decimal now, decimal before, decimal expected) =>
        Assert.Equal(expected, ReportRules.Change(now, before));

    [Fact]
    public void Nothing_before_has_no_percent() => Assert.Null(ReportRules.Change(1000, 0));
}
