using SportClub.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SportClub.Api.Controllers;

// docs/API.md §4: open to everyone, so a customer can look before signing up.
[ApiController]
[Route("api/v{version:apiVersion}")]
[AllowAnonymous]
public class AvailabilityController : ControllerBase
{
    private readonly IAvailabilityService _availability;

    public AvailabilityController(IAvailabilityService availability)
    {
        _availability = availability;
    }

    [HttpGet("availability")]
    public async Task<AvailabilityResponse> Get([FromQuery] AvailabilityQuery query) => await _availability.GetAsync(query);

    [HttpGet("fields/{id:guid}/quote")]
    public async Task<QuoteResponse> Quote(Guid id, [FromQuery] QuoteQuery query) => await _availability.QuoteAsync(id, query);
}
