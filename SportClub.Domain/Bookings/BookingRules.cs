using SportClub.Domain.Entities;
using System.Globalization;
using System.Security.Cryptography;

namespace SportClub.Domain.Bookings;

// The booking state machine (docs/ERD.md §3.4):
//   CONFIRMED -> COMPLETED | CANCELLED | NO_SHOW
//   NO_SHOW -> CONFIRMED (staff recorded it by mistake)
public static class BookingRules
{
    private static readonly Dictionary<BookingStatus, BookingStatus[]> Next = new()
    {
        [BookingStatus.Confirmed] = [BookingStatus.Completed, BookingStatus.Cancelled, BookingStatus.NoShow],
        [BookingStatus.NoShow] = [BookingStatus.Confirmed],
    };

    public static bool CanMove(BookingStatus from, BookingStatus to) =>
        Next.TryGetValue(from, out var allowed) && allowed.Contains(to);

    // Check-in opens this long before the start (docs/API.md §11 P3) and closes at the end.
    public static readonly TimeSpan CheckInOpensBefore = TimeSpan.FromMinutes(30);

    // The policy row with the most hours that are still left before the start (48 h → 100%,
    // 24 h → 50%, 0 h → 0%). Rain, a broken field or an admin's decision refund everything
    // (docs/ERD.md §5 E3). No row matches: nothing back.
    public static decimal RefundPercent(IEnumerable<CancellationPolicy> policies, double hoursBeforeStart, CancelReason reason)
    {
        if (reason != CancelReason.CustomerRequest) return 100m;
        return policies
            .Where(p => p.MinHoursBefore <= hoursBeforeStart)
            .OrderByDescending(p => p.MinHoursBefore)
            .Select(p => p.RefundPercent)
            .FirstOrDefault();
    }

    // The same policy row as the refund decides whether a customer may move the booking instead.
    // No row matches: no.
    public static bool CanReschedule(IEnumerable<CancellationPolicy> policies, double hoursBeforeStart) =>
        policies
            .Where(p => p.MinHoursBefore <= hoursBeforeStart)
            .OrderByDescending(p => p.MinHoursBefore)
            .Select(p => p.AllowReschedule)
            .FirstOrDefault();

    public static decimal RefundAmount(decimal paid, decimal percent) =>
        Math.Round(paid * percent / 100m, 2, MidpointRounding.AwayFromZero);

    // What cancelling gives back. A customer's own cancel counts no more than the price: what a move
    // to a cheaper time kept above it (A46) was that move's fee, not paid for the time. The venue's
    // reasons give back everything paid.
    public static decimal CancelRefund(decimal paid, decimal total, decimal percent, CancelReason reason) =>
        RefundAmount(reason == CancelReason.CustomerRequest ? Math.Min(paid, total) : paid, percent);

    // Moving to a time that costs less than was paid: the difference comes back as cancelling it
    // would, at the policy's percent (A46), not all of it.
    public static decimal RescheduleRefund(decimal paid, decimal newTotal, decimal percent) =>
        RefundAmount(Math.Max(0, paid - newTotal), percent);
}

public static class BookingCodes
{
    // Crockford's base32 without I, L, O, U: nothing a customer reads out on the phone is ambiguous.
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    // "BK261025-7K3QD": the local date it was made and five random characters. Random rather
    // than a running number, so two bookings made at the same moment never need the same one.
    public static string NewBookingNo(DateOnly localDate) => $"BK{localDate.ToString("yyMMdd", CultureInfo.InvariantCulture)}-{Random(5)}";

    // "PM261025-Q4ZK8", made the same way.
    public static string NewPaymentNo(DateOnly localDate) => $"PM{localDate.ToString("yyMMdd", CultureInfo.InvariantCulture)}-{Random(5)}";

    // What the QR holds: random, not the booking id, so a QR can't be made from a booking number.
    public static string NewCheckInCode() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));

    private static string Random(int length) =>
        string.Create(length, 0, (chars, _) =>
        {
            for (var i = 0; i < chars.Length; i++) chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        });
}
