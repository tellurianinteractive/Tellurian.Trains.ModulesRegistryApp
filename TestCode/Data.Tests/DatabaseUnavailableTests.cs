using System.ComponentModel;
using Microsoft.EntityFrameworkCore.Storage;
using ModulesRegistry.Data.Resilience;

namespace ModulesRegistry.Data.Tests;

/// <summary>Which failures mean that the database didn't answer, so that the user is told to try again (status 503).</summary>
[TestClass]
public sealed class DatabaseUnavailableTests
{
    [TestMethod]
    public void TimeoutsAndGivenUpRetriesAreUnanswered()
    {
        Assert.IsTrue(DatabaseUnavailable.Is(new Win32Exception(258)), "The login handshake timed out.");
        Assert.IsTrue(DatabaseUnavailable.Is(new TimeoutException()));
        Assert.IsTrue(DatabaseUnavailable.Is(new RetryLimitExceededException("Gave up")));
    }

    [TestMethod]
    public void AWrappedTimeoutIsUnanswered()
    {
        Assert.IsTrue(DatabaseUnavailable.Is(new InvalidOperationException("Opening failed", new Win32Exception(258))));
        Assert.IsTrue(DatabaseUnavailable.Is(new AggregateException(new InvalidOperationException("First"), new TimeoutException())), "The retries' exceptions together.");
    }

    [TestMethod]
    public void OtherFailuresAreNot()
    {
        Assert.IsFalse(DatabaseUnavailable.Is(null));
        Assert.IsFalse(DatabaseUnavailable.Is(new InvalidOperationException("A bug")));
        Assert.IsFalse(DatabaseUnavailable.Is(new Win32Exception(5)), "Access denied.");
        Assert.IsFalse(DatabaseUnavailable.Is(new AggregateException(new ArgumentException())));
    }
}
