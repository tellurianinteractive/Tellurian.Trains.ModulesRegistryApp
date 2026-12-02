using Microsoft.Extensions.Logging;

namespace ModulesRegistry.Services.Diagnostics;

/// <summary>
/// Scheduled tasks (<c>ScheduledTaskRunner</c>), event ids 5000–5999: start and completion are Information, failures Error.
/// </summary>
public static partial class ScheduledTaskLog
{
    public const int TaskStartedEventId = 5001;
    public const int TaskCompletedEventId = 5002;
    public const int TaskFailedEventId = 5003;
    public const int RunFailedEventId = 5004;

    [LoggerMessage(EventId = TaskStartedEventId, Level = LogLevel.Information, Message = "Scheduled task {TaskName} started")]
    public static partial void TaskStarted(this ILogger logger, string taskName);

    [LoggerMessage(EventId = TaskCompletedEventId, Level = LogLevel.Information, Message = "Scheduled task {TaskName} completed in {DurationMs} ms: {Summary}")]
    public static partial void TaskCompleted(this ILogger logger, string taskName, long durationMs, string summary);

    [LoggerMessage(EventId = TaskFailedEventId, Level = LogLevel.Error, Message = "Scheduled task {TaskName} failed")]
    public static partial void TaskFailed(this ILogger logger, Exception exception, string taskName);

    /// <summary>The scheduled tasks couldn't be run at all, for example when the database can't be reached.</summary>
    [LoggerMessage(EventId = RunFailedEventId, Level = LogLevel.Error, Message = "Running the scheduled tasks failed")]
    public static partial void RunFailed(this ILogger logger, Exception exception);
}