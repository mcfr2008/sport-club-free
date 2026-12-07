using System.ComponentModel.DataAnnotations;
using SportClub.Domain.Entities;

namespace SportClub.Api.Dtos;

public enum UnitStatus
{
    Available,
    Booked,
    Blocked,
    Closed
}

public class AvailabilityQuery
{
    [Required]
    public Guid? VenueId { get; set; }

    [Required]
    public DateOnly? Date { get; set; }

    public FieldType? FieldType { get; set; }
}

public record UnitAvailability(DateTime StartAt, UnitStatus Status, decimal? PricePerHour);

public record FieldAvailability(
    Guid FieldId, string Code, string Name, FieldType FieldType, Guid? ParentFieldId, IReadOnlyList<UnitAvailability> Units);

public record AvailabilityResponse(DateOnly Date, int UnitMinutes, IReadOnlyList<FieldAvailability> Fields);

public class QuoteQuery
{
    [Required]
    public DateTime? StartAt { get; set; }

    [Required]
    public DateTime? EndAt { get; set; }
}

public record PriceLineResponse(string Description, DateTime StartAt, DateTime EndAt, decimal UnitPrice, decimal Amount);

public record QuoteResponse(
    Guid FieldId, DateTime StartAt, DateTime EndAt, bool Available,
    IReadOnlyList<PriceLineResponse> Lines, decimal TotalAmount);

public class CreateBookingRequest
{
    [Required]
    public Guid? FieldId { get; set; }

    [Required]
    public DateTime? StartAt { get; set; }

    [Required]
    public DateTime? EndAt { get; set; }

    public Guid? CustomerId { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}

public class BookingQuery : PagedQuery
{
    public BookingStatus? Status { get; set; }
    public Guid? FieldId { get; set; }
    public Guid? VenueId { get; set; }
    public Guid? CustomerId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}

public record FieldSummary(Guid Id, string Code, string Name, Guid VenueId);

public record CustomerSummary(Guid Id, string DisplayName, string? Phone);

public record BookingResponse(
    Guid Id, string BookingNo, BookingStatus Status, FieldSummary Field, CustomerSummary Customer,
    DateTime StartAt, DateTime EndAt, decimal TotalAmount, decimal PaidAmount, DateTime? CheckedInAt, DateTime? CancelledAt, CancelReason? CancelReason,
    string? Note, Guid? RescheduledFromId, IReadOnlyList<PriceLineResponse> Lines, DateTime CreatedAt, uint Version);

public record BookingListItem(
    Guid Id, string BookingNo, BookingStatus Status, FieldSummary Field, string CustomerName,
    DateTime StartAt, DateTime EndAt, decimal TotalAmount, decimal PaidAmount, CancelReason? CancelReason, uint Version);

public class CancelBookingRequest
{
    public CancelReason Reason { get; set; } = CancelReason.CustomerRequest;

    [StringLength(500)]
    public string? Note { get; set; }
}

public record CancelPreviewResponse(double HoursBeforeStart, decimal RefundPercent, decimal PaidAmount, decimal RefundAmount, bool Allowed);

public record CancelBookingResponse(BookingResponse Booking, decimal RefundPercent, decimal RefundAmount);

public class RescheduleRequest
{
    [Required]
    public Guid? FieldId { get; set; }

    [Required]
    public DateTime? StartAt { get; set; }

    [Required]
    public DateTime? EndAt { get; set; }
}

public class ReschedulePreviewQuery
{
    public Guid? FieldId { get; set; }
    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }
}

public record ReschedulePreviewResponse(bool Allowed, decimal PaidAmount, RescheduleQuoteResponse? Quote);

public record RescheduleQuoteResponse(
    Guid FieldId, DateTime StartAt, DateTime EndAt, bool Available,
    IReadOnlyList<PriceLineResponse> Lines, decimal TotalAmount, decimal RefundAmount,
    decimal OutstandingAmount, decimal ShortAmount);

public record RescheduleResponse(BookingResponse Booking, decimal RefundAmount, decimal OutstandingAmount);

public class CheckInRequest
{
    [Required, StringLength(64, MinimumLength = 1)]
    public string CheckInCode { get; set; } = "";
}

public record CheckInResponse(Guid BookingId, string BookingNo, BookingStatus Status, decimal OutstandingAmount);

public record CheckInQrResponse(Guid BookingId, string BookingNo, string CheckInCode);
