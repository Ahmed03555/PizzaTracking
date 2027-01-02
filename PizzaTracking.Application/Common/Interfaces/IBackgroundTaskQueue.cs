namespace PizzaTracking.Application.Common.Interfaces;

/// <summary>
/// Moves slow / non-critical work OUT of the HTTP request (image conversion, geocoding,
/// notifications, throttled DB writes). The request returns immediately; a hosted worker
/// processes the queue with its own DI scope.
/// </summary>
/// <summary>Slow = external HTTP or CPU heavy work. Each lane has its own workers.</summary>
public enum JobLane { Fast, Slow }

public interface IBackgroundTaskQueue
{
    ValueTask QueueAsync(
        string jobName,
        Func<IServiceProvider, CancellationToken, Task> work,
        CancellationToken cancellationToken = default,
        JobLane lane = JobLane.Fast);
}
