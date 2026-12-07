namespace SportClub.Api.Services;

// Optimistic concurrency for edits: a client sends the `version` it loaded back in If-Match,
// and the edit is refused when the record has changed since (docs/API.md §1).
public static class RowVersion
{
    // If-Match header -> expected version. Accepts "3" (an ETag, quoted) or 3.
    // Edits and status changes must send it (428): without it, two people at two counters
    // would overwrite each other without either knowing.
    public static uint Require(string? header)
    {
        var value = header?.Trim();
        if (string.IsNullOrEmpty(value)) throw CommonErrors.IfMatchRequired();

        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"') value = value[1..^1];
        return uint.TryParse(value, out var version) ? version : throw CommonErrors.IfMatchInvalid(header!);
    }

    // Call right after loading the entity for an edit. Changes made between this check and
    // SaveChanges are caught by the concurrency token (409 CONCURRENT_UPDATE).
    public static void Ensure(uint currentVersion, uint expectedVersion)
    {
        if (expectedVersion != currentVersion) throw CommonErrors.VersionMismatch(expectedVersion, currentVersion);
    }

    public static string ETag(uint version) => $"\"{version}\"";
}
