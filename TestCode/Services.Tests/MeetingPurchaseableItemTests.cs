using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Implementations;
using System.Security.Claims;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// The items a meeting's participants can buy (<see cref="MeetingService.SavePurchaseableItemAsync"/>): only the meeting's organisers
/// add, change and delete them; an item stays with its meeting; a local price is kept only when the meeting's country has a currency
/// other than the euro.
/// </summary>
[TestClass]
public sealed class MeetingPurchaseableItemTests
{
    private const int Sweden = 1, Germany = 2;
    private const int OrganiserGroupMeetingAdministrator = 1, OrganiserGroupMember = 2, Stranger = 3;
    private const int SwedishGroup = 1, GermanGroup = 2;
    private const int SwedishMeeting = 1, GermanMeeting = 2;
    private const int SwedishItem = 1, GermanItem = 2;
    private const int SwedishLayout = 1, GermanLayout = 2;

    private SqliteDbContextFactory _factory = null!;
    private MeetingService _target = null!;

    private static ClaimsPrincipal Principal(int personId, int countryId = Sweden, params Claim[] extra) => new(new ClaimsIdentity(
    [
        new Claim(AppClaimTypes.ObjectId, Guid.NewGuid().ToString()),
        new Claim(AppClaimTypes.UserId, personId.ToString()),
        new Claim(AppClaimTypes.PersonId, personId.ToString()),
        new Claim(AppClaimTypes.CountryId, countryId.ToString()),
        .. extra,
    ], "Test"));

    private static ClaimsPrincipal Organiser => Principal(OrganiserGroupMeetingAdministrator);
    private static ClaimsPrincipal GlobalAdministrator => Principal(Stranger, Germany, new Claim(AppClaimTypes.GlobalAdministrator, "true"));

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(
            new Country { Id = Sweden, EnglishName = "Sweden", DomainSuffix = "se", Languages = "sv", Currency = "SEK" },
            new Country { Id = Germany, EnglishName = "Germany", DomainSuffix = "de", Languages = "de", Currency = "EUR" });
        await _factory.SeedAsync([.. Enumerable.Range(1, 3).Select(id => (object)new Person { Id = id, FirstName = "First", LastName = $"Last{id}", CityName = "City", CountryId = Sweden })]);
        await _factory.SeedAsync(NewGroup(SwedishGroup, Sweden), NewGroup(GermanGroup, Germany));
        await _factory.SeedAsync(
            new GroupMember { Id = 1, GroupId = SwedishGroup, PersonId = OrganiserGroupMeetingAdministrator, IsMeetingAdministrator = true },
            new GroupMember { Id = 2, GroupId = GermanGroup, PersonId = OrganiserGroupMeetingAdministrator, IsMeetingAdministrator = true },
            new GroupMember { Id = 3, GroupId = SwedishGroup, PersonId = OrganiserGroupMember, IsGroupAdministrator = true });
        await _factory.SeedAsync(NewMeeting(SwedishMeeting, SwedishGroup), NewMeeting(GermanMeeting, GermanGroup));
        await _factory.SeedAsync(new Scale { Id = 1, ShortName = "H0", Denominator = 87 });
        await _factory.SeedAsync(new ModuleStandard { Id = 1, ShortName = "Fremo H0", ScaleId = 1, TrackSystem = "Track", PreferredTheme = "Europe" });
        await _factory.SeedAsync(NewLayout(SwedishLayout, SwedishMeeting, SwedishGroup), NewLayout(GermanLayout, GermanMeeting, GermanGroup));
        await _factory.SeedAsync(NewItem(SwedishItem, SwedishMeeting), NewItem(GermanItem, GermanMeeting));
        _target = new MeetingService(_factory, new TestTime());
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task AnOrganiserAddsAnItem()
    {
        var (count, _, saved) = await _target.SavePurchaseableItemAsync(Organiser,
            new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = (int)MeetingPurchaseableItemCategory.Meal, Subtype = (int)MealType.Dinner, Description = " middag lördag ", EnglishDescription = "saturday dinner", MaxPerParticipant = 1, ItemPriceEuro = 25.555m, ItemPriceLocal = 290m, NumberAvailable = 40 });

