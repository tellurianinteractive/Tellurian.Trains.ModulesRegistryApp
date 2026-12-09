using ModulesRegistry.Data.Extensions;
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
    public void ANewItemHasDefaultsFromTheMeeting()
    {
        var meeting = new Meeting { Id = 7, Layouts = [Layout(20, new DateTime(2026, 12, 1)), Layout(15, new DateTime(2026, 12, 10, 12, 0, 0))] };

        var item = meeting.NewPurchaseableItem();

        Assert.AreEqual(7, item.MeetingId);
        Assert.AreEqual(1, item.MaxPerParticipant);
        Assert.AreEqual(new DateTime(2026, 12, 10), item.LastRefundableDate, "The last registration day.");
        Assert.AreEqual(35, item.NumberAvailable, "The layouts' maximum participants together.");
    }

    [TestMethod]
    public void ANewItemIsUnlimitedWhenALayoutHasNoMaximum()
    {
        var meeting = new Meeting { Layouts = [Layout(20, new DateTime(2026, 12, 1)), Layout(null, new DateTime(2026, 12, 1))] };
        Assert.IsNull(meeting.NewPurchaseableItem().NumberAvailable);
        Assert.IsNull(new Meeting().NewPurchaseableItem().NumberAvailable, "No layouts.");
    }

    private static Layout Layout(int? maxParticipants, DateTime registrationClosing) =>
        new() { MaxNumberOfParticipants = maxParticipants, RegistrationClosingDate = registrationClosing, IsRegistrationPermitted = true };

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

    [TestMethod]
    [DataRow("en")]
    [DataRow("de")]
    [DataRow("da")]
    [DataRow("sv")]
    [DataRow("nb")]
    public void EveryCategoryHasAText(string language)
    {
        foreach (var category in Enum.GetValues<MeetingPurchaseableItemCategory>())
            Assert.IsFalse(string.IsNullOrWhiteSpace(Resources.AppTexts.Find(category.ToString(), new CultureInfo(language))), $"{category} has no text in {language}.");
    }

    [TestMethod]
    public void MembershipIsACategory()
    {
        var item = new MeetingPurchaseableItem { Category = (int)MeetingPurchaseableItemCategory.Membership };
        item.CorrectInput();
        Assert.AreEqual((int)MeetingPurchaseableItemCategory.Membership, item.Category);
    }

    [TestMethod]
    [DataRow("en")]
    [DataRow("de")]
    [DataRow("da")]
    [DataRow("sv")]
    [DataRow("nb")]
    public void EverySubtypeHasAText(string language)
    {
        foreach (var name in Enum.GetNames<AccommodationType>().Concat(Enum.GetNames<MealType>()))
            Assert.IsFalse(string.IsNullOrWhiteSpace(Resources.AppTexts.Find(name, new CultureInfo(language))), $"{name} has no text in {language}.");
    }

    [TestMethod]
    public void TheCategoryNameHasTheSubtype()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo("en-GB");
        Assert.AreEqual("Accommodation, Single room", new MeetingPurchaseableItem { Category = (int)MeetingPurchaseableItemCategory.Accommodation, Subtype = (int)AccommodationType.SingleRoom }.CategoryName);
        Assert.AreEqual("Meal, Lunch", new MeetingPurchaseableItem { Category = (int)MeetingPurchaseableItemCategory.Meal, Subtype = (int)MealType.Lunch }.CategoryName);
        Assert.AreEqual("Merchandise", new MeetingPurchaseableItem { Category = (int)MeetingPurchaseableItemCategory.Merchandise, Subtype = 1 }.CategoryName);
    }

    [TestMethod]
    [DataRow(AccommodationType.SingleRoom, null, 1)]
    [DataRow(AccommodationType.DoubleRoom, null, 2)]
    [DataRow(AccommodationType.SharedRoom, 6, 6)]
    [DataRow(AccommodationType.Floor, null, null)]
    public void ARoomIsForItsPersons(AccommodationType type, int? beds, int? expected) =>
        Assert.AreEqual(expected, new MeetingPurchaseableItem { Category = (int)MeetingPurchaseableItemCategory.Accommodation, Subtype = (int)type, Beds = beds }.PersonsPerRoom);

    [TestMethod]
    public void OnlyAccommodationIsASingleChoice()
    {
        Assert.IsTrue(MeetingPurchaseableItemCategory.Accommodation.IsSingleChoice);
        Assert.IsFalse(MeetingPurchaseableItemCategory.Meal.IsSingleChoice);
        Assert.IsTrue(MeetingPurchaseableItemCategory.Meal.HasSubtypes);
        Assert.IsFalse(MeetingPurchaseableItemCategory.Membership.HasSubtypes);
    }
}