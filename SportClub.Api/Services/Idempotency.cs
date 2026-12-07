using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SportClub.Api.Auth;
using SportClub.Domain.Entities;
using SportClub.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace SportClub.Api.Services;

// [Idempotent] on a POST: a request sent again with the same Idempotency-Key gets the first
// answer back instead of a second booking (docs/API.md §1). Without the header the request
// runs as usual. Only successful answers are kept, so a request that failed can be retried.
public class IdempotentAttribute : TypeFilterAttribute
{
    public IdempotentAttribute() : base(typeof(IdempotencyFilter))
    {
    }
}

public class IdempotencyFilter : IAsyncActionFilter
{
    public const string Header = "Idempotency-Key";
    public const string ReplayedHeader = "Idempotency-Replayed";
    private const int MaxKeyLength = 100;
    private static readonly TimeSpan KeepFor = TimeSpan.FromHours(24);

    private readonly SportClubDbContext _db;
    private readonly CurrentUser _caller;
    private readonly JsonSerializerOptions _json;

    public IdempotencyFilter(SportClubDbContext db, CurrentUser caller, IOptions<JsonOptions> json)
    {
        _db = db;
        _caller = caller;
        _json = json.Value.JsonSerializerOptions;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var key = context.HttpContext.Request.Headers[Header].ToString();
        if (string.IsNullOrEmpty(key))
        {
            await next();
            return;
        }
        if (key.Length > MaxKeyLength || key.Any(c => c < 0x21 || c > 0x7E)) throw Errors.IdempotencyKeyInvalid(MaxKeyLength);

        var userId = _caller.Id;
        var now = DateTime.UtcNow;
        var hash = RequestHash(context);

        var existing = await _db.IdempotencyKeys.AsNoTracking().FirstOrDefaultAsync(k => k.UserId == userId && k.IdemKey == key);
        if (existing != null && existing.ExpiresAt <= now)
        {
            await Rows(userId, key).ExecuteDeleteAsync();
            existing = null;
        }
        if (existing != null)
        {
            if (existing.RequestHash != hash) throw Errors.IdempotencyKeyReused(key);
            if (existing.ResponseStatus == null) throw Errors.IdempotencyInProgress();

            context.HttpContext.Response.Headers[ReplayedHeader] = "true";
            context.Result = new ContentResult
            {
                StatusCode = existing.ResponseStatus,
                Content = existing.ResponseBody,
                ContentType = "application/json; charset=utf-8"
            };
            return;
        }

        // Claimed before the work starts: a second request with the key arriving meanwhile
        // finds the row (or loses on the primary key) and is told to wait.
        try
        {
            await Rows(userId, key).ExecuteDeleteAsync(); // nothing, or an expired row of the same key
            _db.IdempotencyKeys.Add(new IdempotencyKey
            {
                UserId = userId, IdemKey = key, RequestHash = hash, ExpiresAt = now + KeepFor, CreatedAt = now
            });
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation("PRIMARY"))
        {
            throw Errors.IdempotencyInProgress();
        }
        finally
        {
            _db.ChangeTracker.Clear();
        }

        var executed = await next();

        if (executed.Exception == null && executed.Result is ObjectResult { Value: var value } result
            && (result.StatusCode ?? StatusCodes.Status200OK) is >= 200 and < 300)
        {
            var status = result.StatusCode ?? StatusCodes.Status200OK;
            var body = JsonSerializer.Serialize(value, value?.GetType() ?? typeof(object), _json);
            await Rows(userId, key).ExecuteUpdateAsync(s => s
                .SetProperty(k => k.ResponseStatus, status)
                .SetProperty(k => k.ResponseBody, body));
        }
        else
        {
            await Rows(userId, key).ExecuteDeleteAsync();
        }
    }

    private IQueryable<IdempotencyKey> Rows(Guid userId, string key) =>
        _db.IdempotencyKeys.Where(k => k.UserId == userId && k.IdemKey == key);

    // The same key with another body is a different request (422), not a retry.
    private string RequestHash(ActionExecutingContext context)
    {
        var request = context.HttpContext.Request;
        var text = $"{request.Method} {request.Path}\n{JsonSerializer.Serialize(context.ActionArguments, _json)}";
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}

// Deletes kept answers past their 24 hours, once a day (docs/API.md §10). An expired key is
// already ignored when it is used again; this only keeps the table small.
public class IdempotencyCleanupJob : BackgroundService
{
    private static readonly TimeSpan Every = TimeSpan.FromDays(1);

    private readonly IServiceProvider _services;
    private readonly ILogger<IdempotencyCleanupJob> _logger;

    public IdempotencyCleanupJob(IServiceProvider services, ILogger<IdempotencyCleanupJob> logger)
    {
        _services = services;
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
                var db = scope.ServiceProvider.GetRequiredService<SportClubDbContext>();
                var now = DateTime.UtcNow;
                var deleted = await db.IdempotencyKeys.Where(k => k.ExpiresAt < now).ExecuteDeleteAsync(stoppingToken);
                if (deleted > 0) _logger.LogInformation("Deleted {Count} expired idempotency keys.", deleted);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogError(e, "Deleting expired idempotency keys failed; trying again tomorrow.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
