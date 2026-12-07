using SportClub.Domain.Entities;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

// Delivers one message from the outbox. Throwing means "not delivered, try again".
public interface INotificationSender
{
    Task SendAsync(Notification notification, CancellationToken cancellationToken);
}

// docs/SPEC.md §12 A10: no LINE / SMS yet, so a message is "sent" by writing it to the log.
// A real channel is another INotificationSender registered in its place.
public class LogNotificationSender : INotificationSender
{
    private readonly ILogger<LogNotificationSender> _logger;

    public LogNotificationSender(ILogger<LogNotificationSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(Notification notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Notification {Template} to {UserId} via {Channel}: {Payload}",
            notification.Template, notification.UserId, notification.Channel, notification.Payload);
        return Task.CompletedTask;
    }
}

// Sends what is due in the outbox every minute (docs/API.md §10). Each attempt is claimed first
// (attempts + 1 WHERE attempts is still what was read), so two API instances never send the same
// attempt; a message is tried MaxAttempts times, then left FAILED. A stop between sending and
// marking it SENT sends it again: delivery is at least once.
public class NotificationJob : BackgroundService
{
    public const int MaxAttempts = 5;
    private static readonly TimeSpan Every = TimeSpan.FromMinutes(1);

    private readonly IServiceProvider _services;
    private readonly INotificationSender _sender;
    private readonly ILogger<NotificationJob> _logger;

    public NotificationJob(IServiceProvider services, INotificationSender sender, ILogger<NotificationJob> logger)
    {
        _services = services;
        _sender = sender;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Every);
        do
        {
            try
            {
                using var scope = _services.CreateScope();
                var sent = await SendDueAsync(scope.ServiceProvider.GetRequiredService<SportClubDbContext>(), stoppingToken);
                if (sent > 0) _logger.LogInformation("Sent {Count} notifications.", sent);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogError(e, "Sending notifications failed; trying again in a minute.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task<int> SendDueAsync(SportClubDbContext db, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var due = await db.Notifications.AsNoTracking()
            .Where(n => n.Status == NotificationStatus.Pending && n.ScheduledAt <= now)
            .OrderBy(n => n.ScheduledAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        var sent = 0;
        foreach (var notification in due)
        {
            var attempt = notification.Attempts + 1;
            var claimed = await db.Notifications
                .Where(n => n.Id == notification.Id && n.Status == NotificationStatus.Pending && n.Attempts == notification.Attempts)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.Attempts, attempt).SetProperty(n => n.UpdatedAt, DateTime.UtcNow), cancellationToken);
            if (claimed == 0) continue;

            try
            {
                await _sender.SendAsync(notification, cancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogWarning(e, "Notification {Id} not delivered (attempt {Attempt} of {Max}).", notification.Id, attempt, MaxAttempts);
                if (attempt >= MaxAttempts) await MarkAsync(db, notification.Id, NotificationStatus.Failed, null, cancellationToken);
                continue;
            }
            await MarkAsync(db, notification.Id, NotificationStatus.Sent, DateTime.UtcNow, cancellationToken);
            sent++;
        }
        return sent;
    }

    // Only while still PENDING: a reminder cancelled meanwhile stays CANCELLED.
    private static Task MarkAsync(SportClubDbContext db, Guid id, NotificationStatus status, DateTime? sentAt, CancellationToken cancellationToken) =>
        db.Notifications
            .Where(n => n.Id == id && n.Status == NotificationStatus.Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.Status, status)
                .SetProperty(n => n.SentAt, sentAt)
                .SetProperty(n => n.UpdatedAt, DateTime.UtcNow), cancellationToken);
}
