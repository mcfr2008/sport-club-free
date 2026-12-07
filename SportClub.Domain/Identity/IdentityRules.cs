using System.Text.RegularExpressions;
using SportClub.Domain.Entities;

namespace SportClub.Domain.Identity;

public static partial class Usernames
{
    // 3-50 of a-z 0-9 . _ (docs/API.md §2). Stored lower-case so "Somchai" and "somchai" are one user.
    public const string Pattern = "^[a-z0-9._]{3,50}$";

    public static string Normalize(string username) => username.Trim().ToLowerInvariant();

    public static bool IsValid(string normalized) => UsernameRegex().IsMatch(normalized);

    [GeneratedRegex(Pattern)]
    private static partial Regex UsernameRegex();
}

public static partial class PhoneNumbers
{
    // E.164 as stored: "+66812345678". People type Thai numbers as "081-234-5678" or
    // "0812345678", so a leading 0 is read as +66. Null when it can't be a phone number.
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        var digits = NonDigits().Replace(input, "");
        var normalized = input.TrimStart().StartsWith('+') ? "+" + digits
            : digits.StartsWith('0') ? "+66" + digits[1..]
            : digits.StartsWith("66") ? "+" + digits
            : null;

        return normalized != null && E164().IsMatch(normalized) ? normalized : null;
    }

    // What a login box holds: a phone number rather than a username.
    public static bool LooksLikePhone(string login) => PhoneLike().IsMatch(login.Trim());

    [GeneratedRegex("[^0-9]")]
    private static partial Regex NonDigits();

    [GeneratedRegex(@"^\+[1-9][0-9]{7,14}$")]
    private static partial Regex E164();

    [GeneratedRegex(@"^\+?[0-9][0-9 -]{7,}$")]
    private static partial Regex PhoneLike();
}

public static class RefreshTokens
{
    // Two tabs refreshing at once send the same token (A49). So long after it was exchanged, the
    // second is the other tab, not a stolen copy.
    public static readonly TimeSpan ReuseGrace = TimeSpan.FromSeconds(10);

    public static bool WasJustExchanged(RefreshToken token, DateTime now) =>
        token.ReplacedById != null && token.RevokedAt is { } revokedAt && now - revokedAt < ReuseGrace;
}

// Too many wrong passwords (docs/API.md §2, A47). Five from one address lock the account for that
// address only, or anyone could lock anyone out, the administrator included, with five guesses. So
// that guessing from many addresses is still stopped, 50 from all addresses within the window lock
// the whole account; five an address means that takes at least ten addresses.
// Kept in memory: a restart forgets the counts, which at worst gives a few more tries.
public sealed class LoginLockout
{
    public const int MaxFailuresPerAddress = 5;
    public const int MaxFailuresPerAccount = 50;
    public static readonly TimeSpan LockFor = TimeSpan.FromMinutes(15);

    private sealed class Counter
    {
        public int Failures;
        public DateTime Expires;

        public bool IsOver(int limit, DateTime now) => Failures >= limit && Expires > now;
    }

    private sealed class Account
    {
        public readonly Counter Total = new();
        public readonly Dictionary<string, Counter> Addresses = [];

        public bool IsSpent(DateTime now) => Total.Expires <= now && Addresses.Values.All(a => a.Expires <= now);
    }

    private readonly Dictionary<Guid, Account> _accounts = [];
    private DateTime _nextSweep = DateTime.MinValue;

    // When this address may try this account again; null when it may now.
    public DateTime? LockedUntil(Guid userId, string address, DateTime now)
    {
        lock (_accounts)
        {
            if (!_accounts.TryGetValue(userId, out var account)) return null;
            DateTime? until = null;
            if (account.Addresses.TryGetValue(address, out var counter) && counter.IsOver(MaxFailuresPerAddress, now)) until = counter.Expires;
            if (account.Total.IsOver(MaxFailuresPerAccount, now) && (until == null || account.Total.Expires > until)) until = account.Total.Expires;
            return until;
        }
    }

    public void Failed(Guid userId, string address, DateTime now)
    {
        lock (_accounts)
        {
            Sweep(now);
            if (!_accounts.TryGetValue(userId, out var account)) _accounts[userId] = account = new Account();
            if (!account.Addresses.TryGetValue(address, out var counter)) account.Addresses[address] = counter = new Counter();

            // Guesses sent together all pass the check before any is counted. Those past the
            // address's limit don't count to the account, or one address could lock it after all.
            if (counter.IsOver(MaxFailuresPerAddress, now)) return;
            if (counter.Expires <= now) counter.Failures = 0;
            counter.Failures++;
            counter.Expires = now + LockFor;

            // The window of the account doesn't move with each failure: if it did, a guess now and
            // then would add up to its lock in the end.
            var total = account.Total;
            if (total.Expires <= now)
            {
                total.Failures = 0;
                total.Expires = now + LockFor;
            }
            total.Failures++;
            if (total.Failures == MaxFailuresPerAccount) total.Expires = now + LockFor;
        }
    }

    // The right password: this address starts again. What other addresses tried still counts.
    public void Succeeded(Guid userId, string address)
    {
        lock (_accounts)
        {
            if (_accounts.TryGetValue(userId, out var account)) account.Addresses.Remove(address);
        }
    }

    // A new password from staff ends every lock of the account.
    public void Clear(Guid userId)
    {
        lock (_accounts)
        {
            _accounts.Remove(userId);
        }
    }

    private void Sweep(DateTime now)
    {
        if (now < _nextSweep) return;
        _nextSweep = now + LockFor;
        foreach (var (id, account) in _accounts.Where(a => a.Value.IsSpent(now)).ToList()) _accounts.Remove(id);
    }
}
