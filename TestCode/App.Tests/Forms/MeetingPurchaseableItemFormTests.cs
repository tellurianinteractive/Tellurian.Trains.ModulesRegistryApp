using System.ComponentModel.DataAnnotations;
using ModulesRegistry.Data;
using ModulesRegistry.Forms.Meetings;

namespace ModulesRegistry.AppTests.Forms;

/// <summary>
/// The form of an item a meeting's participants can buy: the mapping to and from the entity, and its DataAnnotations run as the
/// server runs them.
/// </summary>
[TestClass]
public sealed class MeetingPurchaseableItemFormTests
{
    private static MeetingPurchaseableItem ExistingItem() => new()
    {
        Id = 5, MeetingId = 2, LayoutId = 3, Category = (int)MeetingPurchaseableItemCategory.Meal, Description = "Middag lördag", EnglishDescription = "Saturday dinner",
        NumberAvailable = 40, MaxPerParticipant = 2, ItemPriceEuro = 25.50m, ItemPriceLocal = 290m, IsMandatory = true,
        AvailableDay2 = true, AvailableDay3 = true, AvailableDay5 = true,
    };

    [TestMethod]
    public void RoundTripChangesNothing() => AssertSameValues(ExistingItem(), ExistingItem().AsFormData().AsEntity(ExistingItem()));

    [TestMethod]
    public void ANewItemBelongsToTheMeeting()
    {
        var created = ExistingItem().AsFormData().AsEntity(meetingId: 9);
        Assert.AreEqual(0, created.Id);
        Assert.AreEqual(9, created.MeetingId);
    }

    [TestMethod]
    public void EditKeepsTheMeeting()
    {
        var item = ExistingItem();
        Assert.AreSame(item, ExistingItem().AsFormData().AsEntity(item, meetingId: 99));
        Assert.AreEqual(2, item.MeetingId);
        Assert.AreEqual(5, item.Id);
    }

    [TestMethod]
    public void TheDaysAreMapped()
    {
        var form = ExistingItem().AsFormData();
        Assert.IsTrue(form is { Day1: false, Day2: true, Day3: true, Day4: false, Day5: true, Day6: false });
        form.Day2 = false;
        CollectionAssert.AreEqual(new[] { 3, 5 }, form.AsEntity(ExistingItem()).AvailableDays.ToArray());
    }

    [TestMethod]
    public void AValidFormHasNoErrors() => Assert.IsEmpty(InvalidMembers(ExistingItem().AsFormData()));

    [TestMethod]
    public void ANewFormNeedsACategory()
    {
        var form = new MeetingPurchaseableItem().AsFormData();
        CollectionAssert.AreEqual(new[] { nameof(MeetingPurchaseableItemFormData.Category) }, InvalidMembers(form));
    }

    [TestMethod]
    public void PricesAreWithinRangeAndAtLeastOneIsAvailable()
    {
        var form = ExistingItem().AsFormData();
        form.ItemPriceEuro = -100001;
        form.ItemPriceLocal = 10000000;
        form.NumberAvailable = 0;
        form.MaxPerParticipant = 0;
        CollectionAssert.AreEquivalent(new[] { nameof(MeetingPurchaseableItemFormData.ItemPriceEuro), nameof(MeetingPurchaseableItemFormData.ItemPriceLocal), nameof(MeetingPurchaseableItemFormData.NumberAvailable), nameof(MeetingPurchaseableItemFormData.MaxPerParticipant) }, InvalidMembers(form));
    }

    [TestMethod]
    public void ADiscountWithANegativePriceIsValidInTheForm()
    {
        // Only an item applied automatically with the item it requires may have one; MeetingService checks that.
        var form = ExistingItem().AsFormData();
        form.ItemPriceEuro = -13;
        form.ItemPriceLocal = -150;
        form.RequiredItemId = 1;
        form.IsAppliedAutomatically = true;
        Assert.IsEmpty(InvalidMembers(form));
        var entity = form.AsEntity(ExistingItem());
        Assert.AreEqual(1, entity.RequiredItemId);
        Assert.IsTrue(entity.IsAppliedAutomatically);
    }

    [TestMethod]
    public void TheCategorysOwnSubtypeIsSaved()
    {
        var form = ExistingItem().AsFormData();
        form.Category = (int)MeetingPurchaseableItemCategory.Accommodation;
        form.AccommodationType = (int)AccommodationType.SharedRoom;
        form.MealType = (int)MealType.Dinner; // Posted from the hidden list.
        form.Beds = 6;
        form.NightBefore = true;

        var entity = form.AsEntity(ExistingItem());

        Assert.AreEqual((int)AccommodationType.SharedRoom, entity.Subtype);
        Assert.AreEqual(6, entity.Beds);
        Assert.IsTrue(entity.AvailableNightBefore);
        Assert.AreEqual((int)AccommodationType.SharedRoom, entity.AsFormData().AccommodationType);
        Assert.IsNull(entity.AsFormData().MealType);
    }

    [TestMethod]
    public void AFreeItemWithoutLocalPriceOrDescriptionIsValid()
    {
        var form = ExistingItem().AsFormData();
        form.ItemPriceEuro = 0;
        form.ItemPriceLocal = null;
        form.Description = null;
        form.NumberAvailable = null; // No limit.
        form.MaxPerParticipant = null;
        form.EnglishDescription = null;
        Assert.IsEmpty(InvalidMembers(form));
    }

    [TestMethod]
    [DataRow(null, 290.0, DisplayName = "Only the local currency")]
    [DataRow(25.5, null, DisplayName = "Only euro")]
    public void OnePriceIsEnough(double? priceEuro, double? priceLocal)
    {
        var form = ExistingItem().AsFormData();
        form.ItemPriceEuro = (decimal?)priceEuro;
        form.ItemPriceLocal = (decimal?)priceLocal;
        Assert.IsEmpty(InvalidMembers(form));
    }

    [TestMethod]
    public void WithoutAnyPriceTheEuroPriceIsInvalid()
    {
        var form = ExistingItem().AsFormData();
        form.ItemPriceEuro = null;
        form.ItemPriceLocal = null;
        CollectionAssert.AreEqual(new[] { nameof(MeetingPurchaseableItemFormData.ItemPriceEuro) }, InvalidMembers(form));
    }

    [TestMethod]
    public void DescriptionsHaveAtMost50Characters()
    {
        var form = ExistingItem().AsFormData();
        form.Description = new string('a', MeetingPurchaseableItem.DescriptionMaxLength + 1);
        form.EnglishDescription = new string('a', MeetingPurchaseableItem.DescriptionMaxLength + 1);
        CollectionAssert.AreEquivalent(new[] { nameof(MeetingPurchaseableItemFormData.Description), nameof(MeetingPurchaseableItemFormData.EnglishDescription) }, InvalidMembers(form));
    }

    private static void AssertSameValues<T>(T expected, T actual)
    {
        foreach (var property in typeof(T).GetProperties().Where(p => p.CanWrite && (p.PropertyType.IsValueType || p.PropertyType == typeof(string))))
            Assert.AreEqual(property.GetValue(expected), property.GetValue(actual), property.Name);
    }

    private static string[] InvalidMembers(object form)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(form, new ValidationContext(form), results, validateAllProperties: true);
        return [.. results.SelectMany(r => r.MemberNames).Distinct()];
    }
}