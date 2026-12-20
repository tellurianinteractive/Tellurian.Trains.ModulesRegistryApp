using Microsoft.EntityFrameworkCore;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Implementations;
using ModulesRegistry.Services.MeetingCalendars;
using System.Security.Claims;

namespace ModulesRegistry.Services.Tests.MeetingCalendars;

/// <summary>
/// Importing an external calendar's meetings (<see cref="MeetingImportService"/>): each meeting once, linked to one already in the
/// Registry when it is the same meeting, added approved or planned as in the calendar with the FREMO group of its country otherwise,
/// and cancelled or approved when the calendar does so. The cases are from the first comparison with FREMO's calendar, 2026-12-07.
/// </summary>
[TestClass]
public sealed class MeetingImportTests
{
    private const int Sweden = 1, Germany = 4, Denmark = 3, Austria = 14;
    private const int FremoSverige = 17, FremoGermany = 33, FremoDanmark = 31, KielGroup = 50, KoldingClub = 51, VaxjoClub = 52, VarmlandClub = 53;
    private const int Kiel = 158, Kolding = 146, Grimslov = 153, Fageras = 162;
    private const int Vaasahalle = 18;
    private static readonly DateOnly Today = new(2026, 12, 7);
    private SqliteDbContextFactory _factory = null!;

    private MeetingImportService Importer => new(_factory);

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(
            new GroupDomain { Id = MeetingImportService.FremoGroupDomainId, Name = "FREMO" },
            new Country { Id = Sweden, EnglishName = "Sweden", IsoCode = "SE", DomainSuffix = "se", Languages = "sv" },
            new Country { Id = Denmark, EnglishName = "Denmark", IsoCode = "DK", DomainSuffix = "dk", Languages = "da" },
            new Country { Id = Germany, EnglishName = "Germany", IsoCode = "DE", DomainSuffix = "de", Languages = "de" },
            new Country { Id = Austria, EnglishName = "Austria", IsoCode = "AT", DomainSuffix = "at", Languages = "de" });
        await _factory.SeedAsync(
            Group(FremoSverige, Sweden, "FREMO/Sverige", "FREMO/SE", fremo: true),
            Group(FremoGermany, Germany, "Freundeskreis Europäischer Modellbahner", "FREMO", fremo: true),
            Group(FremoDanmark, Denmark, "FREMO Danmark", "FREMO/DK", fremo: true),
            Group(KielGroup, Germany, "Kiel/Lübeck Modul Gruppe", "KLMG", fremo: true),
            Group(KoldingClub, Denmark, "Foreningen For Moderne Modeltog", "FFMM", fremo: true),
            Group(VaxjoClub, Sweden, "Växjörallarna", "VR", fremo: false),
            Group(VarmlandClub, Sweden, "Värmlandståg", "VT", fremo: false));
        await _factory.SeedAsync(new Locality { Id = Vaasahalle, CountryId = Germany, Name = "Vaasahalle", PostalName = "Schilksee", NearCityName = "Kiel", IsMeetingVenue = true });
        await _factory.SeedAsync(
            Meeting(Kiel, KielGroup, "6. Kieler Modultreffen", "Schilksee", "Vaasahalle", new(2027, 1, 20), new(2027, 1, 24), venueId: Vaasahalle),
            Meeting(Kolding, KoldingClub, "22. FREMOdern", "Kolding", "Pulzion", new(2027, 8, 26), new(2027, 8, 29)),
            Meeting(Grimslov, VaxjoClub, "Grimslövsträffen", "Grimslöv", "Grimslövs folkhögskola", new(2027, 3, 4), new(2027, 3, 7)),
            Meeting(Fageras, VarmlandClub, "Vintermodulträff (H0 2R)", "Fagerås", "Fageråshallen", new(2027, 3, 4), new(2027, 3, 7)));
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task AMeetingAlreadyInTheRegistryGetsTheCalendarsIdAndIsNotAdded()
    {
        // FREMO says Kiel, the Registry's venue is in Schilksee near Kiel.
        var result = await Importer.ImportAsync([External("1577", "DE", "6. Kieler Modultreffen: Modern-Modern", "Kiel", "Kiel Schilksee Vaasahalle", new(2027, 1, 20), new(2027, 1, 24))], Today);
        Assert.AreEqual(1, result.Linked);
        Assert.AreEqual(0, result.Added);
        var kiel = await _factory.FindAsync<Meeting>(Kiel);
        Assert.AreEqual(Uid("1577"), kiel!.ExternalUid);
        Assert.AreEqual("6. Kieler Modultreffen", kiel.Name, "The Registry's meeting is otherwise left as it is.");
        Assert.AreEqual(4, await MeetingCountAsync());
    }

