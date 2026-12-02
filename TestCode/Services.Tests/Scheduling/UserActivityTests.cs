using Microsoft.EntityFrameworkCore;
using ModulesRegistry.Data;
using ModulesRegistry.Services.Diagnostics;
using ModulesRegistry.Services.Scheduling;

namespace ModulesRegistry.Services.Tests.Scheduling;

/// <summary>
/// Successful authentications counted per user, month and kind (<see cref="UserActivityRecorder"/>) and saved by <see cref="UserActivitySaveTask"/>.
/// </summary>
[TestClass]
public sealed class UserActivityTests
{
    private const int TheUser = 7;
    private const int DeletedUser = 8;
    private SqliteDbContextFactory _factory = null!;
    private UserActivityRecorder _recorder = null!;
    private UserActivitySaveTask _target = null!;
    private static readonly DateOnly November = new(2026, 11, 1);
    private static readonly DateOnly December = new(2026, 12, 1);

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory(); // 2026-11-15
        await _factory.SeedAsync(new User { Id = TheUser, ObjectId = Guid.NewGuid(), EmailAddress = "anna@example.se", RegistrationTime = _factory.Time.GetUtcNow() });
        _recorder = new UserActivityRecorder(_factory.Time);
        _target = new UserActivitySaveTask(_factory, _recorder);
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public void CountsArePerUserMonthAndKind()
    {
        _recorder.Record(TheUser, UserActivityKind.Api);
        _recorder.Record(TheUser, UserActivityKind.Api);
        _recorder.Record(TheUser, UserActivityKind.SignIn);
        _factory.Time.Advance(TimeSpan.FromDays(20));
        _recorder.Record(TheUser, UserActivityKind.Api);

        var recorded = _recorder.TakeRecorded();

        Assert.AreEqual(2, recorded.Single(a => a.Month == November && a.Kind == UserActivityKind.Api).Count);
        Assert.AreEqual(1, recorded.Single(a => a.Month == November && a.Kind == UserActivityKind.SignIn).Count);
        Assert.AreEqual(1, recorded.Single(a => a.Month == December && a.Kind == UserActivityKind.Api).Count);
        Assert.IsEmpty(_recorder.TakeRecorded(), "Taken counts are no longer held.");
    }

    [TestMethod]
    public void NoUserIsNotCounted()
    {
        _recorder.Record(0, UserActivityKind.Api);

        Assert.IsEmpty(_recorder.TakeRecorded());
    }

    [TestMethod]
    public async Task CountsAreAddedToTheStoredOnes()
    {
        await _factory.SeedAsync(new UserActivity { UserId = TheUser, Month = November, Kind = UserActivityKind.Mcp, Count = 10 });
        _recorder.Record(TheUser, UserActivityKind.Mcp);
        _recorder.Record(TheUser, UserActivityKind.Mcp);
        _recorder.Record(TheUser, UserActivityKind.SignIn);

        var summary = await _target.RunAsync(CancellationToken.None);

        Assert.AreEqual("3 authentications of 1 users saved", summary);
        var stored = await StoredAsync();
        Assert.AreEqual(12, stored.Single(a => a.Kind == UserActivityKind.Mcp).Count);
        Assert.AreEqual(1, stored.Single(a => a.Kind == UserActivityKind.SignIn).Count);
    }

    [TestMethod]
    public async Task CountsOfDeletedUsersAreDropped()
    {
        _recorder.Record(DeletedUser, UserActivityKind.Api);
        _recorder.Record(TheUser, UserActivityKind.Api);

        await _target.RunAsync(CancellationToken.None);

        Assert.AreEqual(TheUser, (await StoredAsync()).Single().UserId);
    }

    [TestMethod]
    public async Task NothingToSave()
    {
        Assert.AreEqual("No authentications to save", await _target.RunAsync(CancellationToken.None));
    }

    [TestMethod]
    public async Task CountsArePutBackWhenTheSaveFails()
    {
        _recorder.Record(TheUser, UserActivityKind.Api);
        _factory.Dispose(); // The database is gone.

        await Assert.ThrowsAsync<Exception>(() => _target.RunAsync(CancellationToken.None));

        Assert.AreEqual(1, _recorder.TakeRecorded().Single().Count);
    }

    private async Task<List<UserActivity>> StoredAsync()
    {
        await using var dbContext = _factory.CreateDbContext();
        return await dbContext.UserActivities.AsNoTracking().ToListAsync();
    }
}