using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Domain.Entities;
using SportClub.Domain.Bookings;
using SportClub.Domain.Payments;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

public class PaymentService(
    SportClubDbContext db,
    CurrentUser caller,
    AuditWriter audit,
    VenueAccess access) : IPaymentService
{
    public async Task<PaymentResponse> PayCashAsync(Guid bookingId, CashPaymentRequest request)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId)
            ?? throw CommonErrors.NotFound("Booking");
        await access.EnsureStaffAtAsync(booking.VenueId);
        if (!PaymentRules.CanPayCash(booking.Status))
            throw Errors.PaymentNotAccepted(booking.Status, PaymentMethod.Cash);

        var balance = PaymentRules.Balance(booking.TotalAmount, booking.PaidAmount);
        if (balance == 0) throw Errors.NothingToPay();
        if (request.Amount > balance) throw Errors.AmountExceedsBalance(balance);

        var now = DateTime.UtcNow;
        var timeZone = await db.Venues.Where(v => v.Id == booking.VenueId).Select(v => v.TimeZone).FirstAsync();
        var payment = new Payment
        {
            PaymentNo = BookingCodes.NewPaymentNo(VenueClock.Today(now, timeZone)),
            BookingId = booking.Id,
            PayerId = booking.CustomerId,
            Amount = request.Amount,
            PaidAt = now,
            ReceivedBy = caller.Id
        };

        await using var transaction = await db.Database.BeginTransactionAsync();
        db.Payments.Add(payment);
        booking.PaidAmount += payment.Amount;
        audit.Record(payment, payment.Id, AuditAction.Created, request.Note?.Trim());
        audit.Record(booking, booking.Id, AuditAction.Updated);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return await GetAsync(payment.Id);
    }

    public async Task<PaymentResponse> GetAsync(Guid id)
    {
        var payment = await db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id)
            ?? throw CommonErrors.NotFound("Payment");
        await EnsureVisibleAsync(payment);
        return await ToResponseAsync(payment);
    }

    public async Task<IReadOnlyList<PaymentResponse>> ListForBookingAsync(Guid bookingId)
    {
        var booking = await db.Bookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookingId)
            ?? throw CommonErrors.NotFound("Booking");
        if (booking.CustomerId != caller.Id && !await access.IsStaffAtAsync(booking.VenueId))
            throw CommonErrors.NotFound("Booking");
        var payments = await db.Payments.AsNoTracking().Where(p => p.BookingId == bookingId)
            .OrderBy(p => p.CreatedAt).ToListAsync();
        return await ToResponsesAsync(payments);
    }

    public async Task<RefundResponse> RefundAsync(Guid paymentId, RefundRequest request)
    {
        var payment = await db.Payments.FirstOrDefaultAsync(p => p.Id == paymentId)
            ?? throw CommonErrors.NotFound("Payment");
        var booking = await db.Bookings.FirstAsync(b => b.Id == payment.BookingId);
        await access.EnsureStaffAtAsync(booking.VenueId);
        if (payment.Status is not (PaymentStatus.Succeeded or PaymentStatus.PartiallyRefunded))
            throw Errors.PaymentNotRefundable(payment.Status);

        var alreadyRefunded = await db.Refunds
            .Where(r => r.PaymentId == payment.Id && r.Status != RefundStatus.Failed)
            .SumAsync(r => r.Amount);
        var refundable = payment.Amount - alreadyRefunded;
        if (request.Amount > refundable) throw Errors.RefundExceedsPayment(refundable);

        var refund = new Refund
        {
            PaymentId = payment.Id,
            Amount = request.Amount,
            RefundPercent = Math.Round(request.Amount / payment.Amount * 100m, 2, MidpointRounding.AwayFromZero),
            Reason = RefundReason.Admin,
            Status = RefundStatus.Pending,
            RequestedBy = caller.Id
        };
        await using var transaction = await db.Database.BeginTransactionAsync();
        booking.PaidAmount -= refund.Amount;
        db.Refunds.Add(refund);
        audit.Record(refund, refund.Id, AuditAction.Created, request.Note?.Trim());
        audit.Record(booking, booking.Id, AuditAction.Updated);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ToResponse(refund);
    }

    public async Task<RefundResponse> CompleteCashRefundAsync(Guid refundId, uint expectedVersion)
    {
        var refund = await db.Refunds.FirstOrDefaultAsync(r => r.Id == refundId)
            ?? throw CommonErrors.NotFound("Refund");
        RowVersion.Ensure(refund.Version, expectedVersion);
        var payment = await db.Payments.FirstAsync(p => p.Id == refund.PaymentId);
        var booking = await db.Bookings.FirstAsync(b => b.Id == payment.BookingId);
        await access.EnsureStaffAtAsync(booking.VenueId);
        if (refund.Status != RefundStatus.Pending) throw Errors.RefundNotCompletable();
        // Two people for money out of the till: cash taken, a cancel and "paid back" by one pair of
        // hands would leave nothing to check. An owner answers to no one, so may do both.
        if (refund.RequestedBy == caller.Id && !caller.IsOwner) throw Errors.RefundSelfCompletion();

        var now = DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync();
        refund.Status = RefundStatus.Succeeded;
        refund.ProcessedAt = now;
        var refunded = await db.Refunds
            .Where(r => r.PaymentId == payment.Id && r.Status == RefundStatus.Succeeded && r.Id != refund.Id)
            .SumAsync(r => r.Amount);
        payment.Status = PaymentRules.StatusAfterRefunds(payment.Amount, refunded + refund.Amount);
        audit.Record(refund, refund.Id, AuditAction.StatusChanged);
        audit.Record(payment, payment.Id, AuditAction.StatusChanged);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return ToResponse(refund);
    }

    private async Task EnsureVisibleAsync(Payment payment)
    {
        var booking = await db.Bookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == payment.BookingId);
        if (booking == null || booking.CustomerId != caller.Id && !await access.IsStaffAtAsync(booking.VenueId))
            throw CommonErrors.NotFound("Payment");
    }

    private async Task<IReadOnlyList<PaymentResponse>> ToResponsesAsync(IReadOnlyList<Payment> payments)
    {
        var ids = payments.Select(p => p.Id).ToList();
        var refunds = await db.Refunds.AsNoTracking().Where(r => ids.Contains(r.PaymentId))
            .OrderBy(r => r.CreatedAt).ToListAsync();
        return payments.Select(p => ToResponse(p, refunds.Where(r => r.PaymentId == p.Id).ToList())).ToList();
    }

    private async Task<PaymentResponse> ToResponseAsync(Payment payment) =>
        ToResponse(payment, await db.Refunds.AsNoTracking().Where(r => r.PaymentId == payment.Id)
            .OrderBy(r => r.CreatedAt).ToListAsync());

    private PaymentResponse ToResponse(Payment p, IReadOnlyList<Refund> refunds) =>
        new(p.Id, p.PaymentNo, p.BookingId, p.Status, p.Method, p.Amount, p.Currency, p.PaidAt, p.ReceivedBy,
            refunds.Select(ToResponse).ToList(), p.CreatedAt, p.Version);

    private RefundResponse ToResponse(Refund r) =>
        new(r.Id, r.PaymentId, r.Amount, r.RefundPercent, r.Reason, r.Status, r.ProcessedAt, r.CreatedAt, r.Version, r.RequestedBy == caller.Id);
}