    [TestMethod]
    public async Task TheVenuesNearCityMatches()
    {
        var result = await Importer.ImportAsync([External("1577", "DE", "Modern-Modern", "Kiel", null, new(2027, 1, 21), new(2027, 1, 23))], Today);
        Assert.AreEqual(1, result.Linked);
    }

    [TestMethod]
    public async Task AMeetingOnTheSameDaysInTheSameCountryElsewhereIsAnotherMeeting()
    {
        // Grimslöv and Fagerås are both in Sweden on 2027-03-04..07.
        var result = await Importer.ImportAsync([External("2001", "SE", "Vårträff", "Gävle", "Sporthuset", new(2027, 3, 4), new(2027, 3, 7))], Today);
        Assert.AreEqual(0, result.Linked);
        Assert.AreEqual(1, result.Added);
        Assert.IsNull((await _factory.FindAsync<Meeting>(Grimslov))!.ExternalUid);
        Assert.IsNull((await _factory.FindAsync<Meeting>(Fageras))!.ExternalUid);
    }

    [TestMethod]
    public async Task AMeetingInAnotherCountryIsAnotherMeeting()
    {
        var result = await Importer.ImportAsync([External("2002", "DE", "Kieler Treffen", "Kiel", null, new(2027, 1, 20), new(2027, 1, 24)) with { CountryCode = "DK" }], Today);
        Assert.AreEqual(0, result.Linked);
    }

    [TestMethod]
    public async Task ANewMeetingIsAddedAsPlannedWithTheFremoGroupOfItsCountry()
    {
        var external = External("1556", "DE", "9. FREMO-USA-Wintertreffen Süd (H0 und N) mit H0fine", "Waldenburg", "Waldenburg Berufskolleg", new(2027, 1, 2), new(2027, 1, 6)) with
        {
            Link = "https://www.fremo-net.eu/treffen/2027/waldenburg",
            Details = "Das FREMO-USA-Wintertreffen.",
            Scales = ["H0", "N", "0 (USA)"],
        };
        var result = await Importer.ImportAsync([external], Today);
        Assert.AreEqual(1, result.Added);
        var added = await ImportedAsync("1556");
        Assert.AreEqual(FremoGermany, added.OrganiserGroupId, "Germany's group has the short name FREMO.");
        Assert.AreEqual(MeetingImportService.FremoGroupDomainId, added.GroupDomainId);
        Assert.AreEqual((int)MeetingStatus.Planned, added.Status);
        Assert.AreEqual((int)MeetingType.ModuleMeeting, added.MeetingType);
        Assert.IsFalse(added.IsOrganiserInternal);
        Assert.AreEqual("9. FREMO-USA-Wintertreffen Süd mit H0fine", added.Name, "Without the scales.");
        Assert.AreEqual("H0, N, 0 (USA)", added.Scales, "The calendar's, then those in the name.");
        Assert.AreEqual("Waldenburg", added.CityName);
        Assert.AreEqual("Waldenburg Berufskolleg", added.VenueName);
        Assert.AreEqual(new DateTime(2027, 1, 2), added.StartDate);
        Assert.AreEqual(new DateTime(2027, 1, 6), added.EndDate);
        Assert.AreEqual(external.Link, added.ExternalLink);
        Assert.AreEqual(external.Details, added.Details);
    }

    [TestMethod]
    public async Task AnApprovedMeetingIsAddedAsApproved()
    {
        await Importer.ImportAsync([External("1597", "AT", "H0ellenfahrt", "Haag", null, new(2027, 3, 19), new(2027, 3, 23)) with { IsApproved = true }], Today);
        Assert.AreEqual((int)MeetingStatus.Approved, (await ImportedAsync("1597")).Status);
    }

