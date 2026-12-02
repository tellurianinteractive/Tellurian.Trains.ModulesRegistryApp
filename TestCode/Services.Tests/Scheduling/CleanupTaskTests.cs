using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ModulesRegistry.Data;
using ModulesRegistry.Data.ChangeTracking;
using ModulesRegistry.Services.Scheduling;

namespace ModulesRegistry.Services.Tests.Scheduling;

/// <summary>
/// The scheduled cleanups: <see cref="ChangeLogCleanupTask"/>, <see cref="MeetingPurgeTask"/> and <see cref="UnreferencedDocumentCleanupTask"/>.
/// </summary>
[TestClass]
public sealed class CleanupTaskTests
{
    private const int CountryId = 1;
    private const int GroupId = 1;
    private SqliteDbContextFactory _factory = null!;
    private DateTimeOffset Now => _factory.Time.GetUtcNow();

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(new Country { Id = CountryId, EnglishName = "Sweden", DomainSuffix = "se", Languages = "sv" });
        await _factory.SeedAsync(new Group { Id = GroupId, CountryId = CountryId, FullName = "Group", ShortName = "G", Category = "Club" });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task ChangeLogRowsPastTheirAgeAreRemoved()
    {
        await ClearChangeLogAsync();
        await _factory.SeedAsync(ChangeLogRow(Now.AddDays(-31)), ChangeLogRow(Now.AddDays(-29)));
        var target = new ChangeLogCleanupTask(_factory, Options.Create(new ChangeLogOptions { MaxAgeDays = 30 }), _factory.Time);

        var summary = await target.RunAsync(CancellationToken.None);

        Assert.AreEqual("1 change log rows older than 30 days removed", summary);
        await using var dbContext = _factory.CreateDbContext();
        var remaining = await dbContext.ChangeLogs.AsNoTracking().ToListAsync();
        Assert.IsTrue(remaining.All(r => r.ChangedAt >= Now.AddDays(-30)));
        Assert.HasCount(1, remaining);
    }

    [TestMethod]
    public async Task MeetingsThatEndedLongAgoAreRemoved()
    {
        await _factory.SeedAsync(NewMeeting(1, endedDaysAgo: 181), NewMeeting(2, endedDaysAgo: 179));

        var summary = await MeetingPurge(180).RunAsync(CancellationToken.None);

        Assert.AreEqual("1 meetings that ended more than 180 days ago removed", summary);
        await using var dbContext = _factory.CreateDbContext();
        Assert.AreEqual(2, (await dbContext.Meetings.SingleAsync()).Id);
    }

    [TestMethod]
    public async Task MeetingsAreRemovedWithTheirParticipants()
    {
        await _factory.SeedAsync(NewMeeting(1, endedDaysAgo: 200));
        await _factory.SeedAsync(new Person { Id = 1, FirstName = "Anna", LastName = "Berg", CityName = "Göteborg", CountryId = CountryId });
        await _factory.SeedAsync(new MeetingParticipant { Id = 1, MeetingId = 1, PersonId = 1, RegistrationTime = Now });

        await MeetingPurge(180).RunAsync(CancellationToken.None);

        await using var dbContext = _factory.CreateDbContext();
        Assert.IsFalse(await dbContext.Meetings.AnyAsync());
        Assert.IsFalse(await dbContext.MeetingParticipants.AnyAsync());
    }

    [TestMethod]
    public async Task NoMeetingsAreRemovedWhenTurnedOff()
    {
        await _factory.SeedAsync(NewMeeting(1, endedDaysAgo: 1000));

        var summary = await MeetingPurge(0).RunAsync(CancellationToken.None);

        Assert.AreEqual("Deleting old meetings is turned off", summary);
        await using var dbContext = _factory.CreateDbContext();
        Assert.IsTrue(await dbContext.Meetings.AnyAsync());
    }

    [TestMethod]
    public async Task UnreferencedDocumentsAreRemoved()
    {
        var old = Now.AddDays(-2);
        await _factory.SeedAsync(
            new Document { Id = 1, FileExtension = "pdf", LastModifiedTime = old },
            new Document { Id = 2, FileExtension = "pdf", LastModifiedTime = old },
            new Document { Id = 3, FileExtension = "pdf", LastModifiedTime = Now.AddHours(-1) },
            new Document { Id = 4, FileExtension = "pdf" });
        await _factory.SeedAsync(new Station { Id = 1, FullName = "Bergsala", Signature = "Bgs", PdfInstructionId = 2 });
        var target = new UnreferencedDocumentCleanupTask(_factory, _factory.Time);

        var summary = await target.RunAsync(CancellationToken.None);

        Assert.AreEqual("2 unreferenced documents removed", summary);
        await using var dbContext = _factory.CreateDbContext();
        CollectionAssert.AreEquivalent(new[] { 2, 3 }, await dbContext.Documents.Select(d => d.Id).ToListAsync(), "The referenced one and the one just uploaded are kept.");
    }

    [TestMethod]
    public void EveryReferenceToADocumentIsChecked()
    {
        using var dbContext = _factory.CreateDbContext();
        var references = dbContext.Model.GetEntityTypes()
            .SelectMany(e => e.GetForeignKeys())
            .Where(fk => fk.PrincipalEntityType.ClrType == typeof(Document))
            .Select(fk => $"{fk.DeclaringEntityType.ClrType.Name}.{fk.Properties.Single().Name}")
            .ToList();

        CollectionAssert.AreEquivalent(references, UnreferencedDocumentCleanupTask.References.ToList(),
            "A new reference to a document must be checked in UnreferencedDocumentCleanupTask, or its documents are deleted.");
    }

    private MeetingPurgeTask MeetingPurge(int days) =>
        new(_factory, Options.Create(new ScheduledTaskOptions { PurgeMeetingAfterDays = days }), _factory.Time);

    private Meeting NewMeeting(int id, int endedDaysAgo)
    {
        var end = Now.UtcDateTime.Date.AddDays(-endedDaysAgo);
        return new Meeting { Id = id, OrganiserGroupId = GroupId, Name = "Meeting", CityName = "City", StartDate = end.AddDays(-2), EndDate = end };
    }

    private async Task ClearChangeLogAsync()
    {
        await using var dbContext = _factory.CreateDbContext();
        await dbContext.ChangeLogs.ExecuteDeleteAsync();
    }

    private static ChangeLog ChangeLogRow(DateTimeOffset changedAt) =>
        new() { EntityType = nameof(Country), EntityId = 99, Operation = ChangeOperation.Modified, ChangedAt = changedAt };
}