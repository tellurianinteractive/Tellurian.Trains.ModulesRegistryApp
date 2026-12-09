using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Implementations;
using System.Security.Claims;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// A group may have a locality for its layout (<see cref="Group.LocalityId"/>), one of the localities it uses; many groups have none,
/// and then no layout. A module in the group's layout is at that locality, so it is shown as stored there (its own storage place is
/// kept). A locality a group layout is at can't be deleted, and a group that no longer uses its locality loses its layout there.
/// </summary>
[TestClass]
public sealed class GroupLayoutLocalityTests
{
    private const int Sweden = 1;
    private const int Administrator = 1, Member = 2, Stranger = 3;
    private const int Club = 1, OtherClub = 2;
    private const int ClubsModule = 1, MembersModule = 2;
    private const int ClubRoom = 1, OtherClubsRoom = 2, PublicStorage = 3;
    private SqliteDbContextFactory _factory = null!;

    private static ClaimsPrincipal Principal(int personId, params Claim[] extra) => new(new ClaimsIdentity(
    [
        new Claim(AppClaimTypes.ObjectId, Guid.NewGuid().ToString()),
        new Claim(AppClaimTypes.UserId, personId.ToString()),
        new Claim(AppClaimTypes.PersonId, personId.ToString()),
        new Claim(AppClaimTypes.CountryId, Sweden.ToString()),
        .. extra,
    ], "Test"));

    private static ClaimsPrincipal CountryAdministrator => Principal(Stranger, new Claim(AppClaimTypes.CountryAdministrator, "true"));

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(new Country { Id = Sweden, EnglishName = "Sweden", DomainSuffix = "se", Languages = "sv" });
        await _factory.SeedAsync([.. Enumerable.Range(1, 3).Select(id => (object)new Person { Id = id, FirstName = "First", LastName = $"Last{id}", CityName = "City", CountryId = Sweden })]);
        await _factory.SeedAsync(
            new Group { Id = Club, CountryId = Sweden, FullName = "Club", ShortName = "C", Category = "Community", CityName = "City" },
            new Group { Id = OtherClub, CountryId = Sweden, FullName = "Other club", ShortName = "OC", Category = "Community", CityName = "City" });
        await _factory.SeedAsync(
            new GroupMember { Id = 1, GroupId = Club, PersonId = Administrator, IsGroupAdministrator = true },
            new GroupMember { Id = 2, GroupId = Club, PersonId = Member });
        await _factory.SeedAsync(
            new Locality { Id = ClubRoom, CountryId = Sweden, Name = "Club room", PostalName = "City", UsedByGroupId = Club },
            new Locality { Id = OtherClubsRoom, CountryId = Sweden, Name = "Other club's room", PostalName = "City", UsedByGroupId = OtherClub },
            new Locality { Id = PublicStorage, CountryId = Sweden, Name = "Public storage", PostalName = "City", IsModuleStorage = true });
        await _factory.SeedAsync(new Scale { Id = 1, ShortName = "H0", Denominator = 87 });
        await _factory.SeedAsync(new ModuleStandard { Id = 1, ShortName = "Fremo H0", ScaleId = 1, MainThemeId = 1 });
        await _factory.SeedAsync(
            new Module { Id = ClubsModule, FullName = "Club's module", ScaleId = 1, StandardId = 1, Length = 100, NumberOfThroughTracks = 1 },
            new Module { Id = MembersModule, FullName = "Member's module", ScaleId = 1, StandardId = 1, Length = 100, NumberOfThroughTracks = 1, StoredAtLocalityId = PublicStorage });
        await _factory.SeedAsync(
            new ModuleOwnership { Id = 1, ModuleId = ClubsModule, GroupId = Club, OwnedShare = 1 },
            new ModuleOwnership { Id = 2, ModuleId = MembersModule, PersonId = Member, OwnedShare = 1 });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task OnlyTheGroupsOwnLocalitiesCanBeChosen()
    {
        var items = await new GroupService(_factory).LayoutLocalityItemsAsync(Principal(Administrator), Club);

        CollectionAssert.AreEqual(new[] { ClubRoom }, items.Select(i => i.Id).ToArray());
        Assert.IsEmpty(await new GroupService(_factory).LayoutLocalityItemsAsync(Principal(Member), Club), "Only those who edit the group.");
    }

    [TestMethod]
    public async Task ALocalityTheGroupDoesntUseIsRefused()
    {
        var (count, _) = await SaveGroupAsync(OtherClubsRoom);

        Assert.AreEqual(0, count);
        Assert.IsNull((await _factory.FindAsync<Group>(Club))!.LocalityId);
    }

    [TestMethod]
    public async Task AGroupGettingALocalityGetsNoModulesInItsLayoutAutomatically()
    {
        var (count, _) = await SaveGroupAsync(ClubRoom);

        Assert.IsGreaterThan(0, count);
        Assert.AreEqual(ClubRoom, (await _factory.FindAsync<Group>(Club))!.LocalityId);
        Assert.IsEmpty(await LayoutModuleIdsAsync(), "Not even the group's own module.");
    }

