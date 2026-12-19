using Microsoft.Extensions.Logging;

namespace ModulesRegistry.Data.Resilience;

/// <summary>
/// Retries of opening a connection to the database (<see cref="ConnectionRetryInterceptor"/>), event ids 7000–7999. Without
/// them a retry that succeeds is only seen as a slow page.
/// </summary>
public static partial class ConnectionRetryLog
{
    public const int ConnectionRetriedEventId = 7001;

    [LoggerMessage(EventId = ConnectionRetriedEventId, Level = LogLevel.Warning,
        Message = "Opening a connection to the database failed with error {ErrorNumber}; retry {Retry} of {MaxRetries} in {DelayMs} ms")]
    public static partial void ConnectionRetried(this ILogger logger, int? errorNumber, int retry, int maxRetries, long delayMs);
}
