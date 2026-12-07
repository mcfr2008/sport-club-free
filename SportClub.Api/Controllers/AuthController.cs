using SportClub.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace SportClub.Api.Controllers;

// docs/API.md §2
[ApiController]
[Route("api/v{version:apiVersion}/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth)
    {
        _auth = auth;
    }

    [HttpPost("register")]
    [EnableRateLimiting(ApiSetup.AuthRateLimit)]
    [AllowAnonymous]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request)
    {
        var user = await _auth.RegisterAsync(request);
        Response.Headers.ETag = RowVersion.ETag(user.Version);
        return Created("/api/v1/auth/me", user);
    }

    [HttpPost("login")]
    [EnableRateLimiting(ApiSetup.AuthRateLimit)]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request) => await _auth.LoginAsync(request);

    [HttpPost("refresh")]
    [EnableRateLimiting(ApiSetup.AuthRateLimit)]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponse>> Refresh(RefreshRequest request) => await _auth.RefreshAsync(request);

    // Anonymous: the access token may have expired, and the refresh token proves it is theirs.
    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshRequest request)
    {
        await _auth.LogoutAsync(request);
        return NoContent();
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> GetMe()
    {
        var user = await _auth.GetMeAsync();
        Response.Headers.ETag = RowVersion.ETag(user.Version);
        return user;
    }

    [HttpPut("me")]
    public async Task<ActionResult<UserResponse>> UpdateMe(UpdateMeRequest request, [FromHeader(Name = "If-Match")] string? ifMatch)
    {
        var user = await _auth.UpdateMeAsync(request, RowVersion.Require(ifMatch));
        Response.Headers.ETag = RowVersion.ETag(user.Version);
        return user;
    }

    [HttpPut("me/password")]
    [EnableRateLimiting(ApiSetup.AuthRateLimit)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        await _auth.ChangePasswordAsync(request);
        return NoContent();
    }
}
