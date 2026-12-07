using System.Text;

namespace SportClub.Api.Auth;

// "Jwt" in appsettings. Sport Club signs its own tokens (docs/SPEC.md §12), so the key
// never leaves this API: appsettings.json has none, Development has a well-known one, and every
// other environment sets Jwt__Key itself.
public class JwtOptions
{
    public const string Section = "Jwt";
    public const int MinKeyBytes = 32; // HMAC-SHA256

    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "SportClub";
    public string Audience { get; set; } = "SportClub";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 30;

    // Whoever has the key can sign a token for any user, so the API doesn't start without a real one.
    public void EnsureValid()
    {
        if (string.IsNullOrWhiteSpace(Key) || Encoding.UTF8.GetByteCount(Key) < MinKeyBytes)
        {
            throw new InvalidOperationException(
                $"Jwt:Key is not configured, or is shorter than {MinKeyBytes} bytes. Set the environment variable Jwt__Key (openssl rand -base64 48).");
        }
    }
}
