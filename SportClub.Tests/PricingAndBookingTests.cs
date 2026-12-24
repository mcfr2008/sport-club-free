using SportClub.Domain.Bookings;
using SportClub.Domain.Entities;
using SportClub.Domain.Pricing;
using SportClub.Domain.Scheduling;

namespace SportClub.Tests;

public class PriceCalculatorTests
{
    private static readonly DateOnly Monday = new(2026, 10, 26);
    private static readonly DateOnly Saturday = new(2026, 10, 24);
    private static readonly HashSet<DateOnly> NoHolidays = [];

    private static PriceRule Rule(string name, DayType day, int from, int to, decimal price, int priority = 0) => new()
    {
        Id = Guid.CreateVersion7(),
        Name = name,
        DayType = day,
        StartTime = new TimeOnly(from % 24, 0),
        EndTime = new TimeOnly(to % 24, 0),
        PricePerHour = price,
        Priority = priority,
        EffectiveFrom = new DateOnly(2026, 1, 1)
    };

    private static readonly PriceRule Normal = Rule("ราคาปกติ", DayType.Weekday, 0, 24, 1200);
    private static readonly PriceRule Prime = Rule("Prime time", DayType.Weekday, 18, 22, 1500, priority: 10);
    private static readonly PriceRule Weekend = Rule("วันหยุด", DayType.Weekend, 0, 24, 1600);

    // Bangkok is UTC+7: local 17:00 is 10:00 UTC.
    private static List<LocalUnit> Units(DateOnly date, int localHour, int count) =>
        Enumerable.Range(0, count).Select(i =>
        {
            var local = date.ToDateTime(new TimeOnly(localHour, 0)).AddMinutes(30 * i);
            return new LocalUnit(DateTime.SpecifyKind(local.AddHours(-7), DateTimeKind.Utc), local);
        }).ToList();

    [Fact]
    public void Prime_time_outranks_the_all_day_rate_and_lines_follow_the_rule_changes()
    {
        var quote = PriceCalculator.Quote(Units(Monday, 17, 4), [Normal, Prime], NoHolidays);

        Assert.Null(quote.UnpricedAt);
        Assert.Equal(["ราคาปกติ 17:00–18:00", "Prime time 18:00–19:00"], quote.Lines.Select(l => l.Description));
        Assert.Equal([1200m, 1500m], quote.Lines.Select(l => l.Amount));
        Assert.Equal(2700m, quote.Total);
    }

    [Fact]
    public void Half_an_hour_costs_half()
    {
        var quote = PriceCalculator.Quote(Units(Monday, 21, 3), [Normal, Prime], NoHolidays);
        Assert.Equal([1500m, 600m], quote.Lines.Select(l => l.Amount)); // 21:00-22:00 prime, 22:00-22:30 normal
    }

    [Fact]
    public void A_holiday_is_priced_as_a_holiday_not_as_its_weekday()
    {
        var holiday = Rule("นักขัตฤกษ์", DayType.Holiday, 0, 24, 2000);
        var quote = PriceCalculator.Quote(Units(Monday, 10, 2), [Normal, holiday], new HashSet<DateOnly> { Monday });
        Assert.Equal(2000m, quote.Total);
        Assert.Equal(DayType.Weekend, PriceCalculator.DayTypeOf(Saturday, NoHolidays));
    }

    [Fact]
    public void A_unit_no_rule_covers_makes_the_quote_unpriced()
    {
        var quote = PriceCalculator.Quote(Units(Saturday, 10, 2), [Normal, Prime], NoHolidays);
        Assert.Equal(Saturday.ToDateTime(new TimeOnly(10, 0)), quote.UnpricedAt);
        Assert.Empty(quote.Lines);
    }

    [Fact]
    public void A_rule_out_of_effect_is_ignored()
    {
        var old = Rule("เก่า", DayType.Weekend, 0, 24, 999, priority: 99);
        old.EffectiveTo = new DateOnly(2026, 6, 30);
        Assert.Equal(1600m, PriceCalculator.Quote(Units(Saturday, 10, 2), [old, Weekend], NoHolidays).Total);
    }
}

