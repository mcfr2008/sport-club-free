using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SportClub.Api.Controllers;

// docs/API.md §5. Customers see and change only their own bookings; staff all of them.
[ApiController]
[Route("api/v{version:apiVersion}")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookings;

    public BookingsController(IBookingService bookings)
    {
        _bookings = bookings;
    }

    [HttpPost("bookings")]
    [Idempotent]
    public async Task<ActionResult<BookingResponse>> Create(CreateBookingRequest request)
    {
        var booking = WithETag(await _bookings.CreateAsync(request));
        return Created($"/api/v1/bookings/{booking.Id}", booking);
    }

    [HttpGet("bookings")]
    public async Task<PagedResult<BookingListItem>> List([FromQuery] BookingQuery query) => await _bookings.ListAsync(query);

    [HttpGet("bookings/{id:guid}")]
    public async Task<BookingResponse> Get(Guid id) => WithETag(await _bookings.GetAsync(id));

    [HttpGet("bookings/by-no/{bookingNo}")]
    [Authorize(Roles = Roles.AdminOrStaff)]
    public async Task<BookingResponse> GetByNo(string bookingNo) => WithETag(await _bookings.GetByNoAsync(bookingNo));

    [HttpGet("bookings/{id:guid}/cancel-preview")]
    public async Task<CancelPreviewResponse> CancelPreview(Guid id, [FromQuery] CancelReason reason = CancelReason.CustomerRequest) =>
        await _bookings.CancelPreviewAsync(id, reason);

    [HttpPost("bookings/{id:guid}/cancel")]
    public async Task<CancelBookingResponse> Cancel(Guid id, CancelBookingRequest request, [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var result = await _bookings.CancelAsync(id, request, RowVersion.Require(ifMatch));
        Response.Headers.ETag = RowVersion.ETag(result.Booking.Version);
        return result;
    }

    [HttpGet("bookings/{id:guid}/reschedule-preview")]
    public async Task<ReschedulePreviewResponse> ReschedulePreview(Guid id, [FromQuery] ReschedulePreviewQuery query) =>
        await _bookings.ReschedulePreviewAsync(id, query);

    [HttpPost("bookings/{id:guid}/reschedule")]
    [Idempotent]
    public async Task<ActionResult<RescheduleResponse>> Reschedule(Guid id, RescheduleRequest request,
        [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var result = await _bookings.RescheduleAsync(id, request, RowVersion.Require(ifMatch));
        Response.Headers.ETag = RowVersion.ETag(result.Booking.Version);
        return Created($"/api/v1/bookings/{result.Booking.Id}", result);
    }

    [HttpGet("bookings/{id:guid}/check-in-qr")]
    public async Task<CheckInQrResponse> CheckInQr(Guid id) => await _bookings.GetCheckInQrAsync(id);

    [HttpPost("bookings/{id:guid}/no-show")]
    [Authorize(Roles = Roles.AdminOrStaff)]
    public async Task<BookingResponse> NoShow(Guid id, [FromHeader(Name = "If-Match")] string? ifMatch) =>
        WithETag(await _bookings.MarkNoShowAsync(id, RowVersion.Require(ifMatch)));

    // Recorded by mistake: back to CONFIRMED.
    [HttpPost("bookings/{id:guid}/undo-no-show")]
    [Authorize(Roles = Roles.AdminOrStaff)]
    public async Task<BookingResponse> UndoNoShow(Guid id, [FromHeader(Name = "If-Match")] string? ifMatch) =>
        WithETag(await _bookings.UndoNoShowAsync(id, RowVersion.Require(ifMatch)));

    // The code is the proof; staff scan it at the counter.
    [HttpPost("check-ins")]
    [Authorize(Roles = Roles.AdminOrStaff)]
    public async Task<CheckInResponse> CheckIn(CheckInRequest request) => await _bookings.CheckInAsync(request);

    private BookingResponse WithETag(BookingResponse booking)
    {
        Response.Headers.ETag = RowVersion.ETag(booking.Version);
        return booking;
    }
}
