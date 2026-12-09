namespace ModulesRegistry.Database.Tests.GoldenMaster;

/// <summary>
/// Group waybills are made between the group's modules: those the group owns and those with a share owned by a member whose modules
/// are not excluded, as the group's module list shows them. The group needs no locality and no layout, and a module is never chosen by hand.
/// In <c>WaybillScenario.sql</c>, Anna (Alby, Berga) and Bjørn (Dalen) are members, the group owns Eastville, and Cecilia's modules
/// (Cederby, not functional, and Fjärdingen) are excluded.
/// </summary>
[TestClass]
public class GroupWaybillModuleTests : DatabaseTest
{
    private const int Group = 1, Cecilia = 3, Alby = 1, Berga = 2, Dalen = 4, Eastville = 5, Fjärdingen = 6;

    [TestMethod]
    public async Task TheGroupsOwnAndItsMembersModulesAreUsed()
    {
        await WaybillScenario.SeedAsync(Transaction);

        CollectionAssert.AreEquivalent(new[] { Alby, Berga, Dalen, Eastville }, await GroupStationIdsAsync());
    }

    [TestMethod]
    public async Task AMemberWhoseModulesAreNotExcludedAddsThem()
    {
        await WaybillScenario.SeedAsync(Transaction);
        await Transaction.ExecuteScriptAsync($"UPDATE GroupMember SET IsModulesExcluded = 0 WHERE PersonId = {Cecilia};");

        CollectionAssert.Contains(await GroupStationIdsAsync(), Fjärdingen);
    }

    [TestMethod]
    public async Task AnAssistantsModuleIsNotUsed()
    {
        await WaybillScenario.SeedAsync(Transaction);
        await Transaction.ExecuteScriptAsync($"UPDATE ModuleOwnership SET OwnedShare = 0 WHERE PersonId = {Cecilia}; UPDATE GroupMember SET IsModulesExcluded = 0 WHERE PersonId = {Cecilia};");

        CollectionAssert.DoesNotContain(await GroupStationIdsAsync(), Fjärdingen);
    }

    [TestMethod]
    public async Task AModuleWithSeveralOwnersInTheGroupIsUsedOnce()
    {
        await WaybillScenario.SeedAsync(Transaction);
        // Bjørn also owns a share of Alby, which the group also owns a share of.
        await Transaction.ExecuteScriptAsync($"""
            UPDATE ModuleOwnership SET OwnedShare = 0.5 WHERE ModuleId = {Alby};
            INSERT INTO ModuleOwnership (ModuleId, PersonId, GroupId, OwnedShare) VALUES ({Alby}, 2, NULL, 0.25);
            INSERT INTO ModuleOwnership (ModuleId, PersonId, GroupId, OwnedShare) VALUES ({Alby}, NULL, {Group}, 0.25);
            """);

        await using var command = Transaction.CreateCommand(
            $"SELECT COUNT(*) FROM GroupCustomerCargo WHERE GroupId = {Group} AND StationId = {Alby} GROUP BY Id HAVING COUNT(*) > 1");
        Assert.IsNull(await command.ExecuteScalarAsync());
    }

    [TestMethod]
    public async Task AGroupWithoutMembersHasOnlyItsOwnModules()
    {
        await WaybillScenario.SeedAsync(Transaction);
        await Transaction.ExecuteScriptAsync($"DELETE FROM GroupMember WHERE GroupId = {Group};");

        CollectionAssert.AreEquivalent(new[] { Eastville }, await GroupStationIdsAsync());
    }

    private async Task<int[]> GroupStationIdsAsync()
    {
        await using var command = Transaction.CreateCommand($"SELECT DISTINCT StationId FROM GroupCustomerCargo WHERE GroupId = {Group}");
        await using var reader = await command.ExecuteReaderAsync();
        List<int> ids = [];
        while (await reader.ReadAsync()) ids.Add(reader.GetInt32(0));
        return [.. ids];
    }
}