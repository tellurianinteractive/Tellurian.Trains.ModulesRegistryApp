using System.Security.Claims;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Database.Tests;

/// <summary>The change log page's queries, on SQL Server, since SQLite can't compare or sort <see cref="DateTimeOffset"/>.</summary>
[TestClass]
public class ChangeLogServiceTests : DatabaseTest
{
    private static readonly ClaimsPrincipal GlobalAdministrator = Principal(new Claim(AppClaimTypes.GlobalAdministrator, "True"));
    private static ClaimsPrincipal Principal(params Claim[] claims) => new(new ClaimsIdentity([new Claim(AppClaimTypes.UserId, "1"), .. claims], "Test"));

    private ChangeLogService Target => new(new TransactionDbContextFactory(Transaction));
    private int _annaUserId;
    private const int DeletedUserId = int.MaxValue;

    [TestInitialize]
    public async Task SeedAsync()
    {
        await using var dbContext = Transaction.CreateDbContext();
        var country = new Country { EnglishName = "Testland", DomainSuffix = "xt", Languages = "en" };
        var anna = new Person { FirstName = "Anna", LastName = "Svensson", NickName = "Ankan", Country = country, User = new User { EmailAddress = "anna@example.com", ObjectId = Guid.NewGuid(), RegistrationTime = DateTimeOffset.UtcNow } };
        // A person without a user must not be taken for the one who made a change without a user.
        dbContext.AddRange(anna, new Person { FirstName = "Bernd", LastName = "Sander", Country = country });
        await dbContext.SaveChangesAsync();
        _annaUserId = anna.User.Id;
        dbContext.AddRange(
            Change(1, "Module", _annaUserId, "2026-11-30T22:59:59Z", "FullName,Scale"),
            Change(2, "ModuleOwnership", _annaUserId, "2026-11-30T23:00:00Z"),
            Change(3, "Station", null, "2026-12-01T12:00:00Z"),
            Change(4, "Station", DeletedUserId, "2026-12-01T22:59:59Z"),
            Change(5, "Station", _annaUserId, "2026-12-01T23:00:00Z"));
        await dbContext.SaveChangesAsync();
    }

    [TestMethod]
    public async Task OnlyGlobalAdministratorsSeeIt()
    {
        Assert.AreEqual(0, (await Target.GetPageAsync(null, new(), false, 0, 10)).TotalCount);
        Assert.AreEqual(0, (await Target.GetPageAsync(Principal(new Claim(AppClaimTypes.CountryAdministrator, "True")), new(), false, 0, 10)).TotalCount);
        Assert.AreEqual(5, (await Target.GetPageAsync(GlobalAdministrator, new(), false, 0, 10)).TotalCount);
    }

    [TestMethod]
    public async Task SortedByTimeAndPaged()
    {
        Assert.AreEqual("5 4 3 2 1", await IdsAsync(new()));
        Assert.AreEqual("1 2 3 4 5", await IdsAsync(new(), oldestFirst: true));
        var page = await Target.GetPageAsync(GlobalAdministrator, new(), false, skip: 2, take: 2);
        Assert.AreEqual("3 2", Ids(page));
        Assert.AreEqual(5, page.TotalCount, "All that match, not only the page.");
    }

    [TestMethod]
    public async Task DaysAreCentralEuropeanAndTheLastIsExclusive()
    {
        var first = new DateOnly(2026, 12, 1);
        var second = new DateOnly(2026, 12, 2);
        Assert.AreEqual("5 4 3 2", await IdsAsync(new(From: first)));
        Assert.AreEqual("4 3 2 1", await IdsAsync(new(To: second)));
        Assert.AreEqual("4 3 2", await IdsAsync(new(From: first, To: second)));
        Assert.AreEqual("", await IdsAsync(new(From: first, To: first)));
    }

