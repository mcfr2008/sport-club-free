using System.Globalization;
using System.Text.RegularExpressions;

namespace SportClub.Domain.Venues;

// A venue's own colour (docs/SPEC.md A52): the public web's primary colour, under white text on
// its buttons. "#RRGGBB", stored upper-case; dark enough that white on it reads (WCAG AA, 4.5:1).
public static partial class BrandColor
{
    public const double MinContrastWithWhite = 4.5;

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex HexPattern();

    // "#16803c" → "#16803C"; null for anything that isn't #RRGGBB.
    public static string? Normalize(string? value)
    {
        var trimmed = value?.Trim();
        return trimmed is not null && HexPattern().IsMatch(trimmed) ? trimmed.ToUpperInvariant() : null;
    }

    // The WCAG contrast ratio of white text on the colour (1 to 21); the colour must be normalized.
    public static double ContrastWithWhite(string hex)
    {
        double Channel(int start)
        {
            var c = int.Parse(hex.AsSpan(start, 2), NumberStyles.HexNumber) / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        var luminance = 0.2126 * Channel(1) + 0.7152 * Channel(3) + 0.0722 * Channel(5);
        return 1.05 / (luminance + 0.05);
    }

    // A colour the venue may choose: #RRGGBB that white text reads on.
    public static bool IsUsable(string? value) => Normalize(value) is { } hex && ContrastWithWhite(hex) >= MinContrastWithWhite;
}
