using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Domain.Entities;
using SportClub.Domain.Identity;
using SportClub.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

public class AuthService : IAuthService
{
    private readonly SportClubDbContext _db;
    private readonly IUserService _users;
    private readonly TokenService _tokens;
    private readonly IPasswordHasher<User> _hasher;
    private readonly CurrentUser _caller;
    private readonly LoginLockout _lockout;
    private readonly IHttpContextAccessor _http;

    // Register, login and refresh run anonymously: only the methods that need a login read _caller.
    public AuthService(SportClubDbContext db, IUserService users, TokenService tokens,
        IPasswordHasher<User> hasher, CurrentUser caller, LoginLockout lockout, IHttpContextAccessor http)
    {
        _db = db;
        _users = users;
        _tokens = tokens;
        _hasher = hasher;
        _caller = caller;
        _lockout = lockout;
        _http = http;
    }

    public async Task<UserResponse> RegisterAsync(RegisterRequest request) =>
        UserService.ToResponse(await _users.AddAsync(request, [Role.Customer], grantedBy: null));

    public async Task<TokenResponse> LoginAsync(LoginRequest request)
    {
        var now = DateTime.UtcNow;
        var user = await FindByLoginAsync(request.Login);

        if (user == null || !user.IsActive)
        {
            // Hash anyway, so the answer takes as long as for a real user with a wrong password
            // and doesn't tell which usernames exist.
            _hasher.HashPassword(new User(), request.Password);
            throw Errors.InvalidCredentials();
        }
        // The same address the rate limit counts: behind a proxy, ForwardedHeaders:KnownProxies.
        var address = _http.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "";
        if (_lockout.LockedUntil(user.Id, address, now) is { } lockedUntil)
        {
            throw Errors.AccountLocked((int)Math.Ceiling((lockedUntil - now).TotalMinutes));
        }

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            _lockout.Failed(user.Id, address, now);
            throw Errors.InvalidCredentials();
        }

