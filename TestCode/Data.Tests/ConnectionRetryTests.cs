using System.Net;
using System.Net.Sockets;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using ModulesRegistry.Data.Resilience;

namespace ModulesRegistry.Data.Tests;

/// <summary>A retried opening of a connection is logged, also when a later attempt succeeds.</summary>
[TestClass]
public sealed class ConnectionRetryTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task ATimedOutOpeningIsLoggedWhenRetried()
    {
        // A server that accepts the connection but never answers the login, so that opening times out.
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        var port = ((IPEndPoint)server.LocalEndpoint).Port;
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        var logger = new RetryLogger(stop.Cancel);
        await using var connection = new SqlConnection($"Server=tcp:127.0.0.1,{port};User ID=test;Password=test;Connect Timeout=1;Pooling=false;Encrypt=false");
        new ConnectionRetryInterceptor(logger).ConnectionCreated(null!, connection);

        // The first log entry cancels the opening, so the test doesn't wait for all attempts.
        try
        {
            await connection.OpenAsync(stop.Token);
            Assert.Fail("The server never answers.");
        }
        catch (Exception ex) when (ex is SqlException or OperationCanceledException or AggregateException) { }

        Assert.HasCount(1, logger.Entries);
        var (level, eventId, values) = logger.Entries[0];
        Assert.AreEqual(LogLevel.Warning, level);
        Assert.AreEqual(ConnectionRetryLog.ConnectionRetriedEventId, eventId.Id);
        Assert.Contains((int)values["ErrorNumber"]!, ConnectionRetryInterceptor.TimeoutErrors);
        Assert.AreEqual(1, values["Retry"]);
        Assert.AreEqual(ConnectionRetryInterceptor.NumberOfTries - 1, values["MaxRetries"]);
        Assert.IsGreaterThan(0L, (long)values["DelayMs"]!);
    }

    private sealed class RetryLogger(Action onLogged) : ILogger<ConnectionRetryInterceptor>
    {
        public List<(LogLevel Level, EventId EventId, Dictionary<string, object?> Values)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, eventId, ((IEnumerable<KeyValuePair<string, object?>>)state!).ToDictionary(v => v.Key, v => v.Value)));
            onLogged();
        }
    }
}
