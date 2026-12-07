using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Domain.Bookings;
using SportClub.Domain.Entities;
using SportClub.Domain.Pricing;
using SportClub.Domain.Scheduling;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

public class AvailabilityService : IAvailabilityService
{
    private readonly SportClubDbContext _db;
    private readonly BookingPlanner _planner;

    public AvailabilityService(SportClubDbContext db, BookingPlanner planner)
    {
        _db = db;
        _planner = planner;
    }

    // One day of every field, unit by unit (docs/API.md §4). Three queries whatever the number
    // of fields: the fields, the prices, and the units in use that day.
    public async Task<AvailabilityResponse> GetAsync(AvailabilityQuery query)
    {
        var now = DateTime.UtcNow;
        var date = query.Date!.Value;
        var venue = await _db.Venues.AsNoTracking().FirstOrDefaultAsync(v => v.Id == query.VenueId && v.IsActive)
            ?? throw CommonErrors.NotFound("Venue");

        var allFields = await _db.Fields.AsNoTracking().Include(f => f.OpeningHours)
            .Where(f => f.VenueId == venue.Id && f.IsActive)
            .OrderBy(f => f.SortOrder).ThenBy(f => f.Code)
            .ToListAsync();
        var tree = allFields.Select(f => (f.Id, f.ParentFieldId)).ToList();
        var shown = allFields.Where(f => query.FieldType is not { } type || f.FieldType == type).ToList();

        var fieldIds = allFields.Select(f => f.Id).ToList();
        var rules = await _db.PriceRules.AsNoTracking().Where(r => fieldIds.Contains(r.FieldId) && r.IsActive).ToListAsync();
        var holidays = await _planner.HolidaysAsync(venue.Id);
        var dayType = PriceCalculator.DayTypeOf(date, holidays);

        var (dayStart, dayEnd) = VenueClock.DayInUtc(date, venue.TimeZone);
        var used = await (
                from unit in _db.SlotUnits
                join slot in _db.Slots on unit.SlotId equals slot.Id
                where fieldIds.Contains(unit.FieldId) && unit.UnitStart >= dayStart && unit.UnitStart < dayEnd
                select new { unit.FieldId, unit.UnitStart, slot.UsageType, slot.Status })
            .AsNoTracking()
            .ToListAsync();
        var usedAt = used
            .ToLookup(u => (u.FieldId, u.UnitStart), u => StatusOf(u.UsageType));

        var fields = shown.Select(field =>
        {
            // A field is taken where it, or any field inside it, is taken (docs/ERD.md §2).
            var inside = FieldTree.SelfAndDescendants(field.Id, tree);
            var window = DayWindow.Of(field.OpeningHours.FirstOrDefault(h => h.DayOfWeek == (int)date.DayOfWeek));
            var fieldRules = rules.Where(r => r.FieldId == field.Id).ToList();

            var units = new List<UnitAvailability>();
            if (window is { } open)
            {
                for (var minute = open.Open; minute < open.Close; minute += TimeUnits.Minutes)
                {
                    var startAt = VenueClock.ToUtc(date.ToDateTime(TimeOnly.MinValue).AddMinutes(minute), venue.TimeZone);
                    var taken = inside.SelectMany(id => usedAt[(id, startAt)]).ToList();
                    var status = startAt <= now ? UnitStatus.Closed
                        : taken.Count == 0 ? UnitStatus.Available
                        : taken.Max();
                    var price = PriceCalculator.RuleFor(fieldRules, date, dayType, minute)?.PricePerHour;
                    units.Add(new UnitAvailability(startAt, status, price));
                }
            }
            return new FieldAvailability(field.Id, field.Code, field.Name, field.FieldType, field.ParentFieldId, units);
        }).ToList();

        return new AvailabilityResponse(date, TimeUnits.Minutes, fields);
    }

    public async Task<QuoteResponse> QuoteAsync(Guid fieldId, QuoteQuery query)
    {
        var now = DateTime.UtcNow;
        var plan = await _planner.PlanAsync(fieldId, query.StartAt!.Value, query.EndAt!.Value, now);

        var start = plan.Units[0];
        var end = plan.Units[^1] + TimeUnits.Length;
        var busy = await _planner.IsTakenAsync(plan, now);

        return new QuoteResponse(fieldId, start, end, !busy,
            plan.Quote.Lines.Select(ToResponse).ToList(), plan.Quote.Total);
    }

    private static UnitStatus StatusOf(UsageType usage) => usage switch
    {
        UsageType.EventBlock or UsageType.Maintenance => UnitStatus.Blocked,
        _ => UnitStatus.Booked
    };

    public static PriceLineResponse ToResponse(PriceLine l) => new(l.Description, l.StartAt, l.EndAt, l.UnitPrice, l.Amount);
}
