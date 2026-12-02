namespace ModulesRegistry.Services.Scheduling;

/// <summary>
/// Work that runs on a schedule, such as a cleanup, run by <see cref="ScheduledTaskRunner"/>. Register each task as scoped
/// (<c>AddScoped&lt;IScheduledTask, XxxTask&gt;()</c>); each run of the runner gets its own scope.
/// </summary>
public interface IScheduledTask
{
    /// <summary>A unique name that never changes: the task's runs are stored under it (<see cref="ScheduledTaskRun"/>).</summary>
    string Name { get; }

    TaskSchedule Schedule { get; }

    /// <summary>Also run when the app stops, for a task that saves what is held in memory.</summary>
    bool RunsAtShutdown => false;

    /// <summary>Does the work.</summary>
    /// <returns>A short summary in English for the log, such as "3 old meetings removed"; never personal data.</returns>
    Task<string> RunAsync(CancellationToken cancellationToken);
}