        _lockout.Succeeded(user.Id, address);
        var passwordHash = result == PasswordVerificationResult.SuccessRehashNeeded
            ? _hasher.HashPassword(user, request.Password)
            : user.PasswordHash;
        // Sign-in bookkeeping is written with ExecuteUpdate, which leaves `version` alone: it is
        // not an edit of the account, and a client holding the account must not get
        // VERSION_MISMATCH because the user signed in on another phone.
        await _db.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(s => s
            .SetProperty(u => u.LastLoginAt, now)
            .SetProperty(u => u.PasswordHash, passwordHash));
        return (await IssueAsync(user, now)).Response;
    }

    public async Task<TokenResponse> RefreshAsync(RefreshRequest request)
    {
        var now = DateTime.UtcNow;
        var hash = TokenService.Hash(request.RefreshToken);
        var current = await _db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == hash)
            ?? throw Errors.RefreshTokenInvalid();

        if (current.RevokedAt != null && !await IsOtherTabAsync(current, now))
        {
            // A token that was already exchanged comes back: someone else has a copy of it.
            // Sign the user out everywhere so that the copy is worth nothing.
            await UserService.RevokeRefreshTokensAsync(_db, current.UserId, now);
            throw Errors.RefreshTokenInvalid();
        }

        var user = await _db.Users.Include(u => u.Roles).Include(u => u.Venues).FirstAsync(u => u.Id == current.UserId);
        if (current.ExpiresAt <= now || !user.IsActive) throw Errors.RefreshTokenInvalid();
        if (current.RevokedAt != null) return (await IssueAsync(user, now)).Response;

        await using var transaction = await _db.Database.BeginTransactionAsync();
        var (response, next) = await IssueAsync(user, now);
        // Revoked only if no other request revoked it first: of two refreshes with the same
        // token at the same moment, one wins and the other gets its own new token as a late one does.
        var revoked = await _db.RefreshTokens
            .Where(t => t.Id == current.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now).SetProperty(t => t.ReplacedById, next.Id));
        if (revoked == 0)
        {
            await transaction.RollbackAsync();
            var winner = await _db.RefreshTokens.AsNoTracking().FirstAsync(t => t.Id == current.Id);
            if (await IsOtherTabAsync(winner, now)) return (await IssueAsync(user, now)).Response;
            await UserService.RevokeRefreshTokensAsync(_db, current.UserId, now);
            throw Errors.RefreshTokenInvalid();
        }
        await transaction.CommitAsync();
        return response;
    }

    // Exchanged moments ago, and what it was exchanged for still stands: a sign-out or a new
    // password since then revoked that, and then an old token gets nothing.
    private async Task<bool> IsOtherTabAsync(RefreshToken token, DateTime now) =>
        RefreshTokens.WasJustExchanged(token, now)
        && await _db.RefreshTokens.AnyAsync(t => t.Id == token.ReplacedById && (t.RevokedAt == null || t.ReplacedById != null));

    public async Task LogoutAsync(RefreshRequest request)
    {
        var hash = TokenService.Hash(request.RefreshToken);
        await _db.RefreshTokens
            .Where(t => t.TokenHash == hash && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow));
    }

    public async Task<UserResponse> GetMeAsync() => UserService.ToResponse(await LoadCallerAsync());

    public async Task<UserResponse> UpdateMeAsync(UpdateMeRequest request, uint expectedVersion)
    {
        var user = await LoadCallerAsync();
        RowVersion.Ensure(user.Version, expectedVersion);

        var phone = UserService.NormalizePhone(request.Phone);
        var email = UserService.NormalizeEmail(request.Email);
        if (phone != null && await _db.Users.AnyAsync(u => u.Phone == phone && u.Id != user.Id)) throw Errors.PhoneTaken();
        if (email != null && await _db.Users.AnyAsync(u => u.Email == email && u.Id != user.Id)) throw Errors.EmailTaken();

        user.DisplayName = request.DisplayName.Trim();
        user.Phone = phone;
        user.Email = email;
        user.AvatarSeed = request.AvatarSeed;
        await UserService.SaveUniqueAsync(_db, user.Username);
        return UserService.ToResponse(user);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request)
    {
        var user = await LoadCallerAsync();
        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            throw Errors.PasswordIncorrect();
        }

        user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
        // A changed password signs out every device: the refresh tokens of before are worth nothing.
        await UserService.RevokeRefreshTokensAsync(_db, user.Id, DateTime.UtcNow);
        await _db.SaveChangesAsync();
    }

    // Saves the new refresh token together with whatever else changed on the user.
    private async Task<(TokenResponse Response, RefreshToken Row)> IssueAsync(User user, DateTime now)
    {
        var (accessToken, accessExpiresAt) = _tokens.CreateAccessToken(user, now);
        var (refreshToken, row) = _tokens.CreateRefreshToken(user.Id, now);
        _db.RefreshTokens.Add(row);
        await _db.SaveChangesAsync();

        return (new TokenResponse(accessToken, accessExpiresAt, refreshToken, row.ExpiresAt,
            new UserSummary(user.Id, user.DisplayName, user.Roles.Select(r => r.Role).Order().ToList(), user.AvatarSeed)), row);
    }

    private async Task<User?> FindByLoginAsync(string login)
    {
        var users = _db.Users.Include(u => u.Roles).Include(u => u.Venues);
        if (PhoneNumbers.LooksLikePhone(login) && PhoneNumbers.Normalize(login) is { } phone)
        {
            return await users.FirstOrDefaultAsync(u => u.Phone == phone);
        }
        var username = Usernames.Normalize(login);
        return await users.FirstOrDefaultAsync(u => u.Username == username);
    }

    private async Task<User> LoadCallerAsync()
    {
        var callerId = _caller.Id;
        return await _db.Users.Include(u => u.Roles).Include(u => u.Venues).FirstOrDefaultAsync(u => u.Id == callerId)
            ?? throw CommonErrors.NotFound("User");
    }
}
