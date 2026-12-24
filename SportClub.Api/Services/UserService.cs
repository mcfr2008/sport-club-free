using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Domain.Entities;
using SportClub.Domain.Identity;
using System.Security.Cryptography;
using SportClub.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

public class UserService : IUserService
{
    private readonly SportClubDbContext _db;
    private readonly CurrentUser _caller;
    private readonly IPasswordHasher<User> _hasher;
    private readonly LoginLockout _lockout;
    private readonly VenueAccess _access;
    private readonly AuditWriter _audit;

    // Roles of people who work at venues (A65).
    private static readonly List<Role> WorkRoles = [Role.Staff, Role.Admin];

    public UserService(SportClubDbContext db, CurrentUser caller, IPasswordHasher<User> hasher, LoginLockout lockout, VenueAccess access,
        AuditWriter audit)
    {
        _audit = audit;
        _access = access;
        _db = db;
        _caller = caller;
        _hasher = hasher;
        _lockout = lockout;
    }

    public async Task<PagedResult<UserListItem>> ListAsync(UserQuery query)
    {
        var users = _db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // utf8mb4_0900_ai_ci: LIKE ignores case, so no ILIKE is needed.
            var pattern = $"%{query.Search.Trim()}%";
            users = users.Where(u => EF.Functions.Like(u.Username, pattern) || EF.Functions.Like(u.DisplayName, pattern)
                || EF.Functions.Like(u.Phone!, pattern) || EF.Functions.Like(u.Email!, pattern));
        }
        if (query.Role is { } role) users = users.Where(u => u.Roles.Any(r => r.Role == role));
        if (query.IsActive is { } isActive) users = users.Where(u => u.IsActive == isActive);
        // An admin of a branch (A65): the people of their venues, and those of none (customers).
        if (await _access.VenueListAsync() is { } mine) users = users.Where(u => !u.Venues.Any() || u.Venues.Any(v => mine.Contains(v.VenueId)));

