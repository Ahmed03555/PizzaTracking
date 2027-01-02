using PizzaTracking.Domain.Insights;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Infrastructure.BackgroundJobs;
using PizzaTracking.Infrastructure.Caching;
using PizzaTracking.Infrastructure.ExternalServices;
using PizzaTracking.Infrastructure.Identity;
using PizzaTracking.Infrastructure.Images;
using PizzaTracking.Infrastructure.Persistence;

namespace PizzaTracking.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddPersistence(configuration)
            .AddCaching(configuration)
            .AddIdentityServices(configuration)
            .AddBackgroundJobs()
            .AddExternalServices(configuration)
            .AddStorage(configuration);

        return services;
    }

    /// <summary>
    /// SQL Server with:
    /// - ADO.NET CONNECTION POOLING (Min/Max Pool Size) → TCP connections are reused, not reopened.
    /// - DbContext POOLING (AddPooledDbContextFactory) → DbContext objects are reused, not re-allocated.
    /// - Retry on transient errors, command timeout, batched SaveChanges.
    /// </summary>
    private static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = BuildConnectionString(
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is missing."));

        services.AddPooledDbContextFactory<AppDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
                sql.CommandTimeout(30);
                sql.MaxBatchSize(100);
                sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
            });

            // Tracking stays ON globally because commands need it; every query handler opts out
            // explicitly with AsNoTracking() (CQRS: reads never pay the change-tracker cost).
        }, poolSize: 256);

        // Scoped AppDbContext rented from the pool (returned on dispose at the end of the request).
        services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        return services;
    }

    private static string BuildConnectionString(string raw)
    {
        var builder = new SqlConnectionStringBuilder(raw)
        {
            Pooling = true,
            MultipleActiveResultSets = false, // MARS adds overhead; we never need it
            ApplicationName = "PizzaTracking.API"
        };

        // Respect explicit values from configuration, otherwise use sensible defaults.
        if (!raw.Contains("Min Pool Size", StringComparison.OrdinalIgnoreCase)) builder.MinPoolSize = 5;
        if (!raw.Contains("Max Pool Size", StringComparison.OrdinalIgnoreCase)) builder.MaxPoolSize = 200;
        if (!raw.Contains("Connect Timeout", StringComparison.OrdinalIgnoreCase)) builder.ConnectTimeout = 15;

        return builder.ConnectionString;
    }

    /// <summary>HybridCache (L1 memory + L2 Redis). Redis is optional → app still runs without it.</summary>
    private static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration configuration)
    {
        var redis = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redis))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redis;
                options.InstanceName = "pizzatracking:";
            });
        }
        else
        {
            services.AddDistributedMemoryCache(); // single instance / local dev only
        }

        services.AddHybridCache(options =>
        {
            options.MaximumPayloadBytes = 1024 * 1024; // 1 MB per entry
            options.DefaultEntryOptions = new()
            {
                Expiration = TimeSpan.FromMinutes(10),
                LocalCacheExpiration = TimeSpan.FromMinutes(1)
            };
        });

        services.AddSingleton<ICacheService, HybridCacheService>();
        services.AddSingleton<IDriverLocationStore, DistributedDriverLocationStore>();
        return services;
    }

    private static IServiceCollection AddIdentityServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart(); // fail fast if the JWT key is missing

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddSingleton<ITokenService, TokenService>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddSingleton<ITrackingLinkService, TrackingLinkService>();

        var zoneId = configuration["Restaurant:TimeZoneId"] ?? "Africa/Cairo";
        services.AddSingleton(new RestaurantClock(TimeZoneInfo.FindSystemTimeZoneById(zoneId))); // bad id = fail at startup
        return services;
    }

    private static IServiceCollection AddBackgroundJobs(this IServiceCollection services)
    {
        services.AddSingleton<BackgroundTaskQueue>();
        services.AddSingleton<IBackgroundTaskQueue>(sp => sp.GetRequiredService<BackgroundTaskQueue>());
        services.AddHostedService<BackgroundJobWorker>();
        return services;
    }

    /// <summary>External HTTP APIs ALWAYS get timeouts + retry + circuit breaker.</summary>
    private static IServiceCollection AddExternalServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GeocodingOptions>(configuration.GetSection(GeocodingOptions.SectionName));
        var geo = configuration.GetSection(GeocodingOptions.SectionName).Get<GeocodingOptions>() ?? new GeocodingOptions();

        services
            .AddHttpClient<IGeocodingService, NominatimGeocodingService>(client =>
            {
                client.BaseAddress = new Uri(geo.BaseUrl);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("PizzaTracking/1.0 (+https://github.com/Ahmed03555/PizzaTracking)");
                // Outer safety net; the resilience pipeline below has the real (shorter) timeouts.
                client.Timeout = TimeSpan.FromSeconds(geo.TotalTimeoutSeconds + 2);
            })
            .AddStandardResilienceHandler(options =>
            {
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(geo.AttemptTimeoutSeconds);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(geo.TotalTimeoutSeconds);
                options.Retry.MaxRetryAttempts = 2;
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(Math.Max(30, geo.AttemptTimeoutSeconds * 2));
            });

        return services;
    }

    private static IServiceCollection AddStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.AddSingleton<IAssetUrlResolver, AssetUrlResolver>();
        services.AddSingleton<IImageService, SkiaImageService>();
        return services;
    }
}
