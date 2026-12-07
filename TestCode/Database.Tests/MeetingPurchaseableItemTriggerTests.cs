using ModulesRegistry.Database.Tests.GoldenMaster;

namespace ModulesRegistry.Database.Tests;

/// <summary>
/// The items a meeting's participants can buy, and their orders, go with what they belong to: the trigger <c>DeleteLayout</c> deletes a
/// layout's items and their orders, <c>DeleteMeetingParticipant</c> a participant's orders, and deleting a meeting (the trigger
/// <c>DeleteMeeting</c> and the cascading foreign key) deletes all its items and orders. An ordered item can't be deleted alone.
/// </summary>
[TestClass]
public class MeetingPurchaseableItemTriggerTests : DatabaseTest
{
    private const string MeetingName = "Item test meeting";

    [TestInitialize]
    public async Task SeedAsync()
    {
        await WaybillScenario.SeedAsync(Transaction); // For the group and the module standard.
        await Transaction.ExecuteScriptAsync($"""
            DECLARE @MeetingId INT, @LayoutId INT, @ParticipantId INT, @MeetingItemId INT, @LayoutItemId INT;
            INSERT INTO Meeting (OrganiserGroupId, CityName, Name, StartDate, EndDate, Status) VALUES (1, 'Alby', '{MeetingName}', '2026-06-05', '2026-06-07', 2);
            SET @MeetingId = SCOPE_IDENTITY();
            INSERT INTO Layout (MeetingId, OrganisingGroupId, PrimaryModuleStandardId, RegistrationOpeningDate, RegistrationClosingDate) VALUES (@MeetingId, 1, 1, '2026-01-01', '2026-05-01');
            SET @LayoutId = SCOPE_IDENTITY();
            INSERT INTO MeetingPurchaseableItem (MeetingId, LayoutId, Category, ItemPriceEuro) VALUES (@MeetingId, NULL, 1, 20);
            SET @MeetingItemId = SCOPE_IDENTITY();
            INSERT INTO MeetingPurchaseableItem (MeetingId, LayoutId, Category, ItemPriceEuro, AvailableDay1, AvailableDay2) VALUES (@MeetingId, @LayoutId, 2, 15, 1, 1);
            SET @LayoutItemId = SCOPE_IDENTITY();
            INSERT INTO MeetingParticipant (PersonId, MeetingId, RegistrationTime) VALUES (1, @MeetingId, '2026-03-01');
            SET @ParticipantId = SCOPE_IDENTITY();
            INSERT INTO MeetingParticipantPurchasedItem (MeetingParticipantId, MeetingPurchaseableItemId, Day, ItemPriceEuro, OrderedTime) VALUES
                (@ParticipantId, @MeetingItemId, NULL, 20, '2026-03-01'), (@ParticipantId, @LayoutItemId, 1, 15, '2026-03-01'), (@ParticipantId, @LayoutItemId, 2, 15, '2026-03-01');
            """);
    }

    [TestMethod]
    public async Task DeletingALayoutDeletesOnlyItsItems()
    {
        await Transaction.ExecuteScriptAsync($"DELETE FROM Layout WHERE MeetingId = (SELECT Id FROM Meeting WHERE Name = '{MeetingName}');");

        Assert.AreEqual(1, await ItemCountAsync());
        Assert.AreEqual(0, await ItemCountAsync("AND LayoutId IS NOT NULL"));
        Assert.AreEqual(1, await OrderCountAsync(), "The order of the meeting's item.");
    }

    // A participant is deleted only with the meeting (DeleteMeeting deletes the participants first).
    [TestMethod]
    public async Task DeletingAParticipantDeletesItsOrders()
    {
        await Transaction.ExecuteScriptAsync($"DELETE FROM MeetingParticipant WHERE MeetingId = (SELECT Id FROM Meeting WHERE Name = '{MeetingName}');");

        Assert.AreEqual(0, await OrderCountAsync());
        Assert.AreEqual(2, await ItemCountAsync());
    }

    [TestMethod]
    public async Task AnOrderedItemCannotBeDeleted()
    {
        await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() =>
            Transaction.ExecuteScriptAsync($"DELETE FROM MeetingPurchaseableItem WHERE MeetingId = (SELECT Id FROM Meeting WHERE Name = '{MeetingName}');"));
    }

    [TestMethod]
    public async Task AParticipantOrdersAnItemOncePerDay()
    {
        await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => Transaction.ExecuteScriptAsync($"""
            INSERT INTO MeetingParticipantPurchasedItem (MeetingParticipantId, MeetingPurchaseableItemId, Day, ItemPriceEuro, OrderedTime)
            SELECT MeetingParticipantId, MeetingPurchaseableItemId, Day, ItemPriceEuro, OrderedTime FROM MeetingParticipantPurchasedItem WHERE Day IS NULL
                AND MeetingParticipantId IN (SELECT Id FROM MeetingParticipant WHERE MeetingId = (SELECT Id FROM Meeting WHERE Name = '{MeetingName}'));
            """));
    }

    [TestMethod]
    public async Task DeletingAMeetingDeletesAllItsItems()
    {
        Assert.AreEqual(2, await ItemCountAsync());
        Assert.AreEqual(3, await OrderCountAsync());

        await Transaction.ExecuteScriptAsync($"DELETE FROM Meeting WHERE Name = '{MeetingName}';");

        Assert.AreEqual(0, await CountAsync("SELECT COUNT(*) FROM MeetingPurchaseableItem I LEFT JOIN Meeting M ON M.Id = I.MeetingId WHERE M.Id IS NULL"));
        Assert.AreEqual(0, await CountAsync("SELECT COUNT(*) FROM MeetingParticipantPurchasedItem P LEFT JOIN MeetingParticipant MP ON MP.Id = P.MeetingParticipantId WHERE MP.Id IS NULL"));
        Assert.AreEqual(0, await CountAsync($"SELECT COUNT(*) FROM Meeting WHERE Name = '{MeetingName}'"));
    }

    private Task<int> ItemCountAsync(string condition = "") =>
        CountAsync($"SELECT COUNT(*) FROM MeetingPurchaseableItem WHERE MeetingId = (SELECT Id FROM Meeting WHERE Name = '{MeetingName}') {condition}");

    private Task<int> OrderCountAsync() =>
        CountAsync($"SELECT COUNT(*) FROM MeetingParticipantPurchasedItem P INNER JOIN MeetingPurchaseableItem I ON I.Id = P.MeetingPurchaseableItemId WHERE I.MeetingId = (SELECT Id FROM Meeting WHERE Name = '{MeetingName}')");

    private async Task<int> CountAsync(string sql)
    {
        await using var command = Transaction.CreateCommand(sql);
        return (int)(await command.ExecuteScalarAsync())!;
    }
}