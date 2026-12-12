using System.Security.Claims;
using ModulesRegistry.Data.Api;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Database.Tests.GoldenMaster;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Database.Tests;

/// <summary>
/// Whose modules a user may choose in Module Draw, on SQL Server (in Services.Tests on SQLite), since the queries have nested
/// conditions that are translated differently.
/// </summary>
[TestClass]
public class ModuleForDrawingTests : DatabaseTest
{
    private static ClaimsPrincipal User(int personId, params Claim[] claims) => new(new ClaimsIdentity(
        [new Claim(AppClaimTypes.ObjectId, Guid.NewGuid().ToString()), new Claim(AppClaimTypes.UserId, $"{personId}"), new Claim(AppClaimTypes.PersonId, $"{personId}"), .. claims], "Test"));

    // In the waybill scenario Anna (1), Bjørn (2, Norway) and Cecilia (3) are members of the group (1), and all own modules; Cecilia also one in N scale.
    [TestMethod]
    public async Task OwnersAreGivenForADataAdministratorAndForACountry()
    {
        await WaybillScenario.SeedAsync(Transaction);
        await Transaction.ExecuteScriptAsync("UPDATE GroupMember SET IsDataAdministrator = 1 WHERE PersonId = 1");
        var target = new ModuleForDrawingService(new TransactionDbContextFactory(Transaction));
        var dataAdministrator = User(1);
        var globalAdministrator = User(2, new Claim(AppClaimTypes.GlobalAdministrator, "true"));

        Assert.AreEqual("Person1 Group1 Person2 Person3", Ids(await target.OwnersAsync(dataAdministrator, null)));
        Assert.AreEqual("Person1 Person3", Ids(await target.OwnersAsync(dataAdministrator, null, "se", "n")));
        Assert.AreEqual("Person2 Group1 Person1 Person3", Ids(await target.OwnersAsync(globalAdministrator, null, "se", "h0")));
        Assert.AreEqual("Person2 Person3", Ids(await target.OwnersAsync(globalAdministrator, "carls")));
        Assert.AreEqual("Person2", Ids(await target.OwnersAsync(globalAdministrator, null, "xx")));
        Assert.AreEqual(6, (await target.ModulesAsync(dataAdministrator, 3, null, "n")).Single().Id);
    }

    private static string Ids(IEnumerable<ModuleOwnerChoice> owners) => string.Join(' ', owners.Select(o => $"{o.Kind}{o.Id}"));
}
