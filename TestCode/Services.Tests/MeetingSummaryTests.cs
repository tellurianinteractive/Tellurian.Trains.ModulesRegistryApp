using ModulesRegistry.Data;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// Meetings, their layouts and the meeting venues for other systems (the MCP server): upcoming meetings by default, internal meetings
/// never, cancelled ones only when asked, the link and texts shown, venues only when marked as meeting venues, and no persons.
/// </summary>
[TestClass]
public sealed class MeetingSummaryTests
{
    private const int Sweden = 1, Denmark = 2;
    private const int Club = 1, DanishClub = 2;
    private const int Hall = 1, Garage = 2, DanishHall = 3;
    private const int Upcoming = 1, Past = 2, Internal = 3, Cancelled = 4, DanishMarket = 5, AtGarage = 6;
    private const int H0Layout = 1, NLayout = 2;
    private static readonly DateTime Today = new(2027, 3, 1, 12, 0, 0);
    private SqliteDbContextFactory _factory = null!;

    private MeetingSummaryService Service => new(_factory, new TestTime { LocalTime = Today });

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(
            new Country { Id = Sweden, EnglishName = "Sweden", IsoCode = "se", DomainSuffix = "se", Languages = "sv" },
            new Country { Id = Denmark, EnglishName = "Denmark", IsoCode = "dk", DomainSuffix = "dk", Languages = "da" });
        await _factory.SeedAsync(new Scale { Id = 1, ShortName = "H0", Denominator = 87 }, new Scale { Id = 2, ShortName = "N", Denominator = 160 });
        await _factory.SeedAsync(
            new ModuleStandard { Id = 1, ShortName = "FREMO/H0-RE", ScaleId = 1, TrackSystem = "Track", PreferredTheme = "Europe" },
            new ModuleStandard { Id = 2, ShortName = "FREMO/N-RE", ScaleId = 2, TrackSystem = "Track", PreferredTheme = "Europe" });
        await _factory.SeedAsync(
            new Person { Id = 1, FirstName = "Anna", LastName = "Andersson", CityName = "Värnamo", CountryId = Sweden },
            new Person { Id = 2, FirstName = "Bo", LastName = "Berg", CityName = "Växjö", CountryId = Sweden });
        await _factory.SeedAsync(
            new Group { Id = Club, CountryId = Sweden, FullName = "Värnamo modulklubb", ShortName = "VMK", Category = "Club", CityName = "Värnamo" },
            new Group { Id = DanishClub, CountryId = Denmark, FullName = "Odense modelbaneklub", ShortName = "OMK", Category = "Club", CityName = "Odense" });
        await _factory.SeedAsync(
            new Locality { Id = Hall, CountryId = Sweden, Name = "Sporthallen", StreetAddress = "Storgatan 1", PostalCode = "331 30", PostalName = "Värnamo", NearCityName = "Jönköping", Latitude = 57.18m, Longitude = 14.04m, IsMeetingVenue = true,
                Description = "Parkering vid entrén. [sv] Lastkaj på baksidan [en] Loading dock at the back" },
            new Locality { Id = Garage, CountryId = Sweden, Name = "Annas garage", StreetAddress = "Hemvägen 2", PostalName = "Växjö", IsModuleStorage = true },
            new Locality { Id = DanishHall, CountryId = Denmark, Name = "Idrætshallen", PostalName = "Odense", IsMeetingVenue = true });
        await _factory.SeedAsync(
            NewMeeting(Upcoming, "Värnamoträffen", new DateTime(2027, 4, 10), venueId: Hall),
            NewMeeting(Past, "Höstträffen", new DateTime(2027, 1, 10), venueId: Hall),
            NewMeeting(Internal, "Klubbkväll", new DateTime(2027, 4, 1), venueId: Hall, isInternal: true),
            NewMeeting(Cancelled, "Inställd träff", new DateTime(2027, 5, 1), status: MeetingStatus.Canceled),
            NewMeeting(DanishMarket, "Odense marked", new DateTime(2027, 6, 5, 10, 0, 0), venueId: DanishHall, groupId: DanishClub, type: MeetingType.Market),
            NewMeeting(AtGarage, "Garageträff", new DateTime(2027, 7, 1), venueId: Garage));
        await _factory.SeedAsync(
            NewLayout(H0Layout, Upcoming, standardId: 1, max: 20),
            NewLayout(NLayout, Upcoming, standardId: 2, max: null),
            NewLayout(3, Internal, standardId: 2, max: null));
        await _factory.SeedAsync(
            NewParticipant(1, personId: 1, cancelled: false),
            NewParticipant(2, personId: 2, cancelled: true));
        await _factory.SeedAsync(
            new LayoutParticipant { Id = 1, LayoutId = H0Layout, MeetingParticipantId = 1, PersonId = 1 },
            new LayoutParticipant { Id = 2, LayoutId = H0Layout, MeetingParticipantId = 2, PersonId = 2 });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task UpcomingPublicMeetingsByDefault()
    {
        var result = await Service.SearchMeetingsAsync();

        CollectionAssert.AreEqual(new[] { Upcoming, DanishMarket, AtGarage }, result.Meetings.Select(m => m.Id).ToArray(), "Not past, internal or cancelled meetings.");
        Assert.AreEqual(3, result.Total);
    }

