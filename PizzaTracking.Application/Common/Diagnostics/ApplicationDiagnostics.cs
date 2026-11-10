using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace PizzaTracking.Application.Common.Diagnostics;

/// <summary>
/// OpenTelemetry-compatible instruments that live in the Application layer.
/// Uses only System.Diagnostics (no OpenTelemetry package here) - the WebAPI layer
/// subscribes to these names and exports them (OTLP → Jaeger / Prometheus / Grafana).
/// </summary>
public static class ApplicationDiagnostics
{
    public const string SourceName = "PizzaTracking.Application";

    public static readonly ActivitySource ActivitySource = new(SourceName);

    private static readonly Meter Meter = new(SourceName);

    /// <summary>Duration of every MediatR request (command/query) in milliseconds.</summary>
    public static readonly Histogram<double> RequestDuration =
        Meter.CreateHistogram<double>("pizzatracking.request.duration", unit: "ms", description: "MediatR request duration");

    /// <summary>Requests slower than the configured threshold → alert on this.</summary>
    public static readonly Counter<long> SlowRequests =
        Meter.CreateCounter<long>("pizzatracking.request.slow", description: "Requests above the slow threshold");

    public static readonly Counter<long> FailedRequests =
        Meter.CreateCounter<long>("pizzatracking.request.failed", description: "Requests that returned a failed Result");

    public static readonly Counter<long> OrdersCreated =
        Meter.CreateCounter<long>("pizzatracking.orders.created", description: "Orders placed");

    public static readonly Counter<long> LocationUpdates =
        Meter.CreateCounter<long>("pizzatracking.driver.location_updates", description: "GPS points received");
}