        Assert.AreEqual(1, count);
        var stored = await Stored(saved!.Id);
        Assert.AreEqual("Middag lördag", stored.Description);
        Assert.AreEqual("Saturday dinner", stored.EnglishDescription);
        Assert.AreEqual(1, stored.MaxPerParticipant);
        Assert.AreEqual(25.56m, stored.ItemPriceEuro);
        Assert.AreEqual(290m, stored.ItemPriceLocal);
        Assert.AreEqual(40, stored.NumberAvailable);
    }

    [TestMethod]
    public async Task AGlobalAdministratorChangesAnItem()
    {
        var item = await Stored(SwedishItem);
        item.IsMandatory = true;

        Assert.AreEqual(1, (await _target.SavePurchaseableItemAsync(GlobalAdministrator, item)).Count);
        Assert.IsTrue((await Stored(SwedishItem)).IsMandatory);
    }

    [TestMethod]
    [DataRow(OrganiserGroupMember, DisplayName = "Group administrator, not meeting administrator")]
    [DataRow(Stranger, DisplayName = "Another user")]
    public async Task OthersMayNotSaveOrDelete(int personId)
    {
        var item = await Stored(SwedishItem);
        item.ItemPriceEuro = 1;

        Assert.AreEqual(0, (await _target.SavePurchaseableItemAsync(Principal(personId), item)).Count);
        Assert.AreEqual(0, (await _target.SavePurchaseableItemAsync(Principal(personId), NewItem(0, SwedishMeeting))).Count);
        Assert.AreEqual(0, (await _target.DeletePurchaseableItemAsync(Principal(personId), SwedishMeeting, SwedishItem)).Count);
        Assert.AreEqual(10m, (await Stored(SwedishItem)).ItemPriceEuro);
    }

    [TestMethod]
    public async Task AnItemStaysWithItsMeeting()
    {
        var item = await Stored(GermanItem);
        item.MeetingId = SwedishMeeting; // An organiser of both meetings.

        Assert.AreEqual(0, (await _target.SavePurchaseableItemAsync(Organiser, item)).Count);
        Assert.AreEqual(GermanMeeting, (await Stored(GermanItem)).MeetingId);
        Assert.AreEqual(-1, (await _target.DeletePurchaseableItemAsync(Organiser, SwedishMeeting, GermanItem)).Count, "Another meeting's item.");
    }

    [TestMethod]
    public async Task AMeetingInAnEuroCountryHasNoLocalPrice()
    {
        var (count, _, saved) = await _target.SavePurchaseableItemAsync(Organiser, new MeetingPurchaseableItem { MeetingId = GermanMeeting, Category = 1, ItemPriceEuro = 30, ItemPriceLocal = 30 });

        Assert.AreEqual(1, count);
        Assert.IsNull((await Stored(saved!.Id)).ItemPriceLocal);
    }

    [TestMethod]
    public async Task AnItemCanHaveOnlyALocalPrice()
    {
        var (count, _, saved) = await _target.SavePurchaseableItemAsync(Organiser, new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = 1, ItemPriceLocal = 0 });

        Assert.AreEqual(1, count);
        var stored = await Stored(saved!.Id);
        Assert.IsNull(stored.ItemPriceEuro, "Euro not accepted.");
        Assert.AreEqual(0m, stored.ItemPriceLocal, "Free.");
    }

    [TestMethod]
    [DataRow(SwedishMeeting, null, DisplayName = "No price")]
    [DataRow(GermanMeeting, 30.0, DisplayName = "Only a local price in an euro country")]
    public async Task AnItemWithoutAnyPriceIsNotSaved(int meetingId, double? priceLocal)
    {
        var (count, message, _) = await _target.SavePurchaseableItemAsync(Organiser, new MeetingPurchaseableItem { MeetingId = meetingId, Category = 1, ItemPriceLocal = (decimal?)priceLocal });

        Assert.AreEqual(0, count);
        Assert.AreEqual(Resources.Strings.PriceMustBeGiven, message);
    }

    [TestMethod]
    public async Task AnUnknownCategoryIsOther()
    {
        var (_, _, saved) = await _target.SavePurchaseableItemAsync(Organiser, new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = 77, ItemPriceEuro = 5 });

        Assert.AreEqual((int)MeetingPurchaseableItemCategory.Other, (await Stored(saved!.Id)).Category);
    }

    [TestMethod]
    public async Task OnlyTheMeetingsDaysAreKept()
    {
        // The meeting has three days.
        var item = NewItem(0, SwedishMeeting);
        for (var day = 1; day <= 6; day++) item.SetAvailableDay(day, day % 2 == 1);

        var (_, _, saved) = await _target.SavePurchaseableItemAsync(Organiser, item);

        CollectionAssert.AreEqual(new[] { 1, 3 }, (await Stored(saved!.Id)).AvailableDays.ToArray());
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(0)]
    public async Task NoNumberAvailableIsNoLimit(int? number)
    {
        var item = NewItem(0, SwedishMeeting);
        item.NumberAvailable = number;
        item.MaxPerParticipant = number;

        var (_, _, saved) = await _target.SavePurchaseableItemAsync(Organiser, item);

        var stored = await Stored(saved!.Id);
        Assert.IsNull(stored.NumberAvailable);
        Assert.IsNull(stored.MaxPerParticipant);
    }

    [TestMethod]
    public async Task AnItemMayBeForTheParticipantsOfOneOfTheMeetingsLayouts()
    {
        var item = NewItem(0, SwedishMeeting);
        item.LayoutId = SwedishLayout;
        var (count, _, saved) = await _target.SavePurchaseableItemAsync(Organiser, item);
        Assert.AreEqual(1, count);
        Assert.AreEqual(SwedishLayout, (await Stored(saved!.Id)).LayoutId);

        var otherMeetingsLayout = NewItem(0, SwedishMeeting);
        otherMeetingsLayout.LayoutId = GermanLayout; // An organiser of both meetings.
        Assert.AreEqual(0, (await _target.SavePurchaseableItemAsync(Organiser, otherMeetingsLayout)).Count);
    }

    [TestMethod]
    public async Task AnItemWithoutDaysIsForTheWholeMeeting() =>
        Assert.IsEmpty((await Stored(SwedishItem)).AvailableDays);

    [TestMethod]
    public async Task AnOrderedItemIsNotDeleted()
    {
        await _factory.SeedAsync(new MeetingParticipant { Id = 1, MeetingId = SwedishMeeting, PersonId = Stranger, RegistrationTime = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero) });
        await _factory.SeedAsync(new MeetingParticipantPurchasedItem { MeetingParticipantId = 1, MeetingPurchaseableItemId = SwedishItem, ItemPriceEuro = 10, OrderedTime = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero) });

        CollectionAssert.AreEquivalent(new[] { SwedishItem }, (await _target.OrderedItemIdsAsync(SwedishMeeting)).ToArray());
        Assert.AreEqual(0, (await _target.DeletePurchaseableItemAsync(Organiser, SwedishMeeting, SwedishItem)).Count);
        Assert.IsNotNull(await Stored(SwedishItem));
    }

    [TestMethod]
    public async Task ALayoutWithOrderedItemsIsNotDeleted()
    {
        var item = NewItem(3, SwedishMeeting);
        item.LayoutId = SwedishLayout;
        await _factory.SeedAsync(item);
        await _factory.SeedAsync(new MeetingParticipant { Id = 1, MeetingId = SwedishMeeting, PersonId = Stranger, RegistrationTime = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero) });
        await _factory.SeedAsync(new MeetingParticipantPurchasedItem { MeetingParticipantId = 1, MeetingPurchaseableItemId = 3, ItemPriceEuro = 10, OrderedTime = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero) });

        Assert.AreEqual(0, (await _target.DeleteLayoutAsync(Organiser, SwedishMeeting, SwedishLayout)).Count);
        await using var dbContext = _factory.CreateDbContext();
        Assert.IsNotNull(await dbContext.Layouts.FindAsync(SwedishLayout));
    }

    [TestMethod]
    public async Task AnOrganiserDeletesAnItem()
    {
        Assert.AreEqual(1, (await _target.DeletePurchaseableItemAsync(Organiser, SwedishMeeting, SwedishItem)).Count);
        await using var dbContext = _factory.CreateDbContext();
        Assert.IsNull(await dbContext.MeetingPurchaseableItems.FindAsync(SwedishItem));
    }

    [TestMethod]
    public async Task TheMeetingIsReadWithItsItems()
    {
        var meeting = await _target.FindByIdAsync(SwedishMeeting);

        Assert.AreEqual(SwedishItem, meeting!.PurchaseableItems.Single().Id);
        Assert.AreEqual("SEK", meeting.OrganiserGroup.Country.LocalCurrency());
    }

    [TestMethod]
    public async Task AMemberDiscountRequiresTheMembershipAndIsAppliedAutomatically()
    {
        var membership = await SavedItem(new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = (int)MeetingPurchaseableItemCategory.Membership, ItemPriceEuro = 9, ItemPriceLocal = 100 });
        var (count, _, discount) = await _target.SavePurchaseableItemAsync(Organiser,
            new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = (int)MeetingPurchaseableItemCategory.Membership, ItemPriceEuro = -13, ItemPriceLocal = -150, RequiredItemId = membership.Id, IsAppliedAutomatically = true, IsMandatory = true });

        Assert.AreEqual(1, count);
        var stored = await Stored(discount!.Id);
        Assert.AreEqual(membership.Id, stored.RequiredItemId);
        Assert.IsTrue(stored.IsAppliedAutomatically);
        Assert.AreEqual(-150m, stored.ItemPriceLocal);
        Assert.IsFalse(stored.IsMandatory, "It follows the item it requires.");
    }

    [TestMethod]
    [DataRow(-13, null, false, DisplayName = "Negative price, not applied automatically")]
    [DataRow(13, -150, false, DisplayName = "Negative local price, not applied automatically")]
    [DataRow(-13, null, true, DisplayName = "Applied automatically without a required item")]
    public async Task OnlyAnItemAppliedAutomaticallyWithAnotherHasANegativePrice(int priceEuro, int? priceLocal, bool isAppliedAutomatically)
    {
        var (count, message, _) = await _target.SavePurchaseableItemAsync(Organiser,
            new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = 1, ItemPriceEuro = priceEuro, ItemPriceLocal = priceLocal, IsAppliedAutomatically = isAppliedAutomatically });

        Assert.AreEqual(0, count);
        Assert.AreEqual(Resources.Strings.NegativePriceOnlyWhenAppliedAutomatically, message);
    }

    [TestMethod]
    public async Task AnItemNotRequiringAnotherIsNotAppliedAutomatically()
    {
        var item = await SavedItem(new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = 1, ItemPriceEuro = 5, IsAppliedAutomatically = true });

        Assert.IsFalse((await Stored(item.Id)).IsAppliedAutomatically);
    }

    [TestMethod]
    public async Task ARequiredItemDoesNotItselfRequireAnItem()
    {
        var addOn = await SavedItem(new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = 1, ItemPriceEuro = 5, RequiredItemId = SwedishItem });

        var (count, message, _) = await _target.SavePurchaseableItemAsync(Organiser, new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = 1, ItemPriceEuro = 5, RequiredItemId = addOn.Id });
        Assert.AreEqual(0, count, "One level only.");
        Assert.AreEqual(Resources.Strings.RequiredItemNotValid, message);

        var required = await Stored(SwedishItem);
        required.RequiredItemId = addOn.Id;
        Assert.AreEqual(0, (await _target.SavePurchaseableItemAsync(Organiser, required)).Count, "Required by another item.");
        Assert.IsNull((await Stored(SwedishItem)).RequiredItemId);
    }

    [TestMethod]
    public async Task AnItemDoesNotRequireItselfOrAnotherMeetingsItem()
    {
        var item = await Stored(SwedishItem);
        item.RequiredItemId = SwedishItem;
        Assert.AreEqual(0, (await _target.SavePurchaseableItemAsync(Organiser, item)).Count);

        item.RequiredItemId = GermanItem; // An organiser of both meetings.
        Assert.AreEqual(0, (await _target.SavePurchaseableItemAsync(Organiser, item)).Count);
        Assert.IsNull((await Stored(SwedishItem)).RequiredItemId);
    }

    [TestMethod]
    public async Task AnItemRequiresAnItemForAllParticipantsOrItsOwnLayout()
    {
        var layoutItem = await SavedItem(new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = 1, ItemPriceEuro = 5, LayoutId = SwedishLayout });

        Assert.AreEqual(1, (await _target.SavePurchaseableItemAsync(Organiser, new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = 1, ItemPriceEuro = 5, LayoutId = SwedishLayout, RequiredItemId = layoutItem.Id })).Count, "The same layout.");
        Assert.AreEqual(1, (await _target.SavePurchaseableItemAsync(Organiser, new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = 1, ItemPriceEuro = 5, LayoutId = SwedishLayout, RequiredItemId = SwedishItem })).Count, "An item for all participants.");
        Assert.AreEqual(0, (await _target.SavePurchaseableItemAsync(Organiser, new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = 1, ItemPriceEuro = 5, RequiredItemId = layoutItem.Id })).Count, "All participants can't require a layout's item.");
    }

    [TestMethod]
    public async Task AnItemOthersRequireStaysForTheirParticipantsAndIsNotDeleted()
    {
        await SavedItem(new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = 1, ItemPriceEuro = 5, RequiredItemId = SwedishItem });

        var required = await Stored(SwedishItem);
        required.LayoutId = SwedishLayout;
        Assert.AreEqual(0, (await _target.SavePurchaseableItemAsync(Organiser, required)).Count, "The item requiring it is for all participants.");

        Assert.AreEqual((0, Resources.Strings.RequiredByOtherItems), await _target.DeletePurchaseableItemAsync(Organiser, SwedishMeeting, SwedishItem));
        Assert.IsNotNull(await Stored(SwedishItem));
    }

    [TestMethod]
    [DataRow(MeetingPurchaseableItemCategory.Accommodation)]
    [DataRow(MeetingPurchaseableItemCategory.Meal)]
    public async Task AccommodationAndMealsHaveASubtype(MeetingPurchaseableItemCategory category)
    {
        var (count, message, _) = await _target.SavePurchaseableItemAsync(Organiser, new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = (int)category, ItemPriceEuro = 5 });

        Assert.AreEqual(0, count);
        Assert.AreEqual(Resources.Strings.SubtypeMustBeSelected, message);
    }

    [TestMethod]
    public async Task ASubtypeOfAnotherCategoryIsNotKept()
    {
        var item = await SavedItem(new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = (int)MeetingPurchaseableItemCategory.Merchandise, Subtype = 2, Beds = 4, ItemPriceEuro = 5, AvailableNightBefore = true });

        var stored = await Stored(item.Id);
        Assert.IsNull(stored.Subtype);
        Assert.IsNull(stored.Beds);
        Assert.IsFalse(stored.AvailableNightBefore);
    }

    [TestMethod]
    [DataRow(null, DisplayName = "No beds")]
    [DataRow(1, DisplayName = "Too few")]
    [DataRow(21, DisplayName = "Too many")]
    public async Task ASharedRoomHasItsBeds(int? beds)
    {
        var (count, _, _) = await _target.SavePurchaseableItemAsync(Organiser,
            new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = (int)MeetingPurchaseableItemCategory.Accommodation, Subtype = (int)AccommodationType.SharedRoom, Beds = beds, ItemPriceEuro = 60 });

        Assert.AreEqual(0, count);
    }

    [TestMethod]
    public async Task AnAccommodationIsOrderedForTheNightsAroundTheMeeting()
    {
        // The meeting is three days: the nights after day 1 and 2 are between its days, after day 3 is after the last day.
        var item = await SavedItem(new MeetingPurchaseableItem
        {
            MeetingId = SwedishMeeting, Category = (int)MeetingPurchaseableItemCategory.Accommodation, Subtype = (int)AccommodationType.SharedRoom, Beds = 6,
            ItemPriceEuro = 30, AvailableNightBefore = true, AvailableDay1 = true, AvailableDay2 = true, AvailableDay3 = true, AvailableDay4 = true,
        });

        var stored = await Stored(item.Id);
        Assert.AreEqual(6, stored.PersonsPerRoom);
        Assert.IsTrue(stored.AvailableNightBefore);
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, stored.AvailableDays.ToArray(), "Not after the night after the last day.");
    }

    private async Task<MeetingPurchaseableItem> SavedItem(MeetingPurchaseableItem item)
    {
        var (count, message, saved) = await _target.SavePurchaseableItemAsync(Organiser, item);
        Assert.AreEqual(1, count, message);
        return saved!;
    }

    private async Task<MeetingPurchaseableItem> Stored(int id)
    {
        await using var dbContext = _factory.CreateDbContext();
        return (await dbContext.MeetingPurchaseableItems.FindAsync(id))!;
    }

    private static Group NewGroup(int id, int countryId) => new() { Id = id, CountryId = countryId, FullName = $"Group {id}", ShortName = $"G{id}", Category = "Club", CityName = "City" };

    private static Meeting NewMeeting(int id, int organiserGroupId) => new()
    {
        Id = id,
        OrganiserGroupId = organiserGroupId,
        Name = $"Meeting {id}",
        CityName = "City",
        VenueName = "Venue",
        StartDate = new DateTime(2026, 12, 10),
        EndDate = new DateTime(2026, 12, 12),
    };

    private static Layout NewLayout(int id, int meetingId, int groupId) => new()
    {
        Id = id,
        MeetingId = meetingId,
        OrganisingGroupId = groupId,
        PrimaryModuleStandardId = 1,
        RegistrationOpeningDate = new DateTime(2026, 11, 1),
        RegistrationClosingDate = new DateTime(2026, 12, 1),
    };

    private static MeetingPurchaseableItem NewItem(int id, int meetingId) => new()
    {
        Id = id,
        MeetingId = meetingId,
        Category = (int)MeetingPurchaseableItemCategory.ParticipationFee,
        ItemPriceEuro = 10,
        NumberAvailable = 100,
    };

    private sealed class TestTime : ITimeProvider
    {
        public DateTime LocalTime { get; set; } = new(2026, 12, 1);
        public DateTimeOffset Now => new(LocalTime, TimeSpan.FromHours(1));
        public DateOnly Today => DateOnly.FromDateTime(LocalTime);
    }
}