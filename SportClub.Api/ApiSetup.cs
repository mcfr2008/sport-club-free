using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Asp.Versioning;
using SportClub.Api.Auth;
using SportClub.Api.Interfaces;
using SportClub.Domain.Entities;
using SportClub.Domain.Identity;
using SportClub.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace SportClub.Api;

// What the API is set up with, in one place (the counterpart of mcfr2008/ecosystem's
// AddSharedApi / UseSharedApi, with MySQL and a login of its own).
public static class ApiSetup
{
    private const string FrontendCorsPolicy = "Frontend";

    // Signing in, signing up, refreshing and changing one's password: per address (RateLimits).
    public const string AuthRateLimit = "auth";

    public static WebApplicationBuilder AddSportClubApi(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        var configuration = builder.Configuration;

        // JSON: camelCase (the default), enums in SNAKE_CASE, the same as in the database.
        services.AddControllers(o => o.ModelBinderProviders.Insert(0, new EnumModelBinderProvider()))
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper)));
        services.AddSingleton(new ErrorCatalog(Errors.All));
        services.AddHttpContextAccessor();

        AddDatabase(services, configuration);
        AddDocsAndErrors(services);
        AddSecurity(services, configuration);

        services.AddScoped<CurrentUser>();
        services.AddSingleton<TokenService>();
        services.AddSingleton<LoginLockout>();
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<AuditWriter>();
        services.AddScoped<VenueAccess>();
        services.AddScoped<NotificationWriter>();
        services.AddScoped<IdempotencyFilter>();
        services.AddScoped<BookingPlanner>();
        services.AddScoped<BookingFactory>();
        services.AddScoped<IVenueService, VenueService>();
        services.AddScoped<IFieldService, FieldService>();
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<PaymentLedger>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<SlotConflicts>();
        services.AddScoped<ICalendarService, CalendarService>();
        services.AddScoped<IReportService, ReportService>();
        services.Configure<UploadOptions>(configuration.GetSection(UploadOptions.Section));
        services.AddSingleton<UploadStore>();
        services.AddHostedService<AdminBootstrapper>();
        services.AddSingleton<INotificationSender, LogNotificationSender>();
        services.AddHostedService<NotificationJob>();
        services.AddHostedService<IdempotencyCleanupJob>();

        return builder;
    }

    private static void AddDatabase(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is not set (ConnectionStrings__Default).");
        // A fixed server version: AutoDetect would open a connection while the app starts,
        // and fail the start whenever MySQL is a few seconds late.
        var serverVersion = new MySqlServerVersion(new Version(configuration["Database:ServerVersion"] ?? "8.4.0"));

        services.AddDbContext<SportClubDbContext>(options => options
            .UseMySql(connectionString, serverVersion)
            // Tables and columns are snake_case in the SQL scripts (users.display_name).
            .UseSnakeCaseNamingConvention());
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: [HealthResponse.ReadyTag]);
    }

    private static void AddDocsAndErrors(IServiceCollection services)
    {
        // Swagger with a Bearer "Authorize" button (Development only, see UseSportClubApi).
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "Bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "The accessToken from POST /api/v1/auth/login."
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document, null)] = new List<string>()
            });
        });

        // Expected errors (ApiException) become ProblemDetails with a "code"; framework errors get one too.
        services.AddExceptionHandler<ApiExceptionHandler>();
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                var extensions = context.ProblemDetails.Extensions;
                if (extensions.ContainsKey("code")) return;

                extensions["code"] = context.ProblemDetails switch
                {
                    Microsoft.AspNetCore.Mvc.ValidationProblemDetails => CommonErrors.ValidationFailed.Code,
                    { Status: StatusCodes.Status401Unauthorized } => CommonErrors.Unauthorized.Code,
                    { Status: StatusCodes.Status403Forbidden } => CommonErrors.Forbidden.Code,
                    { Status: StatusCodes.Status404NotFound } => CommonErrors.NotFoundDef.Code,
                    { Status: >= 500 } => CommonErrors.InternalError.Code,
                    { Status: var status } => $"HTTP_{status}"
                };
            };
        });

        // Routes are /api/v1/...; a breaking change goes into a new version.
        services.AddApiVersioning(options =>
            {
                options.DefaultApiVersion = new ApiVersion(1, 0);
                options.ReportApiVersions = true;
                options.ApiVersionReader = new UrlSegmentApiVersionReader();
            })
            .AddMvc()
            .AddApiExplorer(options =>
            {
                options.GroupNameFormat = "'v'VVV";
                options.SubstituteApiVersionInUrl = true;
            });
    }

    private static void AddSecurity(IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
        jwt.EnsureValid();
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.Section));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Claims keep the names they were signed with ("sub", "role"), not .NET's long URIs.
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    NameClaimType = TokenClaims.Name,
                    RoleClaimType = TokenClaims.Role,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        // Secure by default: every endpoint needs a login unless it says [AllowAnonymous].
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        });

        // A browser client calls the API directly; its origins are listed in configuration.
        var corsOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy => policy
            .WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("Location", "ETag", "api-supported-versions", "Content-Disposition", IdempotencyFilter.ReplayedHeader)));

        // The login lockout (LoginLockout) doesn't stop trying a few passwords on many
        // accounts (phone numbers are easy to guess): so many tries a minute from one address.
        // Behind a proxy (Caddy), the address is the proxy's unless it is listed in
        // ForwardedHeaders:KnownProxies, whose X-Forwarded-For is then believed.
        var authPerMinute = configuration.GetValue("RateLimits:AuthPerMinute", 20);
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(AuthRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = authPerMinute, Window = TimeSpan.FromMinutes(1) }));
            options.OnRejected = async (context, _) => await ApiExceptionHandler.WriteAsync(
                context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>(), context.HttpContext, CommonErrors.TooManyRequests());
        });
        // Compose passes an empty value when no proxy is set.
        var proxies = (configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? []).Where(p => p != "");
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
            foreach (var proxy in proxies) options.KnownProxies.Add(IPAddress.Parse(proxy));
        });
    }

    // The request pipeline, in the one order that works. No HTTPS redirection: in Docker the API
    // listens on plain HTTP behind whatever terminates TLS in front of it.
    public static WebApplication UseSportClubApi(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        // Uploaded venue logos are public, at /files, before any sign-in is asked for;
        // one that isn't there is a plain 404 (not the 401 of the sign-in every endpoint asks).
        app.MapWhen(context => context.Request.Path.StartsWithSegments(UploadStore.RequestPath), files =>
        {
            files.UseStaticFiles(app.Services.GetRequiredService<UploadStore>().StaticFiles());
            files.Run(context =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            });
        });
        app.UseForwardedHeaders();
        app.UseCors(FrontendCorsPolicy);
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        // Anonymous and outside /api/v1: probes call these every few seconds. Statuses only.
        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = HealthResponse.WriteAsync
        }).AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(HealthResponse.ReadyTag),
            ResponseWriter = HealthResponse.WriteAsync
        }).AllowAnonymous();

        return app;
    }
}
