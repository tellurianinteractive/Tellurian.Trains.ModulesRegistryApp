namespace ModulesRegistry.Database.Tests;

/// <summary>
/// Shows that the test database works: the schema is deployed with the project's collation.
/// </summary>
[TestClass]
public class TestDatabaseTests : DatabaseTest
{
    [TestMethod]
    public async Task DatabaseHasTheProjectCollation()
    {
        await using var command = Transaction.CreateCommand("SELECT CONVERT(NVARCHAR(128), DATABASEPROPERTYEX(DB_NAME(), 'Collation'))");
        Assert.AreEqual("Finnish_Swedish_CI_AS", await command.ExecuteScalarAsync());
    }
}