    [TestMethod]
    public async Task FilteredByTableAndPerson()
    {
        Assert.AreEqual("2 1", await IdsAsync(new(Table: " module ")));
        Assert.AreEqual("5 2 1", await IdsAsync(new(PersonName: "anna sv")));
        Assert.AreEqual("5 2 1", await IdsAsync(new(PersonName: "ank")));
        Assert.AreEqual("5", await IdsAsync(new(PersonName: "svensson", Table: "station")));
        Assert.AreEqual("", await IdsAsync(new(PersonName: "bernd")));
        Assert.AreEqual("", await IdsAsync(new(PersonName: "%")), "Wildcards are ordinary characters.");
    }

    [TestMethod]
    public async Task APersonIsExcludedWithAnExclamationMark()
    {
        Assert.AreEqual("4 3", await IdsAsync(new(PersonName: "!anna")), "Changes without a person are kept.");
        Assert.AreEqual("4 3", await IdsAsync(new(PersonName: " ! anna sv ")));
        Assert.AreEqual("5 4 3 2 1", await IdsAsync(new(PersonName: "!anna sa")), "Both words must match the same person.");
        Assert.AreEqual("5 4 3 2 1", await IdsAsync(new(PersonName: "!")), "Nobody is named yet.");
        Assert.AreEqual("4 3", await IdsAsync(new(PersonName: "!svensson", Table: "station")));
    }

    [TestMethod]
    public async Task AUserSavedWhenNobodyIsSignedInIsNamed()
    {
        await using (var dbContext = Transaction.CreateDbContext())
        {
            dbContext.AddRange(
                Change(_annaUserId, nameof(User), null, "2026-12-02T10:00:00Z", "LastSignInTime"),
                Change(_annaUserId, "Meeting", null, "2026-12-02T11:00:00Z", "Status"));
            await dbContext.SaveChangesAsync();
        }

        var items = (await Target.GetPageAsync(GlobalAdministrator, new(From: new(2026, 12, 2), To: new(2026, 12, 3), Table: ""), oldestFirst: false, 0, 2)).Items;

        Assert.IsNull(items[0].PersonName, "The id of another table isn't a user's.");
        Assert.AreEqual("Anna \"Ankan\" Svensson", items[1].PersonName);
        Assert.IsNull(items[1].UserId, "Nobody was signed in.");
        Assert.AreEqual(1, (await Target.GetPageAsync(GlobalAdministrator, new("anna", nameof(User)), false, 0, 10)).TotalCount);
    }

    [TestMethod]
    public async Task ShowsWhoChangedWhat()
    {
        var items = (await Target.GetPageAsync(GlobalAdministrator, new(), oldestFirst: true, 0, 10)).Items;

        Assert.AreEqual("Anna \"Ankan\" Svensson", items[0].PersonName);
        Assert.AreEqual("FullName, Scale", items[0].ChangedFields);
        Assert.AreEqual(new DateTime(2026, 11, 30, 23, 59, 59), items[0].ChangedAt.DateTime);
        Assert.IsNull(items[2].PersonName, "Nobody signed in.");
        Assert.IsNull(items[2].UserId);
        Assert.IsNull(items[3].PersonName, "The user is deleted.");
        Assert.AreEqual(DeletedUserId, items[3].UserId);
    }

    private async Task<string> IdsAsync(ChangeLogFilter filter, bool oldestFirst = false) => Ids(await Target.GetPageAsync(GlobalAdministrator, filter, oldestFirst, 0, 10));
    private static string Ids(ChangeLogPage page) => string.Join(' ', page.Items.Select(i => i.ObjectId));

    private static ChangeLog Change(int objectId, string table, int? userId, string changedAt, string? fields = null) => new()
    {
        EntityType = table, EntityId = objectId, UserId = userId, ChangedAt = DateTimeOffset.Parse(changedAt, System.Globalization.CultureInfo.InvariantCulture),
        Operation = fields is null ? ChangeOperation.Added : ChangeOperation.Modified, ChangedProperties = fields
    };
}
