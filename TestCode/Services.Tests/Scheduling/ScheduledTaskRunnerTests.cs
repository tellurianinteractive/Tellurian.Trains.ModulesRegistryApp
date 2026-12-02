using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using ModulesRegistry.Data;
using ModulesRegistry.Services.Diagnostics;
using ModulesRegistry.Services.Scheduling;

namespace ModulesRegistry.Services.Tests.Scheduling;

[TestClass]
public sealed class ScheduledTaskRunnerTests
{
    private static readonly TaskSchedule Daily = TaskSchedule.Daily(new TimeOnly(2, 0));
    private SqliteDbContextFactory _factory = null!;
    private FakeLogger<ScheduledTaskRunner> _logger = null!;
    private FakeTask _task = null!;
    private FakeTask _shutdownTask = null!;
    private ServiceProvider _services = null!;
    private ScheduledTaskRunner _target = null!;

    [TestInitialize]
    public void Initialize()
    {
        _factory = new SqliteDbContextFactory();
        _factory.Time.SetUtcNow(new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero));
        _logger = new FakeLogger<ScheduledTaskRunner>();
        _task = new FakeTask("Daily", Daily);
        _shutdownTask = new FakeTask("Saving", TaskSchedule.Every(TimeSpan.FromMinutes(30))) { RunsAtShutdown = true };
        _services = new ServiceCollection()
            .AddSingleton<IDbContextFactory<ModulesDbContext>>(_factory)
            .AddSingleton<IScheduledTask>(_task)
            .AddSingleton<IScheduledTask>(_shutdownTask)
            .BuildServiceProvider();
        _target = new ScheduledTaskRunner(_services.GetRequiredService<IServiceScopeFactory>(), _factory.Time, _logger);
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        await _services.DisposeAsync();
        _factory.Dispose();
    }

    [TestMethod]
    public async Task TaskThatNeverRanRunsAndIsStored()
    {
        Assert.AreEqual(2, await _target.RunDueTasksAsync(CancellationToken.None));

        var run = await StoredRunAsync("Daily");
        Assert.AreEqual(_factory.Time.GetUtcNow(), run.LastStartedAt);
        Assert.AreEqual(_factory.Time.GetUtcNow(), run.LastCompletedAt);
        Assert.AreEqual("Did Daily", run.LastResult);
        Assert.AreEqual(1, _task.Runs);
    }

    [TestMethod]
    public async Task StartAndCompletionWithSummaryAreLogged()
    {
        await _target.RunDueTasksAsync(CancellationToken.None);

        var records = _logger.Collector.GetSnapshot().Where(r => r.Message.Contains("Daily")).ToList();
        Assert.AreEqual(ScheduledTaskLog.TaskStartedEventId, records[0].Id.Id);
        Assert.AreEqual("Scheduled task Daily started", records[0].Message);
        Assert.AreEqual(ScheduledTaskLog.TaskCompletedEventId, records[1].Id.Id);
        Assert.AreEqual("Scheduled task Daily completed in 0 ms: Did Daily", records[1].Message);
        Assert.AreEqual(LogLevel.Information, records[1].Level);
    }

    [TestMethod]
    public async Task CompletedTaskRunsAgainOnlyAtItsNextTime()
    {
        await _target.RunDueTasksAsync(CancellationToken.None);

        _factory.Time.Advance(TimeSpan.FromHours(13)); // 01:00 the next day.
        await _target.RunDueTasksAsync(CancellationToken.None);
        Assert.AreEqual(1, _task.Runs, "Not yet due.");

        _factory.Time.Advance(TimeSpan.FromHours(10)); // 11:00, the app slept at 02:00.
        await _target.RunDueTasksAsync(CancellationToken.None);
        await _target.RunDueTasksAsync(CancellationToken.None);
        Assert.AreEqual(2, _task.Runs, "Once when the app wakes after its time.");
    }

    [TestMethod]
    public async Task FailedTaskIsLoggedAndTriedAgainAfterAnHour()
    {
        _task.Failure = new InvalidOperationException("Broken");

        await _target.RunDueTasksAsync(CancellationToken.None);

        var record = _logger.Collector.GetSnapshot().Single(r => r.Id.Id == ScheduledTaskLog.TaskFailedEventId);
        Assert.AreEqual(LogLevel.Error, record.Level);
        Assert.AreEqual("Scheduled task Daily failed", record.Message);
        Assert.AreSame(_task.Failure, record.Exception);
        var run = await StoredRunAsync("Daily");
        Assert.IsNull(run.LastCompletedAt);
        Assert.AreEqual("Failed: InvalidOperationException", run.LastResult);

        _factory.Time.Advance(TimeSpan.FromMinutes(50));
        await _target.RunDueTasksAsync(CancellationToken.None);
        Assert.AreEqual(1, _task.Runs, "Not again within the hour.");

        _task.Failure = null;
        _factory.Time.Advance(TimeSpan.FromMinutes(10));
        await _target.RunDueTasksAsync(CancellationToken.None);
        Assert.AreEqual(2, _task.Runs);
        Assert.IsNotNull((await StoredRunAsync("Daily")).LastCompletedAt);
    }

    [TestMethod]
    public async Task FailingTaskDoesNotStopTheOthers()
    {
        _task.Failure = new InvalidOperationException("Broken");

        await _target.RunDueTasksAsync(CancellationToken.None);

        Assert.AreEqual(1, _shutdownTask.Runs);
    }

    [TestMethod]
    public async Task AtShutdownOnlyTheTasksForShutdownRunDueOrNot()
    {
        await _target.RunDueTasksAsync(CancellationToken.None);

        Assert.AreEqual(1, await _target.RunShutdownTasksAsync(CancellationToken.None));

        Assert.AreEqual(1, _task.Runs);
        Assert.AreEqual(2, _shutdownTask.Runs);
    }

    [TestMethod]
    public void IsDueWhenNeverRun() =>
        Assert.IsTrue(ScheduledTaskRunner.IsDue(Daily, null, Now));

    [TestMethod]
    public void IsNotDueWhenCompletedAfterItsTime() =>
        Assert.IsFalse(ScheduledTaskRunner.IsDue(Daily, new ScheduledTaskRun { Name = "T", LastStartedAt = Now.AddHours(-9), LastCompletedAt = Now.AddHours(-9) }, Now));

    [TestMethod]
    public void IsDueWhenCompletedBeforeItsTime() =>
        Assert.IsTrue(ScheduledTaskRunner.IsDue(Daily, new ScheduledTaskRun { Name = "T", LastStartedAt = Now.AddDays(-1), LastCompletedAt = Now.AddDays(-1) }, Now));

    [TestMethod]
    public void IsNotDueWhileRunningOrJustFailed() =>
        Assert.IsFalse(ScheduledTaskRunner.IsDue(Daily, new ScheduledTaskRun { Name = "T", LastStartedAt = Now.AddMinutes(-5), LastCompletedAt = Now.AddDays(-1) }, Now));

    private static DateTimeOffset Now => new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private async Task<ScheduledTaskRun> StoredRunAsync(string name)
    {
        await using var dbContext = _factory.CreateDbContext();
        return await dbContext.ScheduledTaskRuns.AsNoTracking().SingleAsync(r => r.Name == name);
    }

    private sealed class FakeTask(string name, TaskSchedule schedule) : IScheduledTask
    {
        public string Name => name;
        public TaskSchedule Schedule => schedule;
        public bool RunsAtShutdown { get; init; }
        public int Runs { get; private set; }
        public Exception? Failure { get; set; }

        public Task<string> RunAsync(CancellationToken cancellationToken)
        {
            Runs++;
            return Failure is null ? Task.FromResult($"Did {name}") : Task.FromException<string>(Failure);
        }
    }
}