    [TestMethod]
    public async Task InternalMeetingsAreNeverFound()
    {
        Assert.IsFalse((await Service.SearchMeetingsAsync(fromDate: new DateOnly(2020, 1, 1), includeCancelled: true)).Meetings.Any(m => m.Id == Internal));
        Assert.IsNull(await Service.FindMeetingAsync(Internal));
    }

    [TestMethod]
    public async Task CancelledAndPastMeetingsWhenAsked()
    {
        var result = await Service.SearchMeetingsAsync(fromDate: new DateOnly(2027, 1, 1), includeCancelled: true);

        CollectionAssert.AreEqual(new[] { Past, Upcoming, Cancelled, DanishMarket, AtGarage }, result.Meetings.Select(m => m.Id).ToArray());
        Assert.IsTrue(result.Meetings.Single(m => m.Id == Cancelled).IsCancelled);
    }

    [TestMethod]
    public async Task SearchesByQueryCountryScaleTypeAndDates()
    {
        Assert.AreEqual(Upcoming, (await Service.SearchMeetingsAsync(query: "sporthallen")).Meetings.Single().Id, "By the venue's name.");
        Assert.AreEqual(DanishMarket, (await Service.SearchMeetingsAsync(country: "DK")).Meetings.Single().Id);
        Assert.AreEqual(Upcoming, (await Service.SearchMeetingsAsync(scale: "n")).Meetings.Single().Id);
        Assert.AreEqual(DanishMarket, (await Service.SearchMeetingsAsync(meetingType: MeetingType.Market)).Meetings.Single().Id);
        Assert.AreEqual(Upcoming, (await Service.SearchMeetingsAsync(toDate: new DateOnly(2027, 4, 30))).Meetings.Single().Id);
    }

    [TestMethod]
    public async Task SummaryHasTypeStatusDatesAndScalesInTheLanguage()
    {
        var meetings = (await Service.SearchMeetingsAsync(language: "sv")).Meetings;
        var upcoming = meetings.Single(m => m.Id == Upcoming);
        var market = meetings.Single(m => m.Id == DanishMarket);

        Assert.AreEqual(new DateOnly(2027, 4, 10), upcoming.StartDate);
        Assert.AreEqual(new DateOnly(2027, 4, 12), upcoming.EndDate);
        Assert.IsNull(upcoming.StartTime, "A module meeting shows only dates.");
        Assert.AreEqual(new TimeOnly(10, 0), market.StartTime, "Other events have times.");
        CollectionAssert.AreEquivalent(new[] { "H0", "N" }, upcoming.Scales.ToArray());
        Assert.AreEqual("Värnamo modulklubb", upcoming.Organiser);
        Assert.AreEqual("SE", upcoming.Country);
        Assert.AreEqual(Hall, upcoming.VenueId);
        Assert.AreNotEqual("Market", market.Type, "The type in Swedish.");
        Assert.AreNotEqual("Planned", upcoming.Status, "The status in Swedish.");
    }

