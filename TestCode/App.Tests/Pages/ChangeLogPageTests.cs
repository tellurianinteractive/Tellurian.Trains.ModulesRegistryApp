using Microsoft.AspNetCore.Authorization;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Pages.Administration;
using ChangeLogComponent = ModulesRegistry.Pages.Administration.ChangeLog;

namespace ModulesRegistry.AppTests.Pages;

/// <summary>Who may open the change log page, and its days from the query string.</summary>
[TestClass]
public sealed class ChangeLogPageTests
{
    private static readonly DateOnly Today = new(2026, 12, 19);

    [TestMethod]
    public void OnlyGlobalAdministratorsMayOpenIt()
    {
        var policies = typeof(ChangeLogComponent).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).Cast<AuthorizeAttribute>().Select(a => a.Policy).ToArray();

        CollectionAssert.AreEqual(new[] { AppPolicyNames.GlobalAdmin }, policies);
    }

    [TestMethod]
    public void TheLastThirtyDaysAreShownFirst() => Assert.AreEqual(new DateOnly(2026, 11, 19), ChangeLogQuery.From(null, Today));

    [TestMethod]
    [DataRow("")]
    [DataRow("0202-12-01")]
    [DataRow("9999-12-31")]
    [DataRow("yesterday")]
    public void AnEmptiedOrUnusableDayIsNoLimit(string value)
    {
        Assert.IsNull(ChangeLogQuery.From(value, Today));
        Assert.IsNull(ChangeLogQuery.Day(value));
    }

    [TestMethod]
    public void AGivenDayIsUsed()
    {
        Assert.AreEqual(new DateOnly(2026, 12, 1), ChangeLogQuery.From("2026-12-01", Today));
        Assert.AreEqual("2026-12-01", ChangeLogQuery.FieldValue(ChangeLogQuery.Day("2026-12-01")));
    }
}
