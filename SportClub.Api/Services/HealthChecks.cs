using System.Text.Json;
using SportClub.Infrastructure;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace SportClub.Api.Services;

// Readiness: the API can only do its work when it reaches MySQL.
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly SportClubDbContext _context;

    public DatabaseHealthCheck(SportClubDbContext context)
    {
        _context = context;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await _context.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy();
}

public static class HealthResponse
{
    public const string ReadyTag = "ready";

    // { "status": "Healthy", "checks": { "database": "Healthy" } }: the endpoints are
    // anonymous, so no exception text, versions or connection details.
    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsync(JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(e => e.Key, e => e.Value.Status.ToString())
        }));
    }
}