    [TestMethod]
    public async Task MeetingHasLinkTextsVenueAndLayouts()
    {
        var meeting = await Service.FindMeetingAsync(Upcoming);

        Assert.IsNotNull(meeting);
        Assert.AreEqual("https://forum.example/topic/1", meeting.MoreInformationLink);
        Assert.AreEqual("Details", meeting.Details);
        Assert.AreEqual("Hostel", meeting.Accommodation);
        Assert.AreEqual("Lunch", meeting.Food);
        Assert.AreEqual(new TimeOnly(18, 0), meeting.LatestArrivalWithModules);
        Assert.AreEqual("Storgatan 1", meeting.Venue?.StreetAddress);
        Assert.AreEqual(57.18m, meeting.Venue?.Latitude);
        CollectionAssert.AreEqual(new[] { H0Layout, NLayout }, meeting.Layouts.Select(l => l.Id).ToArray(), "By scale, largest first.");
        var h0 = meeting.Layouts[0];
        Assert.AreEqual("FREMO/H0-RE", h0.Standard);
        Assert.AreEqual("Värnamo modulklubb", h0.OrganisingGroup);
        Assert.AreEqual(20, h0.MaxParticipants);
        Assert.AreEqual(1, h0.Participants, "Cancelled participants aren't counted.");
        Assert.AreEqual(new DateOnly(2027, 2, 1), h0.RegistrationOpens);
    }

    [TestMethod]
    public async Task MeetingHasNoPersons()
    {
        var meeting = await Service.FindMeetingAsync(Upcoming);

        var json = System.Text.Json.JsonSerializer.Serialize(meeting);
        Assert.DoesNotContain("Andersson", json);
        Assert.DoesNotContain("Berg", json);
        Assert.DoesNotContain("AccessKey", json);
    }

    [TestMethod]
    public async Task AVenueIsOnlyALocalityMarkedAsMeetingVenue()
    {
        var meeting = await Service.FindMeetingAsync(AtGarage);

        Assert.IsNotNull(meeting);
        Assert.IsNull(meeting.Venue, "A module storage's address is never shown.");
        Assert.IsNull(meeting.Meeting.VenueId);
        Assert.AreEqual("Venue", meeting.Meeting.VenueName, "The meeting's own venue name.");
    }

    [TestMethod]
    public async Task VenuesWithAddressPositionAndUpcomingMeetings()
    {
        var result = await Service.SearchVenuesAsync();

        CollectionAssert.AreEqual(new[] { DanishHall, Hall }, result.Venues.Select(v => v.Id).ToArray(), "Only meeting venues, by country.");
        var hall = result.Venues.Single(v => v.Id == Hall);
        Assert.AreEqual("331 30", hall.PostalCode);
        Assert.AreEqual(14.04m, hall.Longitude);
        Assert.AreEqual(1, hall.UpcomingMeetings, "Not past or internal meetings.");
        Assert.AreEqual(Hall, (await Service.SearchVenuesAsync(query: "värnamo", country: "se")).Venues.Single().Id);
    }

    [TestMethod]
    public async Task VenuesWithNearbyCityAndDescriptionInTheLanguage()
    {
        var hall = (await Service.SearchVenuesAsync(query: "jönköping", language: "sv")).Venues.Single();

        Assert.AreEqual("Värnamo", hall.PostalName);
        Assert.AreEqual("Jönköping", hall.NearCity);
        Assert.AreEqual("Parkering vid entrén. Lastkaj på baksidan", hall.Description);
        Assert.AreEqual("Parkering vid entrén. Loading dock at the back", (await Service.SearchVenuesAsync(query: "jönköping", language: "de")).Venues.Single().Description, "English when the language has none.");
    }

