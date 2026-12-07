using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SportClub.Api.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}")]
public class PaymentsController(IPaymentService payments) : ControllerBase
{
    [HttpPost("bookings/{id:guid}/payments/cash")]
    [Authorize(Roles = Roles.AdminOrStaff)]
    [Idempotent]
    public async Task<ActionResult<PaymentResponse>> PayCash(Guid id, CashPaymentRequest request)
    {
        var payment = await payments.PayCashAsync(id, request);
        Response.Headers.ETag = RowVersion.ETag(payment.Version);
        return Created($"/api/v1/payments/{payment.Id}", payment);
    }

    [HttpGet("bookings/{id:guid}/payments")]
    public async Task<IReadOnlyList<PaymentResponse>> ListForBooking(Guid id) =>
        await payments.ListForBookingAsync(id);

    [HttpGet("payments/{id:guid}")]
    public async Task<PaymentResponse> Get(Guid id)
    {
        var payment = await payments.GetAsync(id);
        Response.Headers.ETag = RowVersion.ETag(payment.Version);
        return payment;
    }

    [HttpPost("payments/{id:guid}/refunds")]
    [Authorize(Roles = Roles.Admin)]
    [Idempotent]
    public async Task<ActionResult<RefundResponse>> Refund(Guid id, RefundRequest request)
    {
        var refund = await payments.RefundAsync(id, request);
        Response.Headers.ETag = RowVersion.ETag(refund.Version);
        return StatusCode(StatusCodes.Status201Created, refund);
    }

    [HttpPost("refunds/{id:guid}/complete")]
    [Authorize(Roles = Roles.AdminOrStaff)]
    public async Task<RefundResponse> CompleteCashRefund(Guid id, [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var refund = await payments.CompleteCashRefundAsync(id, RowVersion.Require(ifMatch));
        Response.Headers.ETag = RowVersion.ETag(refund.Version);
        return refund;
    }
}
