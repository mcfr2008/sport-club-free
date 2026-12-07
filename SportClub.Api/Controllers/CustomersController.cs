using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SportClub.Api.Controllers;

// docs/API.md §2 "Customers" (A26): staff find a customer who phoned or walked in, or add one, to
// book for them (POST /bookings with customerId).
[ApiController]
[Route("api/v{version:apiVersion}/customers")]
[Authorize(Roles = Roles.AdminOrStaff)]
public class CustomersController : ControllerBase
{
    private readonly IUserService _users;

    public CustomersController(IUserService users)
    {
        _users = users;
    }

    [HttpGet]
    public async Task<IReadOnlyList<CustomerResponse>> Search([FromQuery] CustomerQuery query) => await _users.SearchCustomersAsync(query);

    [HttpPost]
    [Idempotent]
    public async Task<ActionResult<CustomerResponse>> Create(CreateCustomerRequest request)
    {
        var customer = await _users.CreateCustomerAsync(request);
        return Created($"/api/v1/customers/{customer.Id}", customer);
    }

    // A password for a customer who asks at the counter (A37): they then sign in on the web.
    [HttpPut("{id:guid}/password")]
    public async Task<ActionResult<CustomerResponse>> SetPassword(Guid id, SetPasswordRequest request, [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var customer = await _users.SetCustomerPasswordAsync(id, request, RowVersion.Require(ifMatch));
        Response.Headers.ETag = RowVersion.ETag(customer.Version);
        return customer;
    }
}