    [TestMethod]
    public async Task APlannedMeetingIsApprovedWhenTheCalendarApprovesItLater()
    {
        var external = External("1597", "AT", "H0ellenfahrt", "Haag", null, new(2027, 3, 19), new(2027, 3, 23));
        await Importer.ImportAsync([external], Today);
        var result = await Importer.ImportAsync([external with { IsApproved = true }], Today);
        Assert.AreEqual(1, result.Approved);
        Assert.AreEqual((int)MeetingStatus.Approved, (await ImportedAsync("1597")).Status);
    }

    [TestMethod]
    public async Task AnApprovedMeetingIsNotMadePlannedAgain()
    {
        var external = External("1597", "AT", "H0ellenfahrt", "Haag", null, new(2027, 3, 19), new(2027, 3, 23));
        await Importer.ImportAsync([external with { IsApproved = true }], Today);
        await Importer.ImportAsync([external], Today);
        Assert.AreEqual((int)MeetingStatus.Approved, (await ImportedAsync("1597")).Status);
    }

    [TestMethod]
    public async Task ACountryWithoutFremoGroupGetsOne()
    {
        var result = await Importer.ImportAsync([
            External("1597", "AT", "H0ellenfahrt 2027 Haag", "Haag", "Sporthalle", new(2027, 3, 19), new(2027, 3, 23)),
            External("1594", "AT", "11. Localbahn Treffen Österreich", "Schönau", "Gemeindehalle", new(2027, 4, 22), new(2027, 4, 25))], Today);
        Assert.AreEqual(2, result.Added);
        CollectionAssert.AreEqual(new[] { "AT" }, result.CreatedGroups, "One group for the country.");
        await using var dbContext = _factory.CreateDbContext();
        var group = await dbContext.Groups.SingleAsync(g => g.CountryId == Austria);
        Assert.AreEqual("FREMO Austria", group.FullName);
        Assert.AreEqual("FREMO/AT", group.ShortName);
        Assert.AreEqual(MeetingImportService.FremoGroupDomainId, group.GroupDomainId);
        Assert.AreEqual(2, await dbContext.Meetings.CountAsync(m => m.OrganiserGroupId == group.Id));
    }

    [TestMethod]
    public async Task TheNameIsCleanedOfCityVenueAndYear()
    {
        await Importer.ImportAsync([External("1597", "AT", "H0ellenfahrt 2027 Haag", "Haag", "Sporthalle", new(2027, 3, 19), new(2027, 3, 23))], Today);
        Assert.AreEqual("H0ellenfahrt", (await ImportedAsync("1597")).Name);
    }

    [TestMethod]
    public async Task ANameTooLongIsCutAtAWordAndGivenInFullInTheDetails()
    {
        const string name = "140 Jahre Reinheim-Reichelsheimer Eisenbahn - eine Bahnlinie wird in einer Ausstellung erfahrbar";
        await Importer.ImportAsync([External("1605", "DE", name, "Reichelsheim", null, new(2027, 4, 23), new(2027, 4, 25)) with { Details = "Eine Ausstellung." }], Today);
        var imported = await ImportedAsync("1605");
        Assert.AreEqual("140 Jahre Reinheim-Reichelsheimer Eisenbahn -...", imported.Name);
        Assert.IsLessThanOrEqualTo(Data.Meeting.NameMaxLength, imported.Name.Length);
        Assert.AreEqual($"{name}\n\nEine Ausstellung.", imported.Details);
    }

    [TestMethod]
    public async Task ACancelledMeetingIsNotAdded()
    {
        var result = await Importer.ImportAsync([External("1591", "DE", "American-H0-Meeting #14", "Neustadt in Sachsen", null, new(2027, 4, 29), new(2027, 5, 2)) with { IsCancelled = true }], Today);
        Assert.AreEqual(0, result.Added);
        Assert.AreEqual(4, await MeetingCountAsync());
    }

