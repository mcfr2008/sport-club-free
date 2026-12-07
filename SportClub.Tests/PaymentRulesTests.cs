using SportClub.Domain.Entities;
using SportClub.Domain.Payments;

namespace SportClub.Tests;

public class PaymentRulesTests
{
    [Theory]
    [InlineData(BookingStatus.Confirmed, true)]
    [InlineData(BookingStatus.Completed, true)]
    [InlineData(BookingStatus.Cancelled, false)]
    [InlineData(BookingStatus.NoShow, false)]
    public void Cash_is_recorded_only_for_active_bookings(BookingStatus status, bool cash)
    {
        Assert.Equal(cash, PaymentRules.CanPayCash(status));
    }

    [Fact]
    public void Outstanding_balance_never_goes_below_zero()
    {
        Assert.Equal(1050m, PaymentRules.Balance(1500, 450));
        Assert.Equal(0m, PaymentRules.Balance(1500, 1500));
    }

    [Theory]
    [InlineData(0, PaymentStatus.Succeeded)]
    [InlineData(225, PaymentStatus.PartiallyRefunded)]
    [InlineData(450, PaymentStatus.Refunded)]
    public void Payment_status_after_refunds(decimal refunded, PaymentStatus expected) =>
        Assert.Equal(expected, PaymentRules.StatusAfterRefunds(450, refunded));

    [Theory]
    [InlineData(CancelReason.CustomerRequest, RefundReason.Cancellation)]
    [InlineData(CancelReason.Weather, RefundReason.Weather)]
    [InlineData(CancelReason.FieldUnavailable, RefundReason.Admin)]
    [InlineData(CancelReason.Admin, RefundReason.Admin)]
    [InlineData(CancelReason.Rescheduled, RefundReason.Reschedule)]
    public void Refund_reason_follows_the_cancellation(CancelReason reason, RefundReason expected) =>
        Assert.Equal(expected, PaymentRules.RefundReasonFor(reason));

    [Fact]
    public void A_refund_takes_from_the_newest_payment_first_and_never_more_than_is_left()
    {
        Guid cash = Guid.CreateVersion7(), previous = Guid.CreateVersion7(), spent = Guid.CreateVersion7();

        var allocations = PaymentRules.Allocate(600, [(previous, 450), (spent, 0), (cash, 1050)]);

        Assert.Equal([new RefundAllocation(previous, 450), new RefundAllocation(cash, 150)], allocations);
    }

    [Fact]
    public void A_refund_bigger_than_the_payments_takes_what_there_is() =>
        Assert.Equal([new RefundAllocation(Guid.Empty, 100)], PaymentRules.Allocate(500, [(Guid.Empty, 100)]));
}
