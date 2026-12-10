using System.ComponentModel;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Storage;

namespace ModulesRegistry.Data.Resilience;

/// <summary>
/// Tells whether an exception means that the database didn't answer, after the retries of opening a connection
/// (<see cref="ConnectionRetryInterceptor"/>): a transient SQL error, a timeout, or EF Core giving up its retries. The user
/// is then told to try again in a while (status 503) instead of getting the page of an unexpected error.
/// </summary>
public static class DatabaseUnavailable
{
    /// <summary>Whether <paramref name="exception"/>, or an exception it wraps, means that the database didn't answer.</summary>
    public static bool Is(Exception? exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            switch (current)
            {
                case AggregateException aggregate when aggregate.InnerExceptions.Any(Is):
                case SqlException sql when IsUnanswered(sql):
                case Win32Exception { NativeErrorCode: WaitTimeout }:
                case TimeoutException:
                case RetryLimitExceededException:
                    return true;
            }
        }
        return false;
    }

    private const int WaitTimeout = 258;

    private static bool IsUnanswered(SqlException exception) =>
        exception.Errors.Cast<SqlError>().Any(e => ConnectionRetryInterceptor.TimeoutErrors.Contains(e.Number) || SqlConfigurableRetryFactory.BaselineTransientErrors.Contains(e.Number))
        || ConnectionRetryInterceptor.TimeoutErrors.Contains(exception.Number)
        || SqlConfigurableRetryFactory.BaselineTransientErrors.Contains(exception.Number);
}
