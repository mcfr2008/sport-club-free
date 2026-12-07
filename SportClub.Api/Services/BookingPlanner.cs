using SportClub.Domain.Entities;
using SportClub.Domain.Venues;
using SportClub.Domain.Pricing;
using SportClub.Domain.Scheduling;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

// What a booking of a field from start to end would be: whether it may be made at all, which
// fields' units it takes, and what it costs. The quote and the booking itself both use it, so
// what a customer is quoted is what they are charged.
public record BookingPlan(
    Venue Venue,
    Field Field,
    IReadOnlySet<Guid> FieldIds,
    IReadOnlyList<DateTime> Units,
    PriceQuote Quote);

public class BookingPlanner
{
    private readonly SportClubDbContext _db;

    public BookingPlanner(SportClubDbContext db)
    {
        _db = db;
    }

    public async Task<BookingPlan> PlanAsync(Guid fieldId, DateTime startAt, DateTime endAt, DateTime now)
    {
        startAt = AsUtc(startAt);
        endAt = AsUtc(endAt);

        var field = await _db.Fields.AsNoTracking().Include(f => f.OpeningHours)
            .FirstOrDefaultAsync(f => f.Id == fieldId && f.IsActive) ?? throw CommonErrors.NotFound("Field");
        var venue = await _db.Venues.AsNoTracking().FirstAsync(v => v.Id == field.VenueId);
        if (!venue.IsActive) throw Errors.VenueClosed();

        if (!TimeUnits.IsAligned(startAt) || !TimeUnits.IsAligned(endAt) || endAt <= startAt) throw Errors.SlotNotAligned();
        if ((endAt - startAt).TotalMinutes < venue.MinBookingMinutes) throw Errors.BookingTooShort(venue.MinBookingMinutes);
        if (startAt <= now) throw Errors.BookingInPast();

        var localStart = VenueClock.ToLocal(startAt, venue.TimeZone);
        var localEnd = VenueClock.ToLocal(endAt, venue.TimeZone);
        var date = DateOnly.FromDateTime(localStart);
        if (date > VenueClock.Today(now, venue.TimeZone).AddDays(venue.MaxAdvanceDays)) throw Errors.BookingTooFarAhead(venue.MaxAdvanceDays);

        // Within one day's opening hours; an end at midnight is minute 1440 of the same day.
        var endMinute = DateOnly.FromDateTime(localEnd) == date ? localEnd.Hour * 60 + localEnd.Minute
            : localEnd == date.AddDays(1).ToDateTime(TimeOnly.MinValue) ? DayWindow.EndOfDay
            : -1;
        var window = DayWindow.Of(field.OpeningHours.FirstOrDefault(h => h.DayOfWeek == (int)date.DayOfWeek));
        if (endMinute < 0 || window is not { } open || !open.Covers(localStart.Hour * 60 + localStart.Minute, endMinute))
        {
            throw Errors.OutsideOpeningHours();
        }

        var units = TimeUnits.Between(startAt, endAt).ToList();
        var quote = await QuoteAsync(field, venue, units);
        if (quote.UnpricedAt is { } unpriced) throw Errors.NoPriceRule(unpriced);

        var venueFields = await _db.Fields.AsNoTracking().Where(f => f.VenueId == venue.Id)
            .Select(f => new { f.Id, f.ParentFieldId }).ToListAsync();
        var fieldIds = FieldTree.SelfAndDescendants(field.Id, venueFields.Select(f => (f.Id, f.ParentFieldId)));

        return new BookingPlan(venue, field, fieldIds, units, quote);
    }

    // Whether any unit of the plan is taken (a lapsed hold isn't); exceptSlotId: a booking being
    // moved, whose own time is given back when it moves.
    public async Task<bool> IsTakenAsync(BookingPlan plan, DateTime now, Guid? exceptSlotId = null)
    {
        var start = plan.Units[0];
        var end = plan.Units[^1] + TimeUnits.Length;
        return await (
                from unit in _db.SlotUnits
                join slot in _db.Slots on unit.SlotId equals slot.Id
                where plan.FieldIds.Contains(unit.FieldId) && unit.UnitStart >= start && unit.UnitStart < end
                      && unit.SlotId != exceptSlotId
                select unit.SlotId)
            .AnyAsync();
    }

    public async Task<PriceQuote> QuoteAsync(Field field, Venue venue, IReadOnlyList<DateTime> unitsUtc)
    {
        var rules = await _db.PriceRules.AsNoTracking().Where(r => r.FieldId == field.Id && r.IsActive).ToListAsync();
        var holidays = await HolidaysAsync(venue.Id);
        var units = unitsUtc.Select(u => new LocalUnit(u, VenueClock.ToLocal(u, venue.TimeZone))).ToList();
        return PriceCalculator.Quote(units, rules, holidays);
    }

    public async Task<IReadOnlySet<DateOnly>> HolidaysAsync(Guid venueId) =>
        (await _db.Holidays.AsNoTracking().Where(h => h.VenueId == venueId).Select(h => h.HolidayDate).ToListAsync()).ToHashSet();

    // A time without "Z" or an offset is read as UTC, as the API says all times are.
    public static DateTime AsUtc(DateTime time) => time.Kind switch
    {
        DateTimeKind.Utc => time,
        DateTimeKind.Local => time.ToUniversalTime(),
        _ => DateTime.SpecifyKind(time, DateTimeKind.Utc)
    };
}
