using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModulesRegistry.Services.Diagnostics;

namespace ModulesRegistry.Services.Scheduling;

/// <summary>
/// Runs the scheduled tasks (<see cref="IScheduledTask"/>) that are due, called regularly by the app's background service. When each
/// task last ran is stored in the database (<see cref="ScheduledTaskRun"/>), so a task that was due while the app slept runs once
/// when it wakes. Each task's start, completion with its summary, or failure is logged (<see cref="ScheduledTaskLog"/>).
/// </summary>
/// <remarks>
/// A task is due when it hasn't completed since its <see cref="TaskSchedule.LatestDueTime"/>, or has never run. A failed or interrupted
/// run is tried again after <see cref="RetryAfter"/>, so a failing task doesn't fill the log. One run at a time: the app runs as one
/// instance. A singleton; the tasks and the database context come from a scope per run.
/// </remarks>
public sealed class ScheduledTaskRunner(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<ScheduledTaskRunner> logger)
{
    public static readonly TimeSpan RetryAfter = TimeSpan.FromHours(1);
    private readonly SemaphoreSlim _lock = new(1, 1);

    /// <returns>The number of tasks that ran.</returns>
    public Task<int> RunDueTasksAsync(CancellationToken cancellationToken) => RunAsync(atShutdown: false, cancellationToken);

    /// <summary>Runs the tasks that also run when the app stops (<see cref="IScheduledTask.RunsAtShutdown"/>), due or not.</summary>
    /// <returns>The number of tasks that ran.</returns>
    public Task<int> RunShutdownTasksAsync(CancellationToken cancellationToken) => RunAsync(atShutdown: true, cancellationToken);

    internal static bool IsDue(TaskSchedule schedule, ScheduledTaskRun? run, DateTimeOffset now)
    {
        if (run is null) return true;
        var due = schedule.LatestDueTime(now);
        if (run.LastCompletedAt >= due) return false;
        return run.LastStartedAt is not { } started || started < due || started <= now - RetryAfter;
    }

    private async Task<int> RunAsync(bool atShutdown, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var tasks = scope.ServiceProvider.GetServices<IScheduledTask>();
            var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<ModulesDbContext>>();
            await using var dbContext = await factory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
            var runs = await dbContext.ScheduledTaskRuns.ToDictionaryAsync(r => r.Name, cancellationToken).ConfigureAwait(false);
            var count = 0;
            foreach (var task in tasks)
            {
                runs.TryGetValue(task.Name, out var run);
                if (atShutdown ? !task.RunsAtShutdown : !IsDue(task.Schedule, run, timeProvider.GetUtcNow())) continue;
                if (run is null)
                {
                    run = new ScheduledTaskRun { Name = task.Name };
                    dbContext.ScheduledTaskRuns.Add(run);
                    runs.Add(run.Name, run);
                }
                await RunTaskAsync(task, run, dbContext, cancellationToken).ConfigureAwait(false);
                count++;
            }
            return count;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task RunTaskAsync(IScheduledTask task, ScheduledTaskRun run, ModulesDbContext dbContext, CancellationToken cancellationToken)
    {
        var startedAt = timeProvider.GetUtcNow();
        run.LastStartedAt = startedAt;
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.TaskStarted(task.Name);
        try
        {
            var summary = await task.RunAsync(cancellationToken).ConfigureAwait(false);
            var completedAt = timeProvider.GetUtcNow();
            run.LastCompletedAt = completedAt;
            run.LastResult = summary.Truncated(ScheduledTaskRunExtensions.LastResultMaxLength);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            logger.TaskCompleted(task.Name, (long)(completedAt - startedAt).TotalMilliseconds, summary);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.TaskFailed(ex, task.Name);
            run.LastResult = $"Failed: {ex.GetType().Name}".Truncated(ScheduledTaskRunExtensions.LastResultMaxLength);
            await dbContext.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
        }
    }
}