public class BookingRulesTests
{
    [Theory]
    [InlineData(BookingStatus.Confirmed, BookingStatus.Completed, true)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.NoShow, true)]
    [InlineData(BookingStatus.NoShow, BookingStatus.Confirmed, true)]
    [InlineData(BookingStatus.NoShow, BookingStatus.Cancelled, false)]
    [InlineData(BookingStatus.Completed, BookingStatus.Confirmed, false)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.Confirmed, false)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Cancelled, false)]
    [InlineData(BookingStatus.Completed, BookingStatus.Cancelled, false)]
    public void State_machine(BookingStatus from, BookingStatus to, bool allowed) =>
        Assert.Equal(allowed, BookingRules.CanMove(from, to));

    private static readonly CancellationPolicy[] Policies =
    [
        new() { MinHoursBefore = 48, RefundPercent = 100 },
        new() { MinHoursBefore = 24, RefundPercent = 50 },
        new() { MinHoursBefore = 0, RefundPercent = 0 }
    ];

    [Theory]
    [InlineData(72, 100)]
    [InlineData(48, 100)]
    [InlineData(30.5, 50)]
    [InlineData(23.9, 0)]
    public void Refund_follows_the_policy(double hoursBefore, decimal expected) =>
        Assert.Equal(expected, BookingRules.RefundPercent(Policies, hoursBefore, CancelReason.CustomerRequest));

    [Theory]
    [InlineData(72, true)]
    [InlineData(30, true)]
    [InlineData(10, false)]
    [InlineData(-1, false)]
    public void Reschedule_follows_the_policy_row(double hoursBefore, bool expected)
    {
        CancellationPolicy[] policies =
        [
            new() { MinHoursBefore = 24, AllowReschedule = true },
            new() { MinHoursBefore = 0, AllowReschedule = false }
        ];
        Assert.Equal(expected, BookingRules.CanReschedule(policies, hoursBefore));
    }

    [Theory]
    [InlineData(1000, 600, 100, 400)]
    [InlineData(1000, 600, 50, 200)]
    [InlineData(1000, 600, 0, 0)]
    [InlineData(600, 1000, 100, 0)]
    public void Moving_to_a_cheaper_time_refunds_the_difference_at_the_policy_percent(decimal paid, decimal newTotal, decimal percent, decimal expected) =>
        Assert.Equal(expected, BookingRules.RescheduleRefund(paid, newTotal, percent));

    [Theory]
    [InlineData(800, 600, 50, CancelReason.CustomerRequest, 300)]
    [InlineData(300, 1000, 50, CancelReason.CustomerRequest, 150)]
    [InlineData(800, 600, 100, CancelReason.Weather, 800)]
    public void Cancelling_counts_no_more_than_the_price_for_the_customer(decimal paid, decimal total, decimal percent, CancelReason reason, decimal expected) =>
        Assert.Equal(expected, BookingRules.CancelRefund(paid, total, percent, reason));

    [Fact]
    public void Weather_refunds_everything_whatever_the_policy() =>
        Assert.Equal(100m, BookingRules.RefundPercent(Policies, 1, CancelReason.Weather));

    [Fact]
    public void Booking_numbers_read_well_and_check_in_codes_are_long()
    {
        var no = BookingCodes.NewBookingNo(new DateOnly(2026, 10, 25));
        Assert.Matches("^BK261025-[0-9A-HJKMNP-TV-Z]{5}$", no);
        Assert.Matches("^[0-9a-f]{32}$", BookingCodes.NewCheckInCode());
        Assert.Matches("^PM261025-[0-9A-HJKMNP-TV-Z]{5}$", BookingCodes.NewPaymentNo(new DateOnly(2026, 10, 25)));
    }
}
