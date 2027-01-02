using System.Threading.Channels;
using PizzaTracking.Application.Common.Interfaces;

namespace PizzaTracking.Infrastructure.BackgroundJobs;

internal sealed record BackgroundWorkItem(string Name, Func<IServiceProvider, CancellationToken, Task> Work);

/// <summary>
/// In-process job queue built on System.Threading.Channels (lock-free, allocation-light).
/// Bounded: if 10,000 jobs are waiting, producers wait instead of exhausting memory.
/// For durable / cross-instance jobs swap this class for Hangfire or a message broker -
/// handlers only know <see cref="IBackgroundTaskQueue"/>.
/// </summary>
internal sealed class BackgroundTaskQueue : IBackgroundTaskQueue
{
    private readonly Channel<BackgroundWorkItem> _fast = Create();
    private readonly Channel<BackgroundWorkItem> _slow = Create();

    private static Channel<BackgroundWorkItem> Create() =>
        Channel.CreateBounded<BackgroundWorkItem>(new BoundedChannelOptions(10_000)
        {
            FullMode = BoundedChannelFullMode.Wait // back-pressure instead of silently losing jobs
        });

    public ValueTask QueueAsync(
        string jobName,
        Func<IServiceProvider, CancellationToken, Task> work,
        CancellationToken cancellationToken = default,
        JobLane lane = JobLane.Fast)
    {
        ArgumentNullException.ThrowIfNull(work);
        var channel = lane == JobLane.Slow ? _slow : _fast;
        return channel.Writer.WriteAsync(new BackgroundWorkItem(jobName, work), cancellationToken);
    }

    public IAsyncEnumerable<BackgroundWorkItem> DequeueAllAsync(JobLane lane, CancellationToken cancellationToken) =>
        (lane == JobLane.Slow ? _slow : _fast).Reader.ReadAllAsync(cancellationToken);
}
