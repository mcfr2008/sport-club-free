namespace SportClub.Domain.Entities;

// What a user may do. Stored and sent as CUSTOMER, STAFF, ADMIN or OWNER.
public enum Role
{
    Customer,
    Staff,
    Admin,
    // The owner of every branch (A65): creates venues and gives staff theirs.
    Owner
}

public class User : IVersioned, ITimestamped
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Username { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string DisplayName { get; set; } = "";
    // The seed of the DiceBear avatar they picked (A60); null = the webs draw one from the id.
    public string? AvatarSeed { get; set; }
    public string PasswordHash { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    public uint Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<UserRole> Roles { get; set; } = [];
    public List<UserVenue> Venues { get; set; } = [];
}

// A branch a staff member or admin works at (A65); an OWNER needs none.
public class UserVenue
{
    public Guid UserId { get; set; }
    public Guid VenueId { get; set; }
    public Guid? GrantedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UserRole
{
    public Guid UserId { get; set; }
    public Role Role { get; set; }
    public Guid? GrantedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Only the SHA-256 of a refresh token is stored: a copy of the table signs nobody in.
public class RefreshToken
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public Guid? ReplacedById { get; set; }
    public DateTime CreatedAt { get; set; }

    public bool IsActive(DateTime now) => RevokedAt == null && ExpiresAt > now;
}
