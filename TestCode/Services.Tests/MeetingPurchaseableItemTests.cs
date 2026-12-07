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
            new MeetingPurchaseableItem { MeetingId = SwedishMeeting, Category = (int)MeetingPurchaseableItemCategory.Meal, Description = " middag lördag ", EnglishDescription = "saturday dinner", MaxPerParticipant = 1, ItemPriceEuro = 25.555m, ItemPriceLocal = 290m, NumberAvailable = 40 });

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