using SportClub.Api.Auth;
using SportClub.Domain.Bookings;
using SportClub.Domain.Entities;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

// Puts a confirmed booking into the database.
public class BookingFactory
{
    private readonly SportClubDbContext _db;
    private readonly CurrentUser _caller;

    public BookingFactory(SportClubDbContext db, CurrentUser caller)
    {
        _db = db;
        _caller = caller;
    }

    // The primary key of slot_units refuses the time if someone else has it.
    public Booking AddBooking(BookingPlan plan, Guid customerId, string? note)
    {
        var now = DateTime.UtcNow;
        var startAt = plan.Units[0];
        var endAt = plan.Units[^1] + Domain.Scheduling.TimeUnits.Length;
        var slot = new Slot
        {
            FieldId = plan.Field.Id,
            StartAt = startAt,
            EndAt = endAt,
            UsageType = UsageType.Booking,
            Status = SlotStatus.Active,
            CreatedBy = _caller.IdOrNull
        };
        var booking = new Booking
        {
            BookingNo = BookingCodes.NewBookingNo(VenueClock.Today(now, plan.Venue.TimeZone)),
            VenueId = plan.Venue.Id,
            FieldId = plan.Field.Id,
            SlotId = slot.Id,
            CustomerId = customerId,
            Status = BookingStatus.Confirmed,
            StartAt = startAt,
            EndAt = endAt,
            TotalAmount = plan.Quote.Total,
            CheckInCode = BookingCodes.NewCheckInCode(),
            Note = note
        };
        booking.Lines = plan.Quote.Lines.Select(l => new BookingPriceLine
        {
            BookingId = booking.Id,
            PriceRuleId = l.PriceRuleId,
            Description = l.Description,
            StartAt = l.StartAt,
            EndAt = l.EndAt,
            UnitPrice = l.UnitPrice,
            Amount = l.Amount
        }).ToList();

        _db.Slots.Add(slot);
        _db.SlotUnits.AddRange(plan.FieldIds.SelectMany(fieldId =>
            plan.Units.Select(unit => new SlotUnit { FieldId = fieldId, UnitStart = unit, SlotId = slot.Id })));
        _db.Bookings.Add(booking);
        return booking;
    }

    // A customer cancels their own booking before it starts, under the policy. Staff can cancel
    // until it ends, and for weather, a broken field or by decision refund everything.
}
