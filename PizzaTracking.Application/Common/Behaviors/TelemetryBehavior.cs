using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;
using PizzaTracking.Application.Common.Diagnostics;
using PizzaTracking.Domain.Common;

namespace PizzaTracking.Application.Common.Behaviors;

/// <summary>
/// Outermost pipeline step (Logging + Performance from docs §9 in one place):
/// - opens an OpenTelemetry span per command/query (shows up under the HTTP span in Jaeger),
/// - records duration in a histogram,
/// - flags SLOW requests (warning log + "slow" counter + span tag) so we can find them fast,
/// - logs failures with structured fields (never request bodies → no passwords/tokens in logs).
/// </summary>
internal sealed class TelemetryBehavior<TRequest, TResponse>(ILogger<TelemetryBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // A request slower than this is "slow". 500 ms as recommended in docs §9.
    private const double SlowThresholdMs = 500;

    private static readonly string RequestName = typeof(TRequest).Name;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        using var activity = ApplicationDiagnostics.ActivitySource.StartActivity(RequestName, ActivityKind.Internal);
        activity?.SetTag("mediatr.request", RequestName);

        var startedAt = Stopwatch.GetTimestamp();
        try
        {
            var response = await next();

            var elapsedMs = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            var tags = new KeyValuePair<string, object?>("request", RequestName);
            ApplicationDiagnostics.RequestDuration.Record(elapsedMs, tags);

            if (elapsedMs > SlowThresholdMs)
            {
                ApplicationDiagnostics.SlowRequests.Add(1, tags);
                activity?.SetTag("pizzatracking.slow", true);
                logger.LogWarning("Slow request {RequestName} took {ElapsedMs:0} ms", RequestName, elapsedMs);
            }

            if (response is Result { IsFailure: true } failed)
            {
                ApplicationDiagnostics.FailedRequests.Add(1, tags);
                activity?.SetTag("result.error", failed.Error.Code);
                logger.LogInformation("Request {RequestName} failed with {ErrorCode}: {ErrorMessage}",
                    RequestName, failed.Error.Code, failed.Error.Message);
            }

            return response;
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            logger.LogError(ex, "Request {RequestName} threw an unhandled exception", RequestName);
            throw;
        }
    }
}