    [TestMethod]
    public async Task AGroupWithoutALocalityIsSaved()
    {
        await SaveGroupAsync(ClubRoom);

        var (count, _) = await SaveGroupAsync(null);

        Assert.IsGreaterThan(0, count);
        Assert.IsNull((await _factory.FindAsync<Group>(Club))!.LocalityId);
    }

    [TestMethod]
    public async Task AModuleInTheLayoutIsShownAsStoredAtTheLayoutsLocality()
    {
        await SaveGroupAsync(ClubRoom);
        await new GroupLayoutModuleService(_factory).AddModule(Principal(Administrator), Club, MembersModule, groupMemberId: 2);

        var module = await new ModuleService(_factory, new SystemTimeProvider()).FindForViewAsync(Principal(Member), MembersModule);

        Assert.AreEqual("Club room", module!.StoredAtLocality?.Name);
        Assert.AreEqual(PublicStorage, module.StoredAtLocalityId, "Its own storage place is kept.");
    }

    [TestMethod]
    public async Task WhoDoesntSeeTheLayoutsLocalitySeesTheModulesOwnStorage()
    {
        await SaveGroupAsync(ClubRoom);
        await new GroupLayoutModuleService(_factory).AddModule(Principal(Administrator), Club, MembersModule, groupMemberId: 2);

        var modules = await new ModuleService(_factory, new SystemTimeProvider()).GetAllInCountryAsync(Principal(Stranger), Sweden);

        Assert.AreEqual("Public storage", modules.Single(m => m.Id == MembersModule).StoredAtLocality?.Name);
    }

    [TestMethod]
    public async Task WithoutALocalityTheModuleIsShownAtItsOwnStorage()
    {
        await SaveGroupAsync(ClubRoom);
        await new GroupLayoutModuleService(_factory).AddModule(Principal(Administrator), Club, MembersModule, groupMemberId: 2);
        await SaveGroupAsync(null);

        var module = await new ModuleService(_factory, new SystemTimeProvider()).FindForViewAsync(Principal(Member), MembersModule);

        Assert.AreEqual("Public storage", module!.StoredAtLocality?.Name);
    }

    [TestMethod]
    public async Task TheLayoutsLocalityCantBeDeleted()
    {
        await SaveGroupAsync(ClubRoom);

        Assert.IsEmpty(await new LocalityService(_factory).DeletableIdsAsync(CountryAdministrator, [ClubRoom]));
    }

    [TestMethod]
    public async Task AGroupThatNoLongerUsesTheLocalityLosesItsLayoutThere()
    {
        await SaveGroupAsync(ClubRoom);
        var locality = (await _factory.FindAsync<Locality>(ClubRoom))!;
        locality.UsedByGroupId = OtherClub;

        var (count, _, _) = await new LocalityService(_factory).SaveAsync(CountryAdministrator, locality);

        Assert.IsGreaterThan(0, count);
        Assert.IsNull((await _factory.FindAsync<Group>(Club))!.LocalityId);
    }

    [TestMethod]
    public async Task AJointlyOwnedModuleAddedByAnotherMemberShowsWhoAddedIt()
    {
        await _factory.SeedAsync(new ModuleOwnership { Id = 3, ModuleId = MembersModule, PersonId = Administrator, OwnedShare = 1 });
        await SaveGroupAsync(ClubRoom);
        var target = new GroupLayoutModuleService(_factory);
        await target.AddModule(Principal(Administrator), Club, MembersModule, groupMemberId: 2);

        var forOtherOwner = (await target.GetGroupMemberModulesAsync(Principal(Administrator), groupMemberId: 1)).Single();
        var forAddingOwner = await target.GetGroupMemberModulesAsync(Principal(Administrator), groupMemberId: 2);

        Assert.AreEqual(MembersModule, forOtherOwner.Module.Id);
        Assert.AreEqual("First Last2", forOtherOwner.AddedBy);
        Assert.IsEmpty(forAddingOwner, "Listed among the member's layout modules instead.");
        Assert.AreEqual(0, await target.AddModule(Principal(Administrator), Club, MembersModule, groupMemberId: 1), "Not added twice.");
    }

    private async Task<(int Count, string Message)> SaveGroupAsync(int? localityId)
    {
        var group = (await _factory.FindAsync<Group>(Club))!;
        group.LocalityId = localityId;
        var (count, message, _) = await new GroupService(_factory).SaveAsync(Principal(Administrator), group);
        return (count, message);
    }

    private async Task<int[]> LayoutModuleIdsAsync()
    {
        await using var dbContext = _factory.CreateDbContext();
        return [.. dbContext.GroupLayoutModules.Where(glm => glm.GroupId == Club).Select(glm => glm.ModuleId).OrderBy(id => id)];
    }
}