using System.ComponentModel.DataAnnotations;
using SportClub.Domain.Entities;

namespace SportClub.Api.Dtos;

public class CashPaymentRequest
{
    [Range(typeof(decimal), "0.01", "99999999.99")]
    public decimal Amount { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}

public class RefundRequest
{
    [Range(typeof(decimal), "0.01", "99999999.99")]
    public decimal Amount { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}

public record RefundResponse(
    Guid Id, Guid PaymentId, decimal Amount, decimal RefundPercent, RefundReason Reason, RefundStatus Status,
    DateTime? ProcessedAt, DateTime CreatedAt, uint Version,
    // The caller asked for this refund, so someone else has to confirm it (an owner excepted).
    bool RequestedByMe);

public record PaymentResponse(
    Guid Id, string PaymentNo, Guid BookingId, PaymentStatus Status, PaymentMethod Method, decimal Amount,
    string Currency, DateTime? PaidAt, Guid? ReceivedBy, IReadOnlyList<RefundResponse> Refunds,
    DateTime CreatedAt, uint Version);
