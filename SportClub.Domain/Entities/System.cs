namespace SportClub.Domain.Entities;

public enum NotificationChannel
{
    Line,
    Sms,
    Email,
    Push
}

public enum NotificationStatus
{
    Pending,
    Sent,
    Failed,
    Cancelled
}

public enum AuditAction
{
    Created,
    Updated,
    Deleted,
    StatusChanged
}

// A message waiting to be sent (outbox). DedupeKey makes "the reminder of booking X" one row
// however many times it is written.
public class Notification : ITimestamped
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public NotificationChannel Channel { get; set; }
    public string Template { get; set; } = "";
    public string Payload { get; set; } = "{}";
    public DateTime ScheduledAt { get; set; }
    public NotificationStatus Status { get; set; }
    public int Attempts { get; set; }
    public DateTime? SentAt { get; set; }
    public string DedupeKey { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class IdempotencyKey
{
    public Guid UserId { get; set; }
    public string IdemKey { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public int? ResponseStatus { get; set; }
    public string? ResponseBody { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AuditLog
{
    public long Id { get; set; }
    public DateTime OccurredAt { get; set; }
    public Guid? UserId { get; set; }
    public AuditAction Action { get; set; }
    public string EntityType { get; set; } = "";
    public Guid EntityId { get; set; }
    public string? Changes { get; set; }
    public string? Reason { get; set; }
    public string? TraceId { get; set; }
}
