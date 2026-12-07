using SportClub.Domain.Entities;
using SportClub.Domain.Payments;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

public class PaymentLedger(SportClubDbContext db)
{
    public async Task<IReadOnlyList<Guid>> QueueRefundsAsync(
        Booking booking, decimal amount, decimal percent, RefundReason reason, Guid? requestedBy)
    {
        if (amount <= 0) return [];

        var payments = await db.Payments
            .Where(p => p.BookingId == booking.Id
                && (p.Status == PaymentStatus.Succeeded || p.Status == PaymentStatus.PartiallyRefunded))
            .OrderByDescending(p => p.PaidAt)
            .ToListAsync();
        var paymentIds = payments.Select(p => p.Id).ToList();
        var refunded = await db.Refunds
            .Where(r => paymentIds.Contains(r.PaymentId) && r.Status != RefundStatus.Failed)
            .GroupBy(r => r.PaymentId)
            .Select(g => new { PaymentId = g.Key, Amount = g.Sum(r => r.Amount) })
            .ToDictionaryAsync(r => r.PaymentId, r => r.Amount);
        var allocations = PaymentRules.Allocate(amount,
            payments.Select(p => (p.Id, p.Amount - refunded.GetValueOrDefault(p.Id))));

        var refundIds = new List<Guid>(allocations.Count);
        foreach (var allocation in allocations)
        {
            var refund = new Refund
            {
                PaymentId = allocation.PaymentId,
                Amount = allocation.Amount,
                RefundPercent = percent,
                Reason = reason,
                Status = RefundStatus.Pending,
                RequestedBy = requestedBy
            };
            db.Refunds.Add(refund);
            refundIds.Add(refund.Id);
            booking.PaidAmount -= allocation.Amount;
        }

        return refundIds;
    }
}
