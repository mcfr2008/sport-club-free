using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Domain.Uploads;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SportClub.Api.Controllers;

// docs/API.md §3: venues, their holidays and cancellation policy.
[ApiController]
[Route("api/v{version:apiVersion}")]
[Authorize(Roles = Roles.Admin)]
public class VenuesController : ControllerBase
{
    private readonly IVenueService _venues;

    public VenuesController(IVenueService venues)
    {
        _venues = venues;
    }

    [HttpGet("venues")]
    [AllowAnonymous]
    public async Task<IReadOnlyList<VenueResponse>> List([FromQuery] bool includeClosed = false) => await _venues.ListAsync(includeClosed);

    [HttpGet("venues/{id:guid}")]
    [AllowAnonymous]
    public async Task<VenueResponse> Get(Guid id) => WithETag(await _venues.GetAsync(id));

    [HttpPost("venues")]
    [Authorize(Roles = Roles.Owner)]
    [Idempotent]
    public async Task<ActionResult<VenueResponse>> Create(CreateVenueRequest request)
    {
        var venue = WithETag(await _venues.CreateAsync(request));
        return Created($"/api/v1/venues/{venue.Id}", venue);
    }

    [HttpPut("venues/{id:guid}")]
    public async Task<VenueResponse> Update(Guid id, UpdateVenueRequest request, [FromHeader(Name = "If-Match")] string? ifMatch) =>
        WithETag(await _venues.UpdateAsync(id, request, RowVersion.Require(ifMatch)));

    // multipart/form-data with the image in "file" (A52); the form around it adds a little.
    [HttpPut("venues/{id:guid}/logo")]
    [RequestSizeLimit(LogoRules.MaxBytes * 2L)]
    [RequestFormLimits(MultipartBodyLengthLimit = LogoRules.MaxBytes * 2L)]
    public async Task<VenueResponse> SetLogo(Guid id, IFormFile? file, [FromHeader(Name = "If-Match")] string? ifMatch) =>
        WithETag(await _venues.SetLogoAsync(id, file, RowVersion.Require(ifMatch)));

    [HttpDelete("venues/{id:guid}/logo")]
    public async Task<VenueResponse> RemoveLogo(Guid id, [FromHeader(Name = "If-Match")] string? ifMatch) =>
        WithETag(await _venues.RemoveLogoAsync(id, RowVersion.Require(ifMatch)));

    // The back office's own logo and favicon (A54), as the public web's above.
    [HttpPut("venues/{id:guid}/admin-logo")]
    [RequestSizeLimit(LogoRules.MaxBytes * 2L)]
    [RequestFormLimits(MultipartBodyLengthLimit = LogoRules.MaxBytes * 2L)]
    public async Task<VenueResponse> SetAdminLogo(Guid id, IFormFile? file, [FromHeader(Name = "If-Match")] string? ifMatch) =>
        WithETag(await _venues.SetLogoAsync(id, file, RowVersion.Require(ifMatch), admin: true));

    [HttpDelete("venues/{id:guid}/admin-logo")]
    public async Task<VenueResponse> RemoveAdminLogo(Guid id, [FromHeader(Name = "If-Match")] string? ifMatch) =>
        WithETag(await _venues.RemoveLogoAsync(id, RowVersion.Require(ifMatch), admin: true));

    // Closing a branch and opening it again (A68): the owner's.
    [HttpPost("venues/{id:guid}/deactivate")]
    [Authorize(Roles = Roles.Owner)]
    public async Task<VenueResponse> Deactivate(Guid id, [FromHeader(Name = "If-Match")] string? ifMatch) =>
        WithETag(await _venues.SetOpenAsync(id, false, RowVersion.Require(ifMatch)));

    [HttpPost("venues/{id:guid}/activate")]
    [Authorize(Roles = Roles.Owner)]
    public async Task<VenueResponse> Activate(Guid id, [FromHeader(Name = "If-Match")] string? ifMatch) =>
        WithETag(await _venues.SetOpenAsync(id, true, RowVersion.Require(ifMatch)));

    [HttpGet("venues/{id:guid}/holidays")]
    public async Task<IReadOnlyList<HolidayResponse>> ListHolidays(Guid id, [FromQuery] int? year) => await _venues.ListHolidaysAsync(id, year);

    [HttpPost("venues/{id:guid}/holidays")]
    public async Task<ActionResult<HolidayResponse>> AddHoliday(Guid id, HolidayRequest request)
    {
        var holiday = await _venues.AddHolidayAsync(id, request);
        return Created($"/api/v1/venues/{id}/holidays", holiday);
    }

    [HttpDelete("holidays/{id:guid}")]
    public async Task<IActionResult> DeleteHoliday(Guid id)
    {
        await _venues.DeleteHolidayAsync(id);
        return NoContent();
    }

    [HttpGet("venues/{id:guid}/cancellation-policies")]
    [AllowAnonymous] // customers read it before booking
    public async Task<CancellationPoliciesResponse> GetCancellationPolicies(Guid id) => await _venues.GetCancellationPoliciesAsync(id);

    // If-Match is the venue's version (the policy is part of the venue).
    [HttpPut("venues/{id:guid}/cancellation-policies")]
    public async Task<CancellationPoliciesResponse> SetCancellationPolicies(Guid id, CancellationPoliciesRequest request,
        [FromHeader(Name = "If-Match")] string? ifMatch) =>
        await _venues.SetCancellationPoliciesAsync(id, request, RowVersion.Require(ifMatch));

    private VenueResponse WithETag(VenueResponse venue)
    {
        Response.Headers.ETag = RowVersion.ETag(venue.Version);
        return venue;
    }
}
