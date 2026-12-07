namespace SportClub.Domain.Entities;

public enum PaymentMethod
{
    Cash
}

public enum PaymentStatus
{
    Succeeded,
    Refunded,
    PartiallyRefunded
}

public enum RefundReason
{
    Cancellation,
    Weather,
    Admin,
    Reschedule
}

public enum RefundStatus
{
    Pending,
    Succeeded,
    Failed
}

public static class PaymentProviders
{
    public const string Cash = "CASH";
}

public class Payment : IVersioned, ITimestamped
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string PaymentNo { get; set; } = "";
    public Guid BookingId { get; set; }
    public Guid PayerId { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public string Provider { get; set; } = PaymentProviders.Cash;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "THB";
    public PaymentStatus Status { get; set; } = PaymentStatus.Succeeded;
    public DateTime? PaidAt { get; set; }
    public Guid? ReceivedBy { get; set; }
    public uint Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class Refund : IVersioned, ITimestamped
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid PaymentId { get; set; }
    public decimal Amount { get; set; }
    public decimal RefundPercent { get; set; }
    public RefundReason Reason { get; set; }
    public RefundStatus Status { get; set; }
    public Guid? RequestedBy { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public uint Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
