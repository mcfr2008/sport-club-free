using SportClub.Domain.Entities;

namespace SportClub.Domain.Payments;

public record RefundAllocation(Guid PaymentId, decimal Amount);

public static class PaymentRules
{
    public static bool CanPayCash(BookingStatus status) =>
        status is BookingStatus.Confirmed or BookingStatus.Completed;

    public static decimal Balance(decimal total, decimal paid) => Math.Max(0, total - paid);

    public static PaymentStatus StatusAfterRefunds(decimal amount, decimal refunded) =>
        refunded <= 0 ? PaymentStatus.Succeeded
        : refunded >= amount ? PaymentStatus.Refunded
        : PaymentStatus.PartiallyRefunded;

    public static RefundReason RefundReasonFor(CancelReason reason) => reason switch
    {
        CancelReason.CustomerRequest => RefundReason.Cancellation,
        CancelReason.Weather => RefundReason.Weather,
        CancelReason.Rescheduled => RefundReason.Reschedule,
        _ => RefundReason.Admin
    };

    public static IReadOnlyList<RefundAllocation> Allocate(decimal amount, IEnumerable<(Guid PaymentId, decimal Refundable)> newestFirst)
    {
        var allocations = new List<RefundAllocation>();
        foreach (var (paymentId, refundable) in newestFirst)
        {
            if (amount <= 0) break;
            var take = Math.Min(amount, refundable);
            if (take <= 0) continue;
            allocations.Add(new RefundAllocation(paymentId, take));
            amount -= take;
        }
        return allocations;
    }
}
