using System.Globalization;

namespace ModulesRegistry.Data.Tests;

/// <summary>
/// An item a meeting's participants can buy, as lists show it: the description in the language of the meeting's country for readers
/// who use it, else in English, and the other one when only one is given; and the days it is available.
/// </summary>
[TestClass]
public sealed class MeetingPurchaseableItemTests
{
    private static readonly Country Sweden = new() { Id = 1, EnglishName = "Sweden", DomainSuffix = "se", Languages = "sv" };

    private static MeetingPurchaseableItem Lunch(string? local = "Lunch med sill", string? english = "Lunch with herring") =>
        new() { Category = (int)MeetingPurchaseableItemCategory.Meal, Description = local, EnglishDescription = english };

    [TestMethod]
    [DataRow("sv-SE", "Lunch med sill", DisplayName = "A reader of the country's language")]
    [DataRow("de-DE", "Lunch with herring", DisplayName = "A reader of another language")]
    [DataRow("en-GB", "Lunch with herring", DisplayName = "An English reader")]
    public void TheDescriptionFollowsTheReadersLanguage(string culture, string expected)
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo(culture);
        Assert.AreEqual(expected, Lunch().DescriptionIn(Sweden));
    }

    [TestMethod]
    public void WithOnlyOneDescriptionThatOneIsShown()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        Assert.AreEqual("Lunch med sill", Lunch(english: null).DescriptionIn(Sweden));
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
        Assert.AreEqual("Lunch with herring", Lunch(local: null).DescriptionIn(Sweden));
    }

    [TestMethod]
    public void WithoutDescriptionOnlyTheCategoryIsShown()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo("en-GB");
        Assert.AreEqual("Meal", Lunch(null, null).DisplayName(Sweden));
        Assert.AreEqual("Meal: Lunch with herring", Lunch().DisplayName(Sweden));
    }

    [TestMethod]
    public void DaysAfterTheMeetingAreUnchecked()
    {
        var item = new MeetingPurchaseableItem { AvailableDay1 = true, AvailableDay3 = true, AvailableDay4 = true, AvailableDay6 = true };
        item.KeepDaysWithin(3);
        CollectionAssert.AreEqual(new[] { 1, 3 }, item.AvailableDays.ToArray());
    }
}