        var total = await users.CountAsync();
        var page = await users
            .OrderBy(u => u.Username)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new UserListItem(u.Id, u.Username, u.DisplayName, u.Phone, u.IsActive,
                u.Roles.Select(r => r.Role).ToList(), u.LastLoginAt, u.Venues.Select(v => v.VenueId).ToList()))
            .ToListAsync();

        return new PagedResult<UserListItem> { Items = page, Page = query.Page, PageSize = query.PageSize, TotalCount = total };
    }

    public async Task<UserResponse> GetAsync(Guid id) => ToResponse(await LoadManagedAsync(id));

    public async Task<UserResponse> CreateAsync(CreateUserRequest request)
    {
        if (!_access.IsOwner && request.Roles.Any(r => r is Role.Owner or Role.Admin)) throw Errors.OwnerOnly();
        List<Guid> venues = [];
        if (request.Roles.Any(WorkRoles.Contains))
        {
            var mine = await _access.VenueListAsync();
            venues = request.VenueIds?.Distinct().ToList() ?? mine ?? await _db.Venues.Where(v => v.IsActive).Select(v => v.Id).ToListAsync();
            await EnsureVenuesAsync(venues, mine);
        }
        return ToResponse(await AddAsync(request, request.Roles, _caller.Id, venues));
    }

    // A65: an owner sets the whole list; an admin of a branch adds or takes only their own venues.
    public async Task<UserResponse> SetVenuesAsync(Guid id, SetVenuesRequest request, uint expectedVersion)
    {
        var user = await LoadManagedAsync(id);
        RowVersion.Ensure(user.Version, expectedVersion);
        var mine = await _access.VenueListAsync();
        var wanted = request.VenueIds.Distinct().ToList();
        await EnsureVenuesAsync(wanted, mine);
        if (mine != null) wanted.AddRange(user.Venues.Select(v => v.VenueId).Where(v => !mine.Contains(v)));

        var now = DateTime.UtcNow;
        _db.UserVenues.RemoveRange(user.Venues.Where(v => !wanted.Contains(v.VenueId)));
        var before = Names(user.Venues.Select(v => v.VenueId).Order());
        foreach (var venueId in wanted.Where(v => user.Venues.All(existing => existing.VenueId != v)))
        {
            user.Venues.Add(new UserVenue { UserId = id, VenueId = venueId, GrantedBy = _caller.Id, CreatedAt = now });
        }
        user.UpdatedAt = now;
        _audit.Record(user, user.Id, AuditAction.Updated, $"venues: {before} -> {Names(wanted.Order())}");
        await _db.SaveChangesAsync();
        return ToResponse(await LoadAsync(id));
    }

    private static string Names<T>(IEnumerable<T> items) => string.Join(",", items);

    // Venues that exist, and (an admin of a branch) their own.
    private async Task EnsureVenuesAsync(List<Guid> venues, List<Guid>? mine)
    {
        if (await _db.Venues.CountAsync(v => venues.Contains(v.Id)) != venues.Count) throw CommonErrors.NotFound("Venue");
        if (mine != null && venues.Any(v => !mine.Contains(v))) throw Errors.VenueNotAssigned();
    }

    // An owner manages everyone. An admin of a branch: not an owner, and someone of their venues
    // or of none (a customer, someone new); anyone else is "not found". Changing the account itself
    // (password, roles, closing it) reaches every venue of that person, so it takes all of them to be
    // the admin's: a shared colleague's password would otherwise open the other branch.
    private async Task<User> LoadManagedAsync(Guid id, bool account = false)
    {
        var user = await LoadAsync(id);
        if (_access.IsOwner) return user;
        if (user.Roles.Any(r => r.Role == Role.Owner)) throw Errors.OwnerOnly();
        var mine = await _access.VenueIdsAsync() ?? new HashSet<Guid>();
        if (user.Venues.Count > 0 && !user.Venues.Any(v => mine.Contains(v.VenueId))) throw CommonErrors.NotFound("User");
        if (account && !user.Venues.All(v => mine.Contains(v.VenueId))) throw Errors.VenueNotAssigned();
        return user;
    }

    public async Task<UserResponse> SetRolesAsync(Guid id, SetRolesRequest request, uint expectedVersion)
    {
        var user = await LoadManagedAsync(id, account: true);
        RowVersion.Ensure(user.Version, expectedVersion);

        var roles = request.Roles.Distinct().ToList();
        if (roles.Count == 0) throw Errors.RolesRequired();
        if (id == _caller.Id && (!roles.Contains(Role.Admin) || _access.IsOwner && !roles.Contains(Role.Owner))) throw Errors.CannotChangeOwnAdmin();
        // OWNER and ADMIN come from an owner only (A65).
        var had = user.Roles.Select(r => r.Role).ToList();
        if (!_access.IsOwner && new[] { Role.Owner, Role.Admin }.Any(r => had.Contains(r) != roles.Contains(r))) throw Errors.OwnerOnly();

        var now = DateTime.UtcNow;
        _db.UserRoles.RemoveRange(user.Roles.Where(r => !roles.Contains(r.Role)));
        foreach (var role in roles.Where(r => user.Roles.All(existing => existing.Role != r)))
        {
            user.Roles.Add(new UserRole { UserId = id, Role = role, GrantedBy = _caller.Id, CreatedAt = now });
        }
        // Someone starting work with no venue yet works at the caller's (A65; an owner's: every one).
        if (user.Venues.Count == 0 && roles.Any(WorkRoles.Contains) && !had.Any(WorkRoles.Contains))
        {
            var venues = await _access.VenueListAsync() ?? await _db.Venues.Where(v => v.IsActive).Select(v => v.Id).ToListAsync();
            foreach (var venueId in venues) user.Venues.Add(new UserVenue { UserId = id, VenueId = venueId, GrantedBy = _caller.Id, CreatedAt = now });
        }
        // The roles are rows of their own; touching the user moves its version, so a second
        // admin editing from the old version gets VERSION_MISMATCH instead of a silent overwrite.
        user.UpdatedAt = now;
        _audit.Record(user, user.Id, AuditAction.Updated, $"roles: {Names(had.Order().Select(Roles.Name))} -> {Names(roles.Order().Select(Roles.Name))}");
        await _db.SaveChangesAsync();

        return ToResponse(await LoadAsync(id));
    }

    public async Task DeactivateAsync(Guid id)
    {
        if (id == _caller.Id) throw Errors.CannotChangeOwnAdmin();
        var user = await LoadManagedAsync(id, account: true);
        if (!user.IsActive) return;

        user.IsActive = false;
        _audit.Record(user, user.Id, AuditAction.StatusChanged);
        await RevokeRefreshTokensAsync(_db, id, DateTime.UtcNow);
        await _db.SaveChangesAsync();
    }

    // Opens a closed account again (A31); one already open stays as it is.
    public async Task<UserResponse> ActivateAsync(Guid id)
    {
        var user = await LoadManagedAsync(id, account: true);
        if (!user.IsActive)
        {
            user.IsActive = true;
            _audit.Record(user, user.Id, AuditAction.StatusChanged);
            await _db.SaveChangesAsync();
        }
        return ToResponse(await LoadAsync(id));
    }

    // A new password for someone who forgot theirs (A31): the lockout ends and every device is
    // signed out. One's own password is changed with the current one (PUT /auth/me/password).
    public async Task<UserResponse> SetPasswordAsync(Guid id, SetPasswordRequest request, uint expectedVersion)
    {
        if (id == _caller.Id) throw Errors.OwnPassword();
        var user = await LoadManagedAsync(id, account: true);
        await ResetPasswordAsync(user, request.NewPassword, expectedVersion);
        return ToResponse(await LoadAsync(id));
    }

    // Staff set a password for a customer at the counter: a customer's account only, still active;
    // any other = 404 as if not a customer.
    public async Task<CustomerResponse> SetCustomerPasswordAsync(Guid id, SetPasswordRequest request, uint expectedVersion)
    {
        var user = await LoadAsync(id);
        var roles = user.Roles.Select(r => r.Role).ToList();
        if (!user.IsActive || !roles.Contains(Role.Customer) || roles.Any(r => r != Role.Customer))
        {
            throw CommonErrors.NotFound("Customer");
        }
        await ResetPasswordAsync(user, request.NewPassword, expectedVersion);
        return new CustomerResponse(user.Id, user.DisplayName, user.Phone, user.Username, user.Version);
    }

    // A new password set by someone else: the lockout ends and every device is signed out.
    private async Task ResetPasswordAsync(User user, string newPassword, uint expectedVersion)
    {
        RowVersion.Ensure(user.Version, expectedVersion);
        user.PasswordHash = _hasher.HashPassword(user, newPassword);
        await RevokeRefreshTokensAsync(_db, user.Id, DateTime.UtcNow);
        // The hash itself stays out of the log (AuditWriter); who set it is what matters.
        _audit.Record(user, user.Id, AuditAction.Updated, "password set");
        await _db.SaveChangesAsync();
        _lockout.Clear(user.Id);
    }

    public async Task<User> AddAsync(RegisterRequest request, IReadOnlyCollection<Role> roles, Guid? grantedBy, IReadOnlyCollection<Guid>? venueIds = null)
    {
        if (roles.Count == 0) throw Errors.RolesRequired();

        var username = Usernames.Normalize(request.Username);
        if (!Usernames.IsValid(username)) throw Errors.UsernameInvalid();
        var phone = NormalizePhone(request.Phone);
        var email = NormalizeEmail(request.Email);

        if (await _db.Users.AnyAsync(u => u.Username == username)) throw Errors.UsernameTaken(username);
        if (phone != null && await _db.Users.AnyAsync(u => u.Phone == phone)) throw Errors.PhoneTaken();
        if (email != null && await _db.Users.AnyAsync(u => u.Email == email)) throw Errors.EmailTaken();

        var now = DateTime.UtcNow;
        var user = new User
        {
            Username = username,
            DisplayName = request.DisplayName.Trim(),
            Phone = phone,
            Email = email
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);
        user.Roles = roles.Distinct().Select(r => new UserRole { UserId = user.Id, Role = r, GrantedBy = grantedBy, CreatedAt = now }).ToList();
        user.Venues = (venueIds ?? []).Select(v => new UserVenue { UserId = user.Id, VenueId = v, GrantedBy = grantedBy, CreatedAt = now }).ToList();

        _db.Users.Add(user);
        // Made by someone else (not signing up): who gave it what.
        if (grantedBy != null) _audit.Record(user, user.Id, AuditAction.Created, $"roles: {Names(roles.Order().Select(Roles.Name))}");
        await SaveUniqueAsync(_db, username);
        return user;
    }

    // ---------------------------------------------------------------- customers (staff, A26)

    // Active customers by name or phone, for a staff member booking for one who phoned or walked in.
    // Only what that needs (name, phone, username): not the rest of the account. At most 20, by name.
    public async Task<IReadOnlyList<CustomerResponse>> SearchCustomersAsync(CustomerQuery query)
    {
        var search = query.Search.Trim();
        var customers = _db.Users.AsNoTracking().Where(u => u.IsActive && u.Roles.Any(r => r.Role == Role.Customer));
        // A phone is kept as +66812345678: digits typed with or without the leading 0 match its end.
        var digits = new string(search.Where(char.IsDigit).ToArray()).TrimStart('0');
        var namePattern = $"%{search}%";
        customers = digits.Length >= 4
            ? customers.Where(u => EF.Functions.Like(u.Phone!, $"%{digits}%"))
            : customers.Where(u => EF.Functions.Like(u.DisplayName, namePattern) || EF.Functions.Like(u.Username, namePattern));
        return await customers
            .OrderBy(u => u.DisplayName)
            .Take(20)
            .Select(u => new CustomerResponse(u.Id, u.DisplayName, u.Phone, u.Username, u.Version))
            .ToListAsync();
    }

    // A customer account made by staff: name and phone (how they find it again). The username is
    // "c" + the phone's digits; the password is random and told to nobody, so the customer signs in
    // once staff set one for them (A37). A phone already on an account = PHONE_TAKEN (search it).
    public async Task<CustomerResponse> CreateCustomerAsync(CreateCustomerRequest request)
    {
        var phone = NormalizePhone(request.Phone)!;
        // The username comes from the phone: the phone is what is taken, said before the username.
        if (await _db.Users.AnyAsync(u => u.Phone == phone)) throw Errors.PhoneTaken();
        var user = await AddAsync(new RegisterRequest
        {
            Username = $"c{phone.TrimStart('+')}",
            Password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            DisplayName = request.DisplayName,
            Phone = phone
        }, [Role.Customer], _caller.Id);
        return new CustomerResponse(user.Id, user.DisplayName, user.Phone, user.Username, user.Version);
    }

    // ---------------------------------------------------------------- shared with AuthService

    public static string? NormalizePhone(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        return PhoneNumbers.Normalize(input) ?? throw Errors.PhoneInvalid(input);
    }

    public static string? NormalizeEmail(string? input) =>
        string.IsNullOrWhiteSpace(input) ? null : input.Trim().ToLowerInvariant();

    // Two requests that both passed the AnyAsync checks above at the same moment: the unique
    // index refuses the second, and it gets the same error as if it had come later.
    public static async Task SaveUniqueAsync(SportClubDbContext db, string username)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation("ux_users_username"))
        {
            throw Errors.UsernameTaken(username);
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation("ux_users_phone"))
        {
            throw Errors.PhoneTaken();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation("ux_users_email"))
        {
            throw Errors.EmailTaken();
        }
    }

    public static async Task RevokeRefreshTokensAsync(SportClubDbContext db, Guid userId, DateTime now) =>
        await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now));

    public static UserResponse ToResponse(User user) => new(
        user.Id, user.Username, user.DisplayName, user.Phone, user.Email, user.AvatarSeed, user.IsActive,
        user.Roles.Select(r => r.Role).Order().ToList(), user.LastLoginAt, user.CreatedAt, user.Venues.Select(v => v.VenueId).Order().ToList(), user.Version);

    private async Task<User> LoadAsync(Guid id) =>
        await _db.Users.Include(u => u.Roles).Include(u => u.Venues).FirstOrDefaultAsync(u => u.Id == id)
        ?? throw CommonErrors.NotFound("User");
}
