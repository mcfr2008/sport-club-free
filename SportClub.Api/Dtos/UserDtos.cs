using System.ComponentModel.DataAnnotations;
using SportClub.Domain.Entities;

namespace SportClub.Api.Dtos;

// An admin making an account for venue staff.
public class CreateUserRequest : RegisterRequest
{
    [Required]
    public List<Role> Roles { get; set; } = [];

    // Where they work (A65); none given = the caller's venues (an owner's: every one).
    public List<Guid>? VenueIds { get; set; }
}

// The venues someone works at (A65): an owner gives any; an admin of a branch adds or takes only
// their own venues, and the others stay.
public class SetVenuesRequest
{
    [Required]
    public List<Guid> VenueIds { get; set; } = [];
}

public class SetRolesRequest
{
    [Required]
    public List<Role> Roles { get; set; } = [];
}

// A new password an administrator sets for someone who forgot theirs (A31).
public class SetPasswordRequest
{
    [Required, StringLength(128, MinimumLength = 8)]
    public string NewPassword { get; set; } = "";
}

public class UserQuery : PagedQuery
{
    // Part of the username, display name, phone or email.
    [StringLength(100)]
    public string? Search { get; set; }

    public Role? Role { get; set; }

    public bool? IsActive { get; set; }
}

public record UserListItem(
    Guid Id,
    string Username,
    string DisplayName,
    string? Phone,
    bool IsActive,
    IReadOnlyList<Role> Roles,
    DateTime? LastLoginAt,
    IReadOnlyList<Guid> VenueIds);

// ---------------------------------------------------------------- customers (staff, A26)

public class CustomerQuery
{
    // Part of the name, or of the phone number in any usual form ("081-234", "0812345678"), at least 2 characters.
    [Required, StringLength(100, MinimumLength = 2)]
    public string Search { get; set; } = "";
}

// A customer who phoned or walked in: the name and phone the staff member was given.
public class CreateCustomerRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string DisplayName { get; set; } = "";

    [Required, StringLength(30)]
    public string Phone { get; set; } = "";
}

// Version: for the If-Match of PUT /customers/{id}/password.
public record CustomerResponse(Guid Id, string DisplayName, string? Phone, string Username, uint Version);