    [TestMethod]
    public async Task AMeetingCancelledInTheCalendarIsCancelledInTheRegistry()
    {
        // FREMO has cancelled 22. FREMOdern in August 2027.
        var result = await Importer.ImportAsync([External("1445", "DK", "22. FREMOdern Kolding", "Kolding", "PULZION (KFUM-Hallen)", new(2027, 8, 26), new(2027, 8, 29)) with { IsCancelled = true }], Today);
        Assert.AreEqual(1, result.Linked);
        Assert.AreEqual(1, result.Cancelled);
        var kolding = await _factory.FindAsync<Meeting>(Kolding);
        Assert.AreEqual((int)MeetingStatus.Canceled, kolding!.Status);
        Assert.AreEqual(Uid("1445"), kolding.ExternalUid);
    }

    [TestMethod]
    public async Task AnImportedMeetingIsCancelledWhenTheCalendarCancelsItLater()
    {
        var external = External("1556", "DE", "9. FREMO-USA-Wintertreffen Süd", "Waldenburg", null, new(2027, 1, 2), new(2027, 1, 6));
        await Importer.ImportAsync([external], Today);
        var result = await Importer.ImportAsync([external with { IsCancelled = true }], Today);
        Assert.AreEqual(1, result.Cancelled);
        Assert.AreEqual((int)MeetingStatus.Canceled, (await ImportedAsync("1556")).Status);
    }

    [TestMethod]
    public async Task ImportingAgainAddsNothing()
    {
        IReadOnlyList<ExternalMeeting> meetings = [
            External("1577", "DE", "6. Kieler Modultreffen: Modern-Modern", "Kiel", "Kiel Schilksee Vaasahalle", new(2027, 1, 20), new(2027, 1, 24)),
            External("1556", "DE", "9. FREMO-USA-Wintertreffen Süd", "Waldenburg", null, new(2027, 1, 2), new(2027, 1, 6))];
        await Importer.ImportAsync(meetings, Today);
        var again = await Importer.ImportAsync(meetings, Today);
        Assert.AreEqual("0 added, 0 linked, 0 cancelled, 0 approved, 0 without country", again.ToString());
        Assert.AreEqual(5, await MeetingCountAsync());
    }

    [TestMethod]
    public async Task AnImportedMeetingIsNotAddedAgainWhenItsDatesChange()
    {
        var external = External("1556", "DE", "9. FREMO-USA-Wintertreffen Süd", "Waldenburg", null, new(2027, 1, 2), new(2027, 1, 6));
        await Importer.ImportAsync([external], Today);
        var result = await Importer.ImportAsync([external with { StartDate = new(2027, 2, 2), EndDate = new(2027, 2, 6) }], Today);
        Assert.AreEqual(0, result.Added);
        Assert.AreEqual(5, await MeetingCountAsync());
    }

    [TestMethod]
    public async Task AMeetingWithoutKnownCountryIsNotAdded()
    {
        var result = await Importer.ImportAsync([
            External("1999", "DE", "Not listed", "Somewhere", null, new(2027, 3, 1), new(2027, 3, 2)) with { CountryCode = null },
            External("1998", "DE", "In Belgium", "Brussels", null, new(2027, 3, 1), new(2027, 3, 2)) with { CountryCode = "BE" }], Today);
        Assert.AreEqual(2, result.WithoutCountry);
        Assert.AreEqual(0, result.Added);
    }

    [TestMethod]
    public async Task AMeetingThatHasEndedIsLeftOut()
    {
        var result = await Importer.ImportAsync([External("1400", "DE", "Ended", "Andijk", null, new(2026, 12, 1), new(2026, 12, 6))], Today);
        Assert.AreEqual(0, result.Added);
    }

