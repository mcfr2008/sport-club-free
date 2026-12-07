using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SportClub.Api.Controllers;

// docs/API.md §2 "Users": customer and venue staff accounts.
[ApiController]
[Route("api/v{version:apiVersion}/users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;

    public UsersController(IUserService users)
    {
        _users = users;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<UserListItem>>> List([FromQuery] UserQuery query) => await _users.ListAsync(query);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserResponse>> Get(Guid id)
    {
        var user = await _users.GetAsync(id);
        Response.Headers.ETag = RowVersion.ETag(user.Version);
        return user;
    }

    [HttpPost]
    public async Task<ActionResult<UserResponse>> Create(CreateUserRequest request)
    {
        var user = await _users.CreateAsync(request);
        Response.Headers.ETag = RowVersion.ETag(user.Version);
        return Created($"/api/v1/users/{user.Id}", user);
    }

    [HttpPut("{id:guid}/roles")]
    public async Task<ActionResult<UserResponse>> SetRoles(Guid id, SetRolesRequest request, [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var user = await _users.SetRolesAsync(id, request, RowVersion.Require(ifMatch));
        Response.Headers.ETag = RowVersion.ETag(user.Version);
        return user;
    }

    // A65: where they work.
    [HttpPut("{id:guid}/venues")]
    public async Task<ActionResult<UserResponse>> SetVenues(Guid id, SetVenuesRequest request, [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var user = await _users.SetVenuesAsync(id, request, RowVersion.Require(ifMatch));
        Response.Headers.ETag = RowVersion.ETag(user.Version);
        return user;
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<ActionResult<UserResponse>> Activate(Guid id)
    {
        var user = await _users.ActivateAsync(id);
        Response.Headers.ETag = RowVersion.ETag(user.Version);
        return user;
    }

    [HttpPut("{id:guid}/password")]
    public async Task<ActionResult<UserResponse>> SetPassword(Guid id, SetPasswordRequest request, [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var user = await _users.SetPasswordAsync(id, request, RowVersion.Require(ifMatch));
        Response.Headers.ETag = RowVersion.ETag(user.Version);
        return user;
    }

    // Deactivates: the user is kept for the bookings and logs that name them (docs/ERD.md §0).
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        await _users.DeactivateAsync(id);
        return NoContent();
    }
}