    [TestMethod]
    public async Task SearchesByThemeInThePageTheDetailsAndTheLayouts()
    {
        await _factory.SeedAsync(
            NewPage(AtGarage, "## Thema\n\nEine Nebenbahn in Epoche III."),
            NewPage(Internal, "Nebenbahn in Epoche III"));

        var result = await Service.SearchMeetingsAsync(theme: "Nebenbahn, Epoche III, 1960s");

        CollectionAssert.AreEqual(new[] { AtGarage, Upcoming }, result.Meetings.Select(m => m.Id).ToArray(), "Most words first, and never internal meetings.");
        Assert.AreEqual(2, result.Total);
        CollectionAssert.AreEqual(new[] { "Nebenbahn", "Epoche III" }, result.Meetings[0].ThemeMatch!.Words.ToArray());
        CollectionAssert.AreEqual(new[] { "## Thema Eine Nebenbahn in Epoche III." }, result.Meetings[0].ThemeMatch!.Excerpts.ToArray());
        CollectionAssert.AreEqual(new[] { "Sweden 1960s" }, result.Meetings[1].ThemeMatch!.Excerpts.ToArray(), "The layout's theme.");
        Assert.AreEqual(Upcoming, (await Service.SearchMeetingsAsync(theme: "Nebenbahn, 1960s", scale: "N")).Meetings.Single().Id, "With the other conditions.");
        Assert.AreEqual(0, (await Service.SearchMeetingsAsync(theme: "Zahnradbahn")).Total);
        Assert.IsNull((await Service.SearchMeetingsAsync()).Meetings[0].ThemeMatch, "Only in a search by theme.");
    }

    [TestMethod]
    public async Task MeetingHasTheTextOfItsExternalPage()
    {
        await _factory.SeedAsync(NewPage(Upcoming, "## Thema"));

        var page = (await Service.FindMeetingAsync(Upcoming))!.ExternalPage;

        Assert.AreEqual("## Thema", page!.Text);
        Assert.AreEqual("https://forum.example/topic/1", page.Address);
        Assert.IsNull((await Service.FindMeetingAsync(AtGarage))!.ExternalPage);
    }

    private static MeetingPage NewPage(int meetingId, string text) => new()
    {
        MeetingId = meetingId,
        Address = "https://forum.example/topic/1",
        Text = text,
        FetchedAt = new DateTimeOffset(2027, 3, 1, 3, 10, 0, TimeSpan.Zero),
    };

    private static Meeting NewMeeting(int id, string name, DateTime start, int? venueId = null, int groupId = Club, bool isInternal = false,
        MeetingStatus status = MeetingStatus.Planned, MeetingType type = MeetingType.ModuleMeeting) => new()
    {
        Id = id,
        OrganiserGroupId = groupId,
        Name = name,
        CityName = "Värnamo",
        VenueName = "Venue",
        StartDate = start,
        EndDate = type == MeetingType.ModuleMeeting ? start.AddDays(2) : start.AddHours(6),
        VenueLocalityId = venueId,
        IsOrganiserInternal = isInternal,
        Status = (int)status,
        MeetingType = (int)type,
        Details = "Details",
        Accomodation = "Hostel",
        Food = "Lunch",
        ExternalLink = "https://forum.example/topic/1",
        LatestArrivalTimeWithModules = new TimeOnly(18, 0),
    };

    private static Layout NewLayout(int id, int meetingId, int standardId, int? max) => new()
    {
        Id = id,
        MeetingId = meetingId,
        OrganisingGroupId = Club,
        PrimaryModuleStandardId = standardId,
        RegistrationOpeningDate = new DateTime(2027, 2, 1),
        RegistrationClosingDate = new DateTime(2027, 3, 31),
        ShortName = $"Layout {id}",
        Theme = "Sweden 1960s",
        MaxNumberOfParticipants = max,
    };

    private static MeetingParticipant NewParticipant(int id, int personId, bool cancelled) => new()
    {
        Id = id,
        MeetingId = Upcoming,
        PersonId = personId,
        RegistrationTime = new DateTimeOffset(2027, 2, 2, 12, 0, 0, TimeSpan.FromHours(1)),
        CancellationTime = cancelled ? new DateTimeOffset(2027, 2, 3, 12, 0, 0, TimeSpan.FromHours(1)) : null,
    };

    private sealed class TestTime : ITimeProvider
    {
        public DateTime LocalTime { get; set; }
        public DateTimeOffset Now => new(LocalTime, TimeSpan.FromHours(1));
        public DateOnly Today => DateOnly.FromDateTime(LocalTime);
    }
}