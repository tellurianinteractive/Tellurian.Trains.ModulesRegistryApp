using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Implementations;
using System.Security.Claims;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// A member's own group settings on the user's settings page: their choices about their modules in each group, and leaving a
/// group, which a group administrator may not.
/// </summary>
[TestClass]
public sealed class GroupMembershipSelfServiceTests
{
    private const int Sweden = 1;
    private const int GroupAdministrator = 1, Member = 2, OtherMember = 3;
    private const int Group = 1, OtherGroup = 2;
    private const int AdministratorMembership = 1, MemberMembership = 2, OtherMembership = 3, MemberInOtherGroup = 4;
    private SqliteDbContextFactory _factory = null!;

    private static ClaimsPrincipal Principal(int personId) => new(new ClaimsIdentity(
    [
        new Claim(AppClaimTypes.ObjectId, Guid.NewGuid().ToString()),
        new Claim(AppClaimTypes.UserId, personId.ToString()),
        new Claim(AppClaimTypes.PersonId, personId.ToString()),
        new Claim(AppClaimTypes.CountryId, Sweden.ToString()),
    ], "Test"));

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(new Country { Id = Sweden, EnglishName = "Sweden", DomainSuffix = "se", Languages = "sv" });
        await _factory.SeedAsync([.. Enumerable.Range(1, 3).Select(id => (object)new Person { Id = id, FirstName = "First", LastName = $"Last{id}", CityName = "City", CountryId = Sweden })]);
        await _factory.SeedAsync(
            new Group { Id = Group, CountryId = Sweden, FullName = "Group", ShortName = "G", Category = "Community", CityName = "City" },
            new Group { Id = OtherGroup, CountryId = Sweden, FullName = "Another group", ShortName = "AG", Category = "Community", CityName = "City" });
        await _factory.SeedAsync(
            new GroupMember { Id = AdministratorMembership, GroupId = Group, PersonId = GroupAdministrator, IsGroupAdministrator = true },
            new GroupMember { Id = MemberMembership, GroupId = Group, PersonId = Member, IsDataAdministrator = true, MayBorrowGroupsModules = true },
            new GroupMember { Id = OtherMembership, GroupId = Group, PersonId = OtherMember },
            new GroupMember { Id = MemberInOtherGroup, GroupId = OtherGroup, PersonId = Member });
        await _factory.SeedAsync(new Scale { Id = 1, ShortName = "H0", Denominator = 87 });
        await _factory.SeedAsync(new ModuleStandard { Id = 1, ShortName = "Fremo H0", ScaleId = 1, MainThemeId = 1 });
        await _factory.SeedAsync(new Module { Id = 1, FullName = "Member's module", ScaleId = 1, StandardId = 1, Length = 100, NumberOfThroughTracks = 1 });
        await _factory.SeedAsync(new ModuleOwnership { Id = 1, ModuleId = 1, PersonId = Member, OwnedShare = 1 });
        await _factory.SeedAsync(new GroupLayoutModule { Id = 1, GroupId = Group, GroupMemberId = MemberMembership, ModuleId = 1 });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task TheUserGetsOnlyTheirOwnMemberships()
    {
        var memberships = (await new GroupService(_factory).GetOwnMembershipsAsync(Principal(Member))).ToList();

        CollectionAssert.AreEqual(new[] { MemberInOtherGroup, MemberMembership }, memberships.Select(m => m.Id).ToArray(), "Ordered by group name.");
        Assert.IsTrue(memberships.All(m => m.Group is not null));
    }

    [TestMethod]
    public async Task AMemberSavesTheirOwnChoicesButNotTheirRights()
    {
        var (count, _, _) = await new GroupService(_factory).SaveOwnMembershipAsync(Principal(Member), MemberMembership, memberMayBorrowMyModules: true, isModulesExcluded: false);

        Assert.AreEqual(1, count);
        var saved = (await _factory.FindAsync<GroupMember>(MemberMembership))!;
        Assert.IsTrue(saved.MemberMayBorrowMyModules);
        Assert.IsFalse(saved.IsModulesExcluded);
        Assert.IsTrue(saved.IsDataAdministrator);
        Assert.IsTrue(saved.MayBorrowGroupsModules);
    }

    [TestMethod]
    public async Task ExcludedModulesMayNotBeBorrowed()
    {
        await new GroupService(_factory).SaveOwnMembershipAsync(Principal(Member), MemberMembership, memberMayBorrowMyModules: true, isModulesExcluded: true);

        var saved = (await _factory.FindAsync<GroupMember>(MemberMembership))!;
        Assert.IsTrue(saved.IsModulesExcluded);
        Assert.IsFalse(saved.MemberMayBorrowMyModules);
    }

    [TestMethod]
    public async Task AMemberMayNotSaveSomeoneElsesMembership()
    {
        var (count, _, _) = await new GroupService(_factory).SaveOwnMembershipAsync(Principal(Member), OtherMembership, memberMayBorrowMyModules: true, isModulesExcluded: true);

        Assert.AreEqual(0, count);
        var unchanged = (await _factory.FindAsync<GroupMember>(OtherMembership))!;
        Assert.IsFalse(unchanged.MemberMayBorrowMyModules);
        Assert.IsFalse(unchanged.IsModulesExcluded);
    }

    [TestMethod]
    public async Task AMemberLeavesTheGroupWithTheirLayoutModules()
    {
        var (count, _) = await new GroupService(_factory).LeaveGroupAsync(Principal(Member), MemberMembership);

        Assert.IsGreaterThan(0, count);
        Assert.IsNull(await _factory.FindAsync<GroupMember>(MemberMembership));
        Assert.IsNull(await _factory.FindAsync<GroupLayoutModule>(1));
        Assert.IsNotNull(await _factory.FindAsync<GroupMember>(MemberInOtherGroup), "The other membership stays.");
    }

    [TestMethod]
    public async Task AGroupAdministratorMayNotLeaveTheGroup()
    {
        var (count, _) = await new GroupService(_factory).LeaveGroupAsync(Principal(GroupAdministrator), AdministratorMembership);

        Assert.AreEqual(0, count);
        Assert.IsNotNull(await _factory.FindAsync<GroupMember>(AdministratorMembership));
    }

    [TestMethod]
    public async Task AMemberMayNotMakeSomeoneElseLeave()
    {
        var (count, _) = await new GroupService(_factory).LeaveGroupAsync(Principal(Member), OtherMembership);

        Assert.AreEqual(0, count);
        Assert.IsNotNull(await _factory.FindAsync<GroupMember>(OtherMembership));
    }
}