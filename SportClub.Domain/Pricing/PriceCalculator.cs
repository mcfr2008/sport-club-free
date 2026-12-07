using SportClub.Domain.Entities;
using SportClub.Domain.Scheduling;

namespace SportClub.Domain.Pricing;

// One run of consecutive units priced by the same rule: "Prime time 19:00-21:00".
public record PriceLine(
    Guid PriceRuleId,
    string Description,
    DateTime StartAt,
    DateTime EndAt,
    decimal UnitPrice,
    decimal Amount);

// UnpricedAt: the local start of the first unit no rule covers; the booking cannot be priced.
public record PriceQuote(IReadOnlyList<PriceLine> Lines, decimal Total, DateTime? UnpricedAt);

// A unit to price: its start in UTC (what is stored) and in the venue's time (what rules use).
public readonly record struct LocalUnit(DateTime Utc, DateTime Local);

public static class PriceCalculator
{
    public static DayType DayTypeOf(DateOnly date, IReadOnlySet<DateOnly> holidays) =>
        holidays.Contains(date) ? DayType.Holiday
        : date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? DayType.Weekend
        : DayType.Weekday;

    // The rule for the unit that starts `minute` minutes after local midnight of `date`:
    // active, in effect that day, of that kind of day, covering the minute; where rules
    // overlap the highest priority wins, then the newest. 00:00-00:00 covers the whole day.
    public static PriceRule? RuleFor(IEnumerable<PriceRule> rules, DateOnly date, DayType dayType, int minute) => rules
        .Where(r => r.IsActive && r.DayType == dayType)
        .Where(r => r.EffectiveFrom <= date && (r.EffectiveTo == null || date <= r.EffectiveTo))
        .Where(r => minute >= DayWindow.Minute(r.StartTime) && minute < DayWindow.CloseMinute(r.EndTime))
        .OrderByDescending(r => r.Priority)
        .ThenByDescending(r => r.Id) // uuid v7: the newest rule last created
        .FirstOrDefault();

    public static PriceQuote Quote(IReadOnlyList<LocalUnit> units, IReadOnlyList<PriceRule> rules, IReadOnlySet<DateOnly> holidays)
    {
        var lines = new List<PriceLine>();
        PriceRule? current = null;
        LocalUnit runStart = default;
        var runUnits = 0;

        foreach (var unit in units)
        {
            var date = DateOnly.FromDateTime(unit.Local);
            var rule = RuleFor(rules, date, DayTypeOf(date, holidays), unit.Local.Hour * 60 + unit.Local.Minute);
            if (rule == null) return new PriceQuote([], 0, unit.Local);

            if (rule.Id != current?.Id)
            {
                if (current != null) lines.Add(Line(current, runStart, runUnits));
                current = rule;
                runStart = unit;
                runUnits = 0;
            }
            runUnits++;
        }
        if (current != null) lines.Add(Line(current, runStart, runUnits));

        return new PriceQuote(lines, lines.Sum(l => l.Amount), null);
    }

    private static PriceLine Line(PriceRule rule, LocalUnit start, int units)
    {
        var length = TimeUnits.Length * units;
        var amount = Math.Round(rule.PricePerHour * (decimal)length.TotalHours, 2, MidpointRounding.AwayFromZero);
        var description = $"{rule.Name} {start.Local:HH\\:mm}–{start.Local + length:HH\\:mm}";
        return new PriceLine(rule.Id, description, start.Utc, start.Utc + length, rule.PricePerHour, amount);
    }
}
