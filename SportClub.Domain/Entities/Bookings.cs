namespace SportClub.Domain.Entities;

public enum UsageType
{
    Booking,
    EventBlock,
    Maintenance
}

public enum SlotStatus
{
    Active,
    Released
}

public enum BookingStatus
{
    Confirmed,
    Completed,
    Cancelled,
    NoShow
}

public enum CancelReason
{
    CustomerRequest,
    Weather,
    FieldUnavailable,
    Admin,
    Rescheduled
}

public class Slot : IVersioned, ITimestamped
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid FieldId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public UsageType UsageType { get; set; }
    public int Priority { get; set; }
    public SlotStatus Status { get; set; }
    public string? Title { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? ReleasedAt { get; set; }
    public uint Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class SlotUnit
{
    public Guid FieldId { get; set; }
    public DateTime UnitStart { get; set; }
    public Guid SlotId { get; set; }
}

public class Booking : IVersioned, ITimestamped
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string BookingNo { get; set; } = "";
    public Guid VenueId { get; set; }
    public Guid FieldId { get; set; }
    public Guid SlotId { get; set; }
    public Guid CustomerId { get; set; }
    public BookingStatus Status { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string? CheckInCode { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public Guid? CheckedInBy { get; set; }
    public DateTime? CancelledAt { get; set; }
    public Guid? CancelledBy { get; set; }
    public CancelReason? CancelReason { get; set; }
    public Guid? RescheduledFromId { get; set; }
    public string? Note { get; set; }
    public uint Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<BookingPriceLine> Lines { get; set; } = [];
}

public class BookingPriceLine
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid BookingId { get; set; }
    public Guid? PriceRuleId { get; set; }
    public string Description { get; set; } = "";
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
}