    [TestMethod]
    public async Task SavingAnImportedMeetingKeepsTheCalendarsId()
    {
        await Importer.ImportAsync([External("1577", "DE", "6. Kieler Modultreffen: Modern-Modern", "Kiel", "Vaasahalle", new(2027, 1, 20), new(2027, 1, 24))], Today);
        var edited = Meeting(Kiel, KielGroup, "6. Kieler Modultreffen", "Schilksee", "Vaasahalle", new(2027, 1, 20), new(2027, 1, 25), venueId: Vaasahalle);
        edited.ExternalUid = null; // As from the form, which doesn't have it.
        var (count, _, _) = await new MeetingService(_factory, new SystemTimeProvider()).SaveAsync(GlobalAdministrator, edited);
        Assert.AreEqual(1, count);
        var saved = await _factory.FindAsync<Meeting>(Kiel);
        Assert.AreEqual(new DateTime(2027, 1, 25), saved!.EndDate);
        Assert.AreEqual(Uid("1577"), saved.ExternalUid);
    }

    [TestMethod]
    [DataRow("https://www.fremo-net.eu/treffen/treffen-anzeigen?meeting=1577&cHash=old", true, DisplayName = "An outdated link to the calendar's site")]
    [DataRow("https://www.modulsyd.se/forum/viewtopic.php?t=1", false, DisplayName = "The organiser's own link")]
    [DataRow("https://www.fremo-net.eu/forum/thread/1", false, DisplayName = "Another part of the calendar's site")]
    [DataRow(null, false, DisplayName = "No link")]
    public async Task OnlyAnOutdatedLinkToTheCalendarsSiteIsRenewed(string? current, bool isRenewed)
    {
        const string link = "https://www.fremo-net.eu/treffen/treffen-anzeigen?meeting=1577&cHash=new";
        await using (var dbContext = _factory.CreateDbContext())
        {
            (await dbContext.Meetings.SingleAsync(m => m.Id == Kiel)).ExternalLink = current;
            await dbContext.SaveChangesAsync();
        }
        var external = External("1577", "DE", "6. Kieler Modultreffen", "Kiel", null, new(2027, 1, 20), new(2027, 1, 24)) with { Link = link };

        Assert.AreEqual(0, (await Importer.ImportAsync([external], Today)).LinksRenewed, "Only the calendar's start page is known.");
        var result = await Importer.ImportAsync([external with { IsLinkToMeeting = true }], Today);

        Assert.AreEqual(isRenewed ? 1 : 0, result.LinksRenewed);
        Assert.AreEqual(isRenewed ? link : current, (await _factory.FindAsync<Meeting>(Kiel))!.ExternalLink);
    }

    private static string Uid(string id) => $"FREMONET-MEETING-{id.PadLeft(10, '0')}";

    private static ExternalMeeting External(string id, string country, string name, string city, string? venue, DateOnly start, DateOnly end) => new()
    {
        Uid = Uid(id),
        Name = name,
        CityName = city,
        VenueName = venue,
        CountryCode = country,
        StartDate = start,
        EndDate = end,
    };

    private static Group Group(int id, int countryId, string fullName, string shortName, bool fremo) => new()
    {
        Id = id,
        CountryId = countryId,
        FullName = fullName,
        ShortName = shortName,
        Category = "Community",
        GroupDomainId = fremo ? MeetingImportService.FremoGroupDomainId : null,
    };

    private static Meeting Meeting(int id, int groupId, string name, string city, string venue, DateTime start, DateTime end, int? venueId = null) => new()
    {
        Id = id,
        OrganiserGroupId = groupId,
        Name = name,
        CityName = city,
        VenueName = venue,
        StartDate = start,
        EndDate = end,
        Status = (int)MeetingStatus.Approved,
        VenueLocalityId = venueId,
    };

    private static ClaimsPrincipal GlobalAdministrator => new(new ClaimsIdentity(
    [
        new Claim(AppClaimTypes.ObjectId, Guid.NewGuid().ToString()),
        new Claim(AppClaimTypes.PersonId, "999"),
        new Claim(AppClaimTypes.CountryId, Germany.ToString()),
        new Claim(AppClaimTypes.GlobalAdministrator, "true"),
    ], "Test"));

    private async Task<int> MeetingCountAsync()
    {
        await using var dbContext = _factory.CreateDbContext();
        return await dbContext.Meetings.CountAsync();
    }

    private async Task<Meeting> ImportedAsync(string id)
    {
        await using var dbContext = _factory.CreateDbContext();
        return await dbContext.Meetings.SingleAsync(m => m.ExternalUid == Uid(id));
    }
}
