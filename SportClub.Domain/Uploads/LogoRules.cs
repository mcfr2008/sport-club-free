namespace SportClub.Domain.Uploads;

// What an uploaded venue logo may be: a PNG, JPEG or WebP file of at most
// MaxBytes. SVG is not taken: it can carry script.
public static class LogoRules
{
    public const int MaxBytes = 1024 * 1024;

    // The file's type from its first bytes (not from the name or the type the browser claims):
    // "png", "jpg", "webp", or null for anything else.
    public static string? Extension(ReadOnlySpan<byte> head)
    {
        if (head.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return "png";
        if (head.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF })) return "jpg";
        if (head.Length >= 12 && head[..4].SequenceEqual("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8)) return "webp";
        return null;
    }
}
