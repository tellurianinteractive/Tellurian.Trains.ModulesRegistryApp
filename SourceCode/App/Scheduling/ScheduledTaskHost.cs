using ModulesRegistry.Services.Diagnostics;
using ModulesRegistry.Services.Scheduling;

namespace ModulesRegistry.Scheduling;

/// <summary>
/// Runs the scheduled tasks that are due (<see cref="ScheduledTaskRunner"/>) every <see cref="Interval"/> while the app is awake,
/// the first time <see cref="StartDelay"/> after it started, and the tasks that save what is in memory when it stops.
/// Registered only in production, when <see cref="ScheduledTaskOptions.Enabled"/>.
/// </summary>
/// <remarks>A failure is logged and doesn't stop the app; the tasks are tried again at the next interval.</remarks>
internal sealed class ScheduledTaskHost(ScheduledTaskRunner runner, TimeProvider timeProvider, ILogger<ScheduledTaskHost> logger) : BackgroundService
{
    public static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(StartDelay, timeProvider, stoppingToken);
            using var timer = new PeriodicTimer(Interval, timeProvider);
            do
            {
                await RunAsync(runner.RunDueTasksAsync, stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The app is stopping.
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await RunAsync(runner.RunShutdownTasksAsync, cancellationToken);
    }

    private async Task RunAsync(Func<CancellationToken, Task<int>> run, CancellationToken cancellationToken)
    {
        try
        {
            await run(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.RunFailed(ex);
        }
    }
}