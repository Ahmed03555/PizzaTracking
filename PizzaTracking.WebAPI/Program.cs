using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using PizzaTracking.Application;
using PizzaTracking.Infrastructure;
using PizzaTracking.Infrastructure.Persistence;
using PizzaTracking.WebAPI.Extensions;
using PizzaTracking.WebAPI.Middleware;
using PizzaTracking.WebAPI.Realtime;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);

// ---------------- Services (composition root) ----------------
builder.Services
    .AddApplication()                                   // CQRS + MediatR + behaviors + validators
    .AddInfrastructure(builder.Configuration)           // EF (pooled) + Redis/HybridCache + jobs + identity
    .AddPresentation()                                  // controllers, JSON, ProblemDetails, current user
    .AddJwtAuthentication(builder.Configuration)
    .AddRealtime(builder.Configuration)                 // SignalR + Redis backplane
    .AddCompression()                                   // Brotli + Gzip
    .AddRateLimits()
    .AddCorsPolicy(builder.Configuration)
    .AddLoadBalancerSupport()                           // X-Forwarded-* from nginx
    .AddHealth(builder.Configuration)
    .AddSwaggerDocs();

builder.AddObservability();                             // OpenTelemetry traces / metrics / logs

var app = builder.Build();

// Refuse to run production with the sample / development JWT key that is public on GitHub.
var jwtKey = app.Configuration["Jwt:Key"] ?? string.Empty;
if (app.Environment.IsProduction() &&
    (jwtKey.StartsWith("DEV-ONLY", StringComparison.Ordinal) || jwtKey.StartsWith("change-me", StringComparison.Ordinal)))
    throw new InvalidOperationException("Set a real Jwt:Key for production.");

// ---------------- Database (migrate + seed when enabled) ----------------
await DatabaseInitializer.InitializeAsync(app.Services);

// ---------------- HTTP pipeline (order matters) ----------------
app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseMiddleware<SlowRequestMiddleware>();
app.UseResponseCompression();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue("Swagger:Enabled", false))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}

// Static files (pizza images). Versioned file names → cache for 1 year ("immutable"):
// browsers and the CDN never ask again; a new upload gets a new name.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
        ctx.Context.Response.Headers.CacheControl = "public,max-age=31536000,immutable"
});

app.UseCors(ApiServiceCollectionExtensions.CorsPolicy);
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
app.MapHub<OrderTrackingHub>(OrderTrackingHub.Route);

// Liveness: process is up. Readiness: SQL (+ Redis) reachable → load balancer routes traffic.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });

app.Run();

/// <summary>Exposed for WebApplicationFactory integration tests.</summary>
public partial class Program { }
