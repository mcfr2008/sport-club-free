using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SportClub.Api.Controllers;

// docs/API.md §3: fields, opening hours and prices.
[ApiController]
[Route("api/v{version:apiVersion}")]
[Authorize(Roles = Roles.Admin)]
public class FieldsController : ControllerBase
{
    private readonly IFieldService _fields;

    public FieldsController(IFieldService fields)
    {
        _fields = fields;
    }

    [HttpGet("fields")]
    [AllowAnonymous]
    public async Task<IReadOnlyList<FieldResponse>> List([FromQuery] FieldQuery query) => await _fields.ListAsync(query);

    [HttpGet("fields/{id:guid}")]
    [AllowAnonymous]
    public async Task<FieldResponse> Get(Guid id) => WithETag(await _fields.GetAsync(id));

    [HttpPost("fields")]
    [Idempotent]
    public async Task<ActionResult<FieldResponse>> Create(FieldRequest request)
    {
        var field = WithETag(await _fields.CreateAsync(request));
        return Created($"/api/v1/fields/{field.Id}", field);
    }

    [HttpPut("fields/{id:guid}")]
    public async Task<FieldResponse> Update(Guid id, FieldRequest request, [FromHeader(Name = "If-Match")] string? ifMatch) =>
        WithETag(await _fields.UpdateAsync(id, request, RowVersion.Require(ifMatch)));

    // Deactivates; refused while the field has bookings ahead (409 FIELD_HAS_FUTURE_BOOKINGS).
    [HttpDelete("fields/{id:guid}")]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        await _fields.DeactivateAsync(id);
        return NoContent();
    }

    [HttpPut("fields/{id:guid}/opening-hours")]
    public async Task<FieldResponse> SetOpeningHours(Guid id, OpeningHoursRequest request, [FromHeader(Name = "If-Match")] string? ifMatch) =>
        WithETag(await _fields.SetOpeningHoursAsync(id, request, RowVersion.Require(ifMatch)));

    [HttpGet("fields/{id:guid}/price-rules")]
    public async Task<IReadOnlyList<PriceRuleResponse>> ListPriceRules(Guid id, [FromQuery] bool includeInactive = false) =>
        await _fields.ListPriceRulesAsync(id, includeInactive);

    [HttpPost("fields/{id:guid}/price-rules")]
    [Idempotent]
    public async Task<ActionResult<PriceRuleResponse>> AddPriceRule(Guid id, PriceRuleRequest request)
    {
        var rule = await _fields.AddPriceRuleAsync(id, request);
        Response.Headers.ETag = RowVersion.ETag(rule.Version);
        return Created($"/api/v1/fields/{id}/price-rules", rule);
    }

    [HttpPut("price-rules/{id:guid}")]
    public async Task<PriceRuleResponse> UpdatePriceRule(Guid id, UpdatePriceRuleRequest request, [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var rule = await _fields.UpdatePriceRuleAsync(id, request, RowVersion.Require(ifMatch));
        Response.Headers.ETag = RowVersion.ETag(rule.Version);
        return rule;
    }

    [HttpDelete("price-rules/{id:guid}")]
    public async Task<IActionResult> DeactivatePriceRule(Guid id, [FromQuery] string? reason)
    {
        await _fields.DeactivatePriceRuleAsync(id, reason);
        return NoContent();
    }

    private FieldResponse WithETag(FieldResponse field)
    {
        Response.Headers.ETag = RowVersion.ETag(field.Version);
        return field;
    }
}
