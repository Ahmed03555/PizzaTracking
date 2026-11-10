using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace PizzaTracking.WebAPI.Middleware;

/// <summary>
/// Tracks SLOW HTTP endpoints. Every request above the threshold:
/// - gets "http.slow=true" on its OpenTelemetry span (filter in Jaeger: http.slow=true),
/// - increments the "pizzatracking.http.slow_requests" counter (alert in Grafana),
/// - writes a warning log with route + duration.
/// Also adds "Server-Timing" so the browser DevTools show the backend time.
/// </summary>
internal sealed class SlowRequestMiddleware(RequestDelegate next, ILogger<SlowRequestMiddleware> logger, IConfiguration configuration)
{
    public const string MeterName = "PizzaTracking.WebAPI";

    private static readonly Meter Meter = new(MeterName);
    private static readonly Counter<long> SlowRequests =
        Meter.CreateCounter<long>("pizzatracking.http.slow_requests", description: "HTTP requests above the slow threshold");

    private readonly double _thresholdMs = configuration.GetValue("Performance:SlowRequestThresholdMs", 500d);

    public async Task InvokeAsync(HttpContext context)
    {
        var startedAt = Stopwatch.GetTimestamp();

        context.Response.OnStarting(() =>
        {
            var ms = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            context.Response.Headers["Server-Timing"] = $"app;dur={ms:0.0}";
            return Task.CompletedTask;
        });

        await next(context);

        var elapsedMs = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
        if (elapsedMs < _thresholdMs || context.WebSockets.IsWebSocketRequest)
            return;

        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? context.Request.Path.Value ?? "unknown";

        Activity.Current?.SetTag("http.slow", true);
        SlowRequests.Add(1, new KeyValuePair<string, object?>("http.route", route));
        logger.LogWarning("Slow HTTP {Method} {Route} → {StatusCode} in {ElapsedMs:0} ms",
            context.Request.Method, route, context.Response.StatusCode, elapsedMs);
    }
}
