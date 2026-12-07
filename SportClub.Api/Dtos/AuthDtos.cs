using System.ComponentModel.DataAnnotations;
using SportClub.Domain.Entities;

namespace SportClub.Api.Dtos;

public class RegisterRequest
{
    // Checked after it is made lower-case (USERNAME_INVALID), so "Somchai" is accepted as "somchai".
    [Required, StringLength(50)]
    public string Username { get; set; } = "";

    [Required, StringLength(128, MinimumLength = 8)]
    public string Password { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 1)]
    public string DisplayName { get; set; } = "";

    [StringLength(30)]
    public string? Phone { get; set; }

    [EmailAddress, StringLength(255)]
    public string? Email { get; set; }
}

public class LoginRequest
{
    // A username, or a phone number in any usual form ("081-234-5678", "+66812345678").
    [Required, StringLength(255)]
    public string Login { get; set; } = "";

    [Required, StringLength(128)]
    public string Password { get; set; } = "";
}

public class RefreshRequest
{
    [Required, StringLength(200)]
    public string RefreshToken { get; set; } = "";
}

public class UpdateMeRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string DisplayName { get; set; } = "";

    [StringLength(30)]
    public string? Phone { get; set; }

    [EmailAddress, StringLength(255)]
    public string? Email { get; set; }

    // The avatar's seed (A60); null = drawn from the id.
    [StringLength(50), RegularExpression("^[A-Za-z0-9_-]+$")]
    public string? AvatarSeed { get; set; }
}

public class ChangePasswordRequest
{
    [Required, StringLength(128)]
    public string CurrentPassword { get; set; } = "";

    [Required, StringLength(128, MinimumLength = 8)]
    public string NewPassword { get; set; } = "";
}

public record TokenResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    UserSummary User);

public record UserSummary(Guid Id, string DisplayName, IReadOnlyList<Role> Roles, string? AvatarSeed);

public record UserResponse(
    Guid Id,
    string Username,
    string DisplayName,
    string? Phone,
    string? Email,
    string? AvatarSeed,
    bool IsActive,
    IReadOnlyList<Role> Roles,
    DateTime? LastLoginAt,
    DateTime CreatedAt,
    // The venues they work at (A65); an OWNER works at every one with none here.
    IReadOnlyList<Guid> VenueIds,
    uint Version);
