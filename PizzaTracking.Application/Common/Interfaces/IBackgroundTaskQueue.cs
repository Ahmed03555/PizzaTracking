namespace PizzaTracking.Application.Common.Interfaces;

/// <summary>
/// Moves slow / non-critical work OUT of the HTTP request (image conversion, geocoding,
/// notifications, throttled DB writes). The request returns immediately; a hosted worker
/// processes the queue with its own DI scope.
/// </summary>
public interface IBackgroundTaskQueue
{
    ValueTask QueueAsync(
        string jobName,
        Func<IServiceProvider, CancellationToken, Task> work,
        CancellationToken cancellationToken = default);
}
