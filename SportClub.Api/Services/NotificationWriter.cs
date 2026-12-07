using System.Text.Json;
using SportClub.Domain.Entities;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

// Messages go into the outbox (notifications) in the same transaction as what they are about;
// nothing is sent yet (docs/SPEC.md §12 A10). The channel is PUSH until LINE / SMS are chosen.
public class NotificationWriter
{
    // docs/API.md §11 P4
    public static readonly TimeSpan ReminderBefore = TimeSpan.FromHours(2);

    private readonly SportClubDbContext _db;

    public NotificationWriter(SportClubDbContext db)
    {
        _db = db;
    }

    public void Enqueue(Guid userId, string template, object payload, DateTime scheduledAt, string dedupeKey) =>
        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            Channel = NotificationChannel.Push,
            Template = template,
            Payload = JsonSerializer.Serialize(payload, JsonSerializerOptions.Web),
            ScheduledAt = scheduledAt,
            Status = NotificationStatus.Pending,
            DedupeKey = dedupeKey
        });

    public void BookingConfirmed(Booking booking, DateTime now)
    {
        Enqueue(booking.CustomerId, "BOOKING_CONFIRMED", Payload(booking), now, $"confirmed:{booking.Id}");
        Remind(booking, now);
    }

    public async Task BookingCancelledAsync(Booking booking, DateTime now)
    {
        await CancelReminderAsync(booking.Id, now);
        Enqueue(booking.CustomerId, "BOOKING_CANCELLED", new { booking.Id, booking.BookingNo, booking.StartAt },
            now, $"cancelled:{booking.Id}");
    }

    // One message about the move, instead of "cancelled" and "confirmed".
    public async Task BookingRescheduledAsync(Booking from, Booking to, DateTime now)
    {
        await CancelReminderAsync(from.Id, now);
        Enqueue(to.CustomerId, "BOOKING_RESCHEDULED", new { to.Id, to.BookingNo, to.StartAt, to.EndAt, FromBookingNo = from.BookingNo },
            now, $"rescheduled:{to.Id}");
        Remind(to, now);
    }

    public void Remind(Booking booking, DateTime now)
    {
        var remindAt = booking.StartAt - ReminderBefore;
        if (remindAt > now) Enqueue(booking.CustomerId, "BOOKING_REMINDER", Payload(booking), remindAt, ReminderKey(booking.Id));
    }

    private Task CancelReminderAsync(Guid bookingId, DateTime now) =>
        _db.Notifications
            .Where(n => n.DedupeKey == ReminderKey(bookingId) && n.Status == NotificationStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.Status, NotificationStatus.Cancelled).SetProperty(n => n.UpdatedAt, now));

    private static object Payload(Booking booking) => new { booking.Id, booking.BookingNo, booking.StartAt, booking.EndAt };

    private static string ReminderKey(Guid bookingId) => $"reminder:{bookingId}";
}
