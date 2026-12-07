using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SportClub.Api.Controllers;

// docs/API.md §7. Staff read the calendar; admins close and reopen fields.
[ApiController]
[Route("api/v{version:apiVersion}")]
public class CalendarController : ControllerBase
{
    private readonly ICalendarService _calendar;

    public CalendarController(ICalendarService calendar)
    {
        _calendar = calendar;
    }

    [HttpGet("calendar")]
    [Authorize(Roles = Roles.AdminOrStaff)]
    public async Task<CalendarResponse> Get([FromQuery] CalendarQuery query) => await _calendar.GetAsync(query);

    // 200 with what it would hit on a dry run; 201 with the block once saved.
    [HttpPost("fields/{id:guid}/blocks")]
    [Authorize(Roles = Roles.Admin)]
    [Idempotent]
    public async Task<ActionResult<BlockResponse>> Block(Guid id, BlockRequest request)
    {
        var result = await _calendar.BlockAsync(id, request);
        return result.Block == null ? Ok(result) : StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpDelete("blocks/{slotId:guid}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Unblock(Guid slotId)
    {
        await _calendar.UnblockAsync(slotId);
        return NoContent();
    }
}
