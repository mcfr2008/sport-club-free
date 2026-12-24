using System.Diagnostics;
using System.Text.Json;
using SportClub.Api.Auth;
using SportClub.Domain.Entities;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

// Who changed what (docs/SPEC.md §8: prices, cancellations, results). Call Record right before
// SaveChanges: the row reads the entity's changes from the change tracker and is saved in the
// same transaction as them, so a change is never there without its log line or the other way round.
public class AuditWriter
{
    private static readonly HashSet<string> Skipped = ["Version", "CreatedAt", "UpdatedAt", "PasswordHash"];
    // The log can't be edited, so it keeps no personal data of an account: the entity id says who.
    private static readonly HashSet<string> SkippedOfUser = ["Username", "DisplayName", "Phone", "Email", "AvatarSeed"];

    private readonly SportClubDbContext _db;
    private readonly CurrentUser _caller;

    public AuditWriter(SportClubDbContext db, CurrentUser caller)
    {
        _db = db;
        _caller = caller;
    }

    public void Record(object entity, Guid entityId, AuditAction action, string? reason = null)
    {
        var entry = _db.Entry(entity);
        var changes = entry.Properties
            .Where(p => !Skipped.Contains(p.Metadata.Name))
            .Where(p => entity is not User || !SkippedOfUser.Contains(p.Metadata.Name))
            .Where(p => entry.State == EntityState.Added || p.IsModified && !Equals(p.OriginalValue, p.CurrentValue))
            .ToDictionary(
                p => JsonNamingPolicy.CamelCase.ConvertName(p.Metadata.Name),
                p => entry.State == EntityState.Added
                    ? new[] { null, Value(p.CurrentValue) }
                    : new[] { Value(p.OriginalValue), Value(p.CurrentValue) });

        _db.AuditLogs.Add(new AuditLog
        {
            OccurredAt = DateTime.UtcNow,
            UserId = _caller.IdOrNull,
            Action = action,
            EntityType = entity.GetType().Name,
            EntityId = entityId,
            Changes = changes.Count == 0 ? null : JsonSerializer.Serialize(changes),
            Reason = reason,
            TraceId = Activity.Current?.TraceId.ToString()
        });
    }

    private static object? Value(object? value) =>
        value is Enum ? JsonNamingPolicy.SnakeCaseUpper.ConvertName(value.ToString()!) : value;
}
