using PizzaTracking.Application.Common.Interfaces;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace PizzaTracking.Infrastructure.BackgroundJobs;

/// <summary>
/// Hosted service that drains the queue with a few parallel workers.
/// Each job gets its OWN DI scope (fresh DbContext) and a hard timeout,
/// and a failing job is logged without killing the worker.
/// </summary>
internal sealed class BackgroundJobWorker(
    BackgroundTaskQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<BackgroundJobWorker> logger) : BackgroundService
{
    public static readonly ActivitySource ActivitySource = new("PizzaTracking.BackgroundJobs");

    private static readonly TimeSpan JobTimeout = TimeSpan.FromMinutes(2);
    private static readonly int WorkerCount = Math.Clamp(Environment.ProcessorCount, 2, 4);

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(Enumerable.Range(0, WorkerCount)
            .SelectMany(_ => new[] { RunWorkerAsync(JobLane.Fast, stoppingToken), RunWorkerAsync(JobLane.Slow, stoppingToken) }));

    private async Task RunWorkerAsync(JobLane lane, CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var item in queue.DequeueAllAsync(lane, stoppingToken))
                await ExecuteJobAsync(item, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // graceful shutdown
        }
    }

    private async Task ExecuteJobAsync(BackgroundWorkItem item, CancellationToken stoppingToken)
    {
        using var activity = ActivitySource.StartActivity($"job {item.Name}");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        timeout.CancelAfter(JobTimeout);

        var startedAt = Stopwatch.GetTimestamp();
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await item.Work(scope.ServiceProvider, timeout.Token);

            logger.LogDebug("Background job {JobName} finished in {ElapsedMs:0} ms",
                item.Name, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            logger.LogError(ex, "Background job {JobName} failed", item.Name);
        }
    }
}
