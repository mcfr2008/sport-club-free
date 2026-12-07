using SportClub.Api.Interfaces;
using SportClub.Domain.Entities;
using SportClub.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Api.Services;

// The first admin. Sign-up only ever makes customers, and only an admin can make an admin,
// so a new database needs one from outside: Bootstrap:AdminUsername / AdminPassword (in
// docker compose, ADMIN_USERNAME / ADMIN_PASSWORD of .env). Nothing happens once any admin
// exists, so a changed password in the configuration never overwrites the real one.
public class AdminBootstrapper : IHostedService
{
    private readonly IServiceProvider _services;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdminBootstrapper> _logger;

    public AdminBootstrapper(IServiceProvider services, IConfiguration configuration, ILogger<AdminBootstrapper> logger)
    {
        _services = services;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var username = _configuration["Bootstrap:AdminUsername"];
        var password = _configuration["Bootstrap:AdminPassword"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)) return;

        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SportClubDbContext>();
        if (await db.UserRoles.AnyAsync(r => r.Role == Role.Admin, cancellationToken)) return;

        var users = scope.ServiceProvider.GetRequiredService<IUserService>();
        await users.AddAsync(
            new RegisterRequest { Username = username, Password = password, DisplayName = "Administrator" },
            [Role.Owner, Role.Admin, Role.Staff], grantedBy: null);
        _logger.LogWarning("Created the first admin {Username}. Sign in and change its password.", username);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
