using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace ModulesRegistry.Data.Resilience;

/// <summary>
/// Retries opening a connection to the database after a transient failure, with SqlClient's configurable retry logic
/// (decided 2026-12-10, after a request failed when the login handshake to Azure SQL timed out twice).
/// </summary>
/// <remarks>
/// <para>
/// Only the opening of a connection is retried, never a command: a retried open repeats nothing, while EF Core's retrying
/// execution strategy (<c>EnableRetryOnFailure</c>) doesn't allow the transactions the app starts itself
/// (<see cref="ChangeTracking.ChangeLogInterceptor"/> begins one in every logged save), and a retried command could do its
/// work twice.
/// </para>
/// <para>
/// The errors retried are SqlClient's built-in transient errors and the timeouts of opening (<see cref="TimeoutErrors"/>),
/// which the built-in list leaves out because a timed-out <em>command</em> isn't always safe to repeat. With the default
/// connect timeout of 15 seconds, all <see cref="NumberOfTries"/> attempts take at most about a minute; then the failure
/// goes on to the caller, and the user is told that the database didn't answer (<see cref="DatabaseUnavailable"/>).
/// Each retry is logged as a warning (<see cref="ConnectionRetryLog"/>).
/// </para>
/// </remarks>
public sealed class ConnectionRetryInterceptor(ILogger<ConnectionRetryInterceptor> logger) : DbConnectionInterceptor
{
    /// <summary>Attempts to open a connection, the first one included.</summary>
    public const int NumberOfTries = 4;

    /// <summary>SqlClient's timeout (-2) and the operating system's wait timeout (258) of a login handshake.</summary>
    public static readonly IReadOnlyList<int> TimeoutErrors = [-2, 258];

    private static readonly SqlRetryLogicOption Options = new()
    {
        NumberOfTries = NumberOfTries,
        DeltaTime = TimeSpan.FromSeconds(1),
        MaxTimeInterval = TimeSpan.FromSeconds(10),
        TransientErrors = [.. SqlConfigurableRetryFactory.BaselineTransientErrors, .. TimeoutErrors],
    };

    public override DbConnection ConnectionCreated(ConnectionCreatedEventData eventData, DbConnection result)
    {
        // A provider of its own for each connection: a provider keeps the state of the retries it is doing.
        if (result is SqlConnection connection)
        {
            var provider = SqlConfigurableRetryFactory.CreateExponentialRetryProvider(Options);
            provider.Retrying += LogRetry;
            connection.RetryLogicProvider = provider;
        }
        return result;
    }

    private void LogRetry(object? sender, SqlRetryingEventArgs e) =>
        logger.ConnectionRetried((e.Exceptions.LastOrDefault() as SqlException)?.Number, e.RetryCount, NumberOfTries - 1, (long)e.Delay.TotalMilliseconds);
}
