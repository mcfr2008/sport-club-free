using SportClub.Domain.Entities;

namespace SportClub.Api.Auth;

// Who is calling, from the access token (claims "sub" and "role"). Scoped: one per request.
public class CurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public Guid Id => Guid.TryParse(_accessor.HttpContext?.User.FindFirst(TokenClaims.Subject)?.Value, out var id)
        ? id
        : throw new InvalidOperationException("CurrentUser read on an endpoint that allows anonymous callers.");

    // null when nobody is signed in (sign-up, login) or outside a request (background jobs).
    public Guid? IdOrNull => Guid.TryParse(_accessor.HttpContext?.User.FindFirst(TokenClaims.Subject)?.Value, out var id) ? id : null;

    public bool IsInRole(Role role) => _accessor.HttpContext?.User.IsInRole(Roles.Name(role)) == true;

    // Staff and admins act for the venue: they see every booking and may book for a customer.
    public bool IsStaff => IsInRole(Role.Staff) || IsInRole(Role.Admin);

    // Every branch (A65): creates venues and gives staff theirs.
    public bool IsOwner => IsInRole(Role.Owner);
}

public static class TokenClaims
{
    public const string Subject = "sub";
    public const string Name = "name";
    public const string Role = "role";
}

// Role names as tokens carry them, for [Authorize(Roles = ...)]: the same SNAKE_CASE form as
// the JSON and the database.
public static class Roles
{
    public const string Admin = "ADMIN";
    public const string Staff = "STAFF";
    public const string AdminOrStaff = Admin + "," + Staff;
    public const string Owner = "OWNER";

    public static string Name(Role role) => System.Text.Json.JsonNamingPolicy.SnakeCaseUpper.ConvertName(role.ToString());
}
