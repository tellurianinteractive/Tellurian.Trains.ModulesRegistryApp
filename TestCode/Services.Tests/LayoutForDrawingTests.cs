using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Testing;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Api;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Implementations;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Tellurian.Trains.Models.Drawings;
using Tellurian.Trains.Models.Drawings.Geometry;
using Tellurian.Trains.Models.Drawings.Json;
using Tellurian.Trains.Models.Layouts;
using Country = ModulesRegistry.Data.Country;
using DrawnModule = Tellurian.Trains.Models.Drawings.Module;
using DrawnStation = Tellurian.Trains.Models.Layouts.Station;
using ExportOptions = Tellurian.Trains.Models.Layouts.ExportOptions;
using Layout = ModulesRegistry.Data.Layout;
using LayoutModule = ModulesRegistry.Data.LayoutModule;
using Meeting = ModulesRegistry.Data.Meeting;
using Module = ModulesRegistry.Data.Module;
using ModuleStandard = ModulesRegistry.Data.ModuleStandard;
using Region = ModulesRegistry.Data.Region;
using Scale = ModulesRegistry.Data.Scale;
using Station = ModulesRegistry.Data.Station;
using StationTrack = ModulesRegistry.Data.StationTrack;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// The layouts to plan in Module Draw and all modules of one (decided 2026-12-12): which layouts are given, that modules without a
/// drawing are there too, and that a station's tracks get into the drawings, unassigned, and their lengths back when uploaded.
/// </summary>
[TestClass]
public sealed class LayoutForDrawingTests
{
    private const int Sweden = 1, Norway = 2, H0 = 1, N = 2;
    private const int OwnerId = 10, OtherId = 11, MemberId = 12;
    private const int SwedishClub = 1, NorwegianClub = 2;
    private const int OpenLayout = 1, ClosedLayout = 2, EndedLayout = 3, NotYetOpenLayout = 4, EmptyLayout = 5, InternalLayout = 6, CancelledLayout = 7;
    private const int StationModule = 1, LineModule = 2, CancelledModule = 3;
    private const int TheStation = 40, TheLayoutStation = 50;

    private static readonly DateTime Now = new(2026, 12, 12, 12, 0, 0);
    private SqliteDbContextFactory _factory = null!;

    private static ClaimsPrincipal Principal(int personId) => new(new ClaimsIdentity(
    [
        new Claim(AppClaimTypes.ObjectId, Guid.NewGuid().ToString()),
        new Claim(AppClaimTypes.UserId, personId.ToString()),
        new Claim(AppClaimTypes.PersonId, personId.ToString()),
        new Claim(AppClaimTypes.CountryId, Sweden.ToString()),
    ], "Test"));

    private static ClaimsPrincipal Owner => Principal(OwnerId);
    private static ClaimsPrincipal Other => Principal(OtherId);

    private LayoutForDrawingService Service => new(_factory, new FixedTime());
    private DocumentService Documents => new(_factory, new SystemTimeProvider(), new FakeLogger<DocumentService>());

    private sealed class FixedTime : ITimeProvider
    {
        public DateTimeOffset Now => new(LayoutForDrawingTests.Now, TimeSpan.Zero);
        public DateTime LocalTime => LayoutForDrawingTests.Now;
        public DateOnly Today => DateOnly.FromDateTime(LayoutForDrawingTests.Now);
    }

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(
            new Country { Id = Sweden, EnglishName = "Sweden", IsoCode = "se", DomainSuffix = "se", Languages = "sv" },
            new Country { Id = Norway, EnglishName = "Norway", IsoCode = "no", DomainSuffix = "no", Languages = "nb" });
        await _factory.SeedAsync(
            new Person { Id = OwnerId, CountryId = Sweden, FirstName = "Anna", LastName = "Ägare", CityName = "Växjö" },
            new Person { Id = OtherId, CountryId = Sweden, FirstName = "Bo", LastName = "Annan", CityName = "Växjö" },
            new Person { Id = MemberId, CountryId = Norway, FirstName = "Ola", LastName = "Nordmann", CityName = "Oslo" },
            new Group { Id = SwedishClub, CountryId = Sweden, FullName = "Swedish club", ShortName = "SC", Category = "Club", CityName = "Växjö" },
            new Group { Id = NorwegianClub, CountryId = Norway, FullName = "Norwegian club", ShortName = "NC", Category = "Club", CityName = "Oslo" },
            new Region { Id = 5, CountryId = Sweden, EnglishName = "North", LocalName = "Norrland", BackColor = "#00ff00", ForeColor = "#000000", ColourName = "Green" });
        await _factory.SeedAsync(new GroupMember { Id = 1, GroupId = NorwegianClub, PersonId = MemberId });
        await _factory.SeedAsync(new Scale { Id = H0, ShortName = "H0", Denominator = 87 }, new Scale { Id = N, ShortName = "N", Denominator = 160 });
        await _factory.SeedAsync(
            new ModuleStandard { Id = 1, ShortName = "FREMO/H0-RE", ScaleId = H0, TrackSystem = "Track", PreferredTheme = "Europe" },
            new ModuleStandard { Id = 2, ShortName = "FREMO/N-RE", ScaleId = N, TrackSystem = "Track", PreferredTheme = "Europe" });
        await _factory.SeedAsync(
            new Module { Id = StationModule, FullName = "Tellby", ScaleId = H0, StandardId = 1, Length = 2000, NumberOfThroughTracks = 1, ModuleOwnerships = [new ModuleOwnership { PersonId = OwnerId, OwnedShare = 1 }] },
            new Module { Id = LineModule, FullName = "Kurva", ScaleId = H0, StandardId = 1, Length = 1000, NumberOfThroughTracks = 1, ModuleOwnerships = [new ModuleOwnership { PersonId = OwnerId, OwnedShare = 1 }] },
            new Module { Id = CancelledModule, FullName = "Avbokad", ScaleId = H0, StandardId = 1, Length = 1000, ModuleOwnerships = [new ModuleOwnership { PersonId = OtherId, OwnedShare = 1 }] });
        await _factory.SeedAsync(new Station
        {
            Id = TheStation, FullName = "Tellby", Signature = "Tby", PrimaryModuleId = StationModule, IsTerminus = true,
            StationTracks =
            [
                Track("1", 1, t => { t.DirectionId = (int)StationTrackDirection.WestEast; t.PlatformLength = 2.5; t.IsThroughTrack = true; t.MaxTrainLength = 3; }),
                Track("2", 2, t => { t.DirectionId = (int)StationTrackDirection.NotScheduled; t.IsSiding = true; t.UsageNote = "Loading"; t.MaxTrainLength = 1.5; }),
            ],
        });
        using (var dbContext = _factory.CreateDbContext())
        {
            (await dbContext.Modules.SingleAsync(m => m.Id == StationModule)).StationId = TheStation;
            await dbContext.SaveChangesAsync();
        }

        await SeedLayoutAsync(OpenLayout, SwedishClub, opens: -30, closes: 10, meetingStarts: 30);
        await SeedLayoutAsync(ClosedLayout, NorwegianClub, opens: -60, closes: -10, meetingStarts: 5, standardId: 2);
        await SeedLayoutAsync(EndedLayout, SwedishClub, opens: -90, closes: -60, meetingStarts: -10);
        await SeedLayoutAsync(NotYetOpenLayout, SwedishClub, opens: 5, closes: 20, meetingStarts: 60);
        await SeedLayoutAsync(EmptyLayout, SwedishClub, opens: -30, closes: 10, meetingStarts: 31, moduleIds: []);
        await SeedLayoutAsync(InternalLayout, NorwegianClub, opens: -30, closes: 10, meetingStarts: 32, edit: m => m.IsOrganiserInternal = true);
        await SeedLayoutAsync(CancelledLayout, SwedishClub, opens: -30, closes: 10, meetingStarts: 33, edit: m => m.Status = (int)MeetingStatus.Canceled);
        // One who has cancelled the participation in the open layout, with a module.
        await _factory.SeedAsync(new MeetingParticipant { Id = 90, MeetingId = OpenLayout, PersonId = OtherId, CancellationTime = new DateTimeOffset(Now, TimeSpan.Zero) });
        await _factory.SeedAsync(new LayoutParticipant { Id = 90, MeetingParticipantId = 90, LayoutId = OpenLayout, PersonId = OtherId });
        await _factory.SeedAsync(new LayoutModule { Id = 900, LayoutParticipantId = 90, ModuleId = CancelledModule });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    private static StationTrack Track(string designation, short order, Action<StationTrack> edit)
    {
        var track = new StationTrack { Designation = designation, DisplayOrder = order };
        edit(track);
        return track;
    }

    private async Task SeedLayoutAsync(int id, int groupId, int opens, int closes, int meetingStarts, int standardId = 1, int[]? moduleIds = null, Action<Meeting>? edit = null)
    {
        var meeting = new Meeting { Id = id, OrganiserGroupId = groupId, Name = $"Meeting {id}", CityName = "Växjö", StartDate = Now.Date.AddDays(meetingStarts), EndDate = Now.Date.AddDays(meetingStarts + 2), Status = (int)MeetingStatus.Approved };
        edit?.Invoke(meeting);
        await _factory.SeedAsync(meeting);
        await _factory.SeedAsync(
            new Layout { Id = id, MeetingId = id, OrganisingGroupId = groupId, PrimaryModuleStandardId = standardId, RegistrationOpeningDate = Now.Date.AddDays(opens), RegistrationClosingDate = Now.Date.AddDays(closes) },
            new MeetingParticipant { Id = id, MeetingId = id, PersonId = OwnerId });
        await _factory.SeedAsync(new LayoutParticipant { Id = id, MeetingParticipantId = id, LayoutId = id, PersonId = OwnerId });
        foreach (var moduleId in moduleIds ?? [StationModule, LineModule])
            await _factory.SeedAsync(new LayoutModule { Id = id * 10 + moduleId, LayoutParticipantId = id, ModuleId = moduleId });
    }

    private Task SeedLayoutStationAsync() =>
        _factory.SeedAsync(new LayoutStation { Id = TheLayoutStation, LayoutParticipantId = OpenLayout, StationId = TheStation, OtherName = "Mötesby", OtherSignature = "Möb", OtherCountryId = Norway });

    private static ModuleFileContent Read(JsonElement file) => new ModuleImporter().Import(file.GetRawText()).Item;

    private static byte[] Write(ModuleFileContent file) => Encoding.UTF8.GetBytes(new ModuleExporter().Write(file, ExportOptions.Default));

    private static StraightTrack Segment(double y, double length, int? trackId = null) =>
        new() { Start = new Pose(new Point(0, y), Angle.Zero), Length = length, StationTrackId = trackId };

    private async Task<LayoutModuleForDrawing> StationInLayoutAsync() =>
        (await Service.ModulesAsync(Other, OpenLayout))!.Modules.Single(m => m.ModuleId == StationModule);

    private async Task<Dictionary<string, StationTrack>> StationTracksAsync()
    {
        using var dbContext = _factory.CreateDbContext();
        return await dbContext.StationTracks.AsNoTracking().Where(t => t.StationId == TheStation).ToDictionaryAsync(t => t.Designation);
    }

    [TestMethod]
    public async Task LayoutsWithModulesAreGivenFromRegistrationOpensUntilTheMeetingEnds()
    {
        var layouts = await Service.LayoutsAsync(Other, null, null);

        CollectionAssert.AreEqual(new[] { (ClosedLayout, false), (OpenLayout, true) }, layouts.Select(l => (l.Id, l.IsOpenForRegistration)).ToArray(), "Ordered by the meeting's start.");
        Assert.AreEqual((2, 0), (layouts[1].NumberOfModules, layouts[1].NumberOfDrawings), "Not the module of one who has cancelled.");
        Assert.IsEmpty(await Service.LayoutsAsync(null, null, null));
    }

    [TestMethod]
    public async Task LayoutsAreLimitedToACountryAndAScale()
    {
        Assert.AreEqual(OpenLayout, (await Service.LayoutsAsync(Other, " SE ", null)).Single().Id);
        Assert.AreEqual(ClosedLayout, (await Service.LayoutsAsync(Other, null, "n")).Single().Id);
        Assert.IsEmpty(await Service.LayoutsAsync(Other, "se", "N"));
    }

    [TestMethod]
    public async Task AnInternalMeetingIsForTheGroupsMembersAndTheParticipants()
    {
        Assert.Contains(InternalLayout, (await Service.LayoutsAsync(Principal(MemberId), null, null)).Select(l => l.Id));
        Assert.Contains(InternalLayout, (await Service.LayoutsAsync(Owner, null, null)).Select(l => l.Id));
        Assert.IsNull(await Service.ModulesAsync(Other, InternalLayout));
    }

    [TestMethod]
    [DataRow(EndedLayout)]
    [DataRow(NotYetOpenLayout)]
    [DataRow(EmptyLayout)]
    [DataRow(CancelledLayout)]
    [DataRow(99)]
    public async Task OnlyTheModulesOfAListedLayoutAreGiven(int layoutId) =>
        Assert.IsNull(await Service.ModulesAsync(Owner, layoutId));

    [TestMethod]
    public async Task ModulesWithoutDrawingsHaveAModuleFileAndAutoDrawParameters()
    {
        var result = await Service.ModulesAsync(Other, OpenLayout);

        CollectionAssert.AreEqual(new[] { LineModule, StationModule }, result!.Modules.Select(m => m.ModuleId).ToArray());
        var line = result.Modules[0];
        var module = Read(line.File).Module;
        Assert.IsFalse(line.HasDrawing);
        Assert.AreEqual(("Kurva", "Anna Ägare", "FREMO/H0-RE", "H0"), (module.Name, module.ModuleOwners, module.Standard!.ShortName, module.Scale!.ShortName));
        Assert.AreEqual(CatalogueIds.Standard(1), module.Standard.Id);
        Assert.AreEqual(LineModule, module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId));
        Assert.IsNull(module.OperationLocation, "Plain line.");
        Assert.AreEqual(1000, line.AutoDraw!.Value.Deserialize(DrawingJsonContext.Default.AutoDrawParameters)!.Length);
    }

    [TestMethod]
    public async Task TheResponsiblePersonIsTheParticipantTheModuleIsRegisteredOnNotItsOwner()
    {
        await _factory.SeedAsync(new Module { Id = 77, FullName = "Klubbens", ScaleId = H0, StandardId = 1, Length = 1000, ModuleOwnerships = [new ModuleOwnership { GroupId = SwedishClub, OwnedShare = 1 }] });
        await _factory.SeedAsync(new MeetingParticipant { Id = 91, MeetingId = OpenLayout, PersonId = MemberId });
        await _factory.SeedAsync(new LayoutParticipant { Id = 91, MeetingParticipantId = 91, LayoutId = OpenLayout, PersonId = MemberId });
        await _factory.SeedAsync(new LayoutModule { Id = 901, LayoutParticipantId = 91, ModuleId = 77 });

        var modules = (await Service.ModulesAsync(Other, OpenLayout))!.Modules.ToDictionary(m => m.ModuleId);

        Assert.AreEqual("Ola Nordmann", modules[77].ResponsiblePerson, "A group owns it.");
        Assert.AreEqual("Anna Ägare", modules[LineModule].ResponsiblePerson);
    }

    [TestMethod]
    public async Task AStationIsCalledWhatItIsInTheLayoutAndHasTheRegistrysTracks()
    {
        await SeedLayoutStationAsync();
        using (var dbContext = _factory.CreateDbContext())
        {
            (await dbContext.LayoutStations.SingleAsync()).Regions.Add(await dbContext.Regions.SingleAsync());
            await dbContext.SaveChangesAsync();
        }

        var station = await StationInLayoutAsync();

        var location = Read(station.File).Module.OperationLocation!;
        Assert.IsInstanceOfType<DrawnStation>(location);
        Assert.AreEqual(("Mötesby", "Möb", "NO", true), (location.Name, location.Signature, location.CountryCode, location.IsTerminus));
        Assert.AreEqual(TheStation, location.ExternalReferences.ModuleRegistryId(ExternalReferences.StationId));
        var (one, two) = (location["1"], location["2"]);
        Assert.AreEqual((true, true, TrackDirection.LeftToRight, 2.5, 3d, false), (one.IsScheduled, one.IsMain, one.Direction, one.PlatformLength, one.Length, one.IsStub));
        Assert.AreEqual((false, false, "Loading", 1.5, true), (two.IsScheduled, two.IsMain, two.Usage, two.Length, two.IsStub));
        Assert.AreNotEqual(one.Id, two.Id);
        Assert.AreEqual(new StationRegion(5, "Norrland", "SE", "#00ff00"), station.Regions.Single());
    }

    [TestMethod]
    public async Task TracksAreAddedToADrawingWithoutBeingAssigned()
    {
        // A segment that refers to a track id that isn't in the list must not become assigned to an added track.
        var drawn = new DrawnModule { Id = Guid.NewGuid(), Name = "Drawn", Drawing = new() { TrackElements = [Segment(0, 2000), Segment(50, 1000, trackId: 1)] } };
        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, (await Documents.SaveModuleDrawingAsync(Owner, StationModule, Write(new() { Module = drawn }))).Status);

        var station = await StationInLayoutAsync();

        var module = Read(station.File).Module;
        Assert.IsTrue(station.HasDrawing);
        Assert.IsNull(station.AutoDraw);
        CollectionAssert.AreEquivalent(new[] { "1", "2" }, module.Tracks.Select(t => t.Designation).ToArray());
        Assert.IsFalse(module.Drawing.TrackElements.Any(e => module.Tracks.Any(t => t.Id == e.StationTrackId)));
        Assert.AreEqual(3d, module.OperationLocation!["1"].Length, "The Registry's.");
        Assert.IsTrue(module.OperationLocation["1"].IsLengthEntered, "So Module Draw keeps it.");
    }

    [TestMethod]
    public async Task AssignedTracksGiveTheirLengthsAndMissingTracksAreAdded()
    {
        await SeedLayoutStationAsync();
        var file = Read((await StationInLayoutAsync()).File);
        var module = file.Module;
        var one = module.OperationLocation!["1"];
        one.Length = 1.8;
        one.PlatformLength = 9;
        module.Tracks.Add(new() { Id = 7, Designation = "3", DisplayOrder = 3, IsMain = false, Length = 0.9, IsStub = true, Direction = TrackDirection.RightToLeft });
        module.Tracks.Add(new() { Id = 8, Designation = "Too long", DisplayOrder = 4 });
        module.Id = Guid.NewGuid();
        module.Drawing = new() { TrackElements = [Segment(0, 2000, one.Id), Segment(50, 1000, 7)] };

        var upload = await Documents.SaveModuleDrawingAsync(Owner, StationModule, Write(file));

        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, upload.Status, upload.MessageKey);
        var tracks = await StationTracksAsync();
        CollectionAssert.AreEquivalent(new[] { "1", "2", "3" }, tracks.Keys);
        Assert.AreEqual((1.8, 2.5, true), (tracks["1"].MaxTrainLength, tracks["1"].PlatformLength, tracks["1"].IsThroughTrack), "The platform is the Registry's.");
        Assert.AreEqual(1.5, tracks["2"].MaxTrainLength, "It has no segments.");
        Assert.AreEqual((0.9, true, false, (int)StationTrackDirection.EastWest), (tracks["3"].MaxTrainLength, tracks["3"].IsSiding, tracks["3"].IsThroughTrack, tracks["3"].DirectionId));
        Assert.AreEqual("Tellby", (await _factory.FindAsync<Station>(TheStation))!.FullName, "Not its name in the layout.");

        var again = Read((await StationInLayoutAsync()).File).Module;
        Assert.AreEqual(again.OperationLocation!["1"].Id, again.Drawing.TrackElements[0].StationTrackId, "Still assigned.");
        Assert.AreEqual((1.8, 2.5, "Mötesby"), (again.OperationLocation["1"].Length, again.OperationLocation["1"].PlatformLength, again.OperationLocation.Name));
    }

    /// <summary>Uploads the station's drawing with track 1 as <paramref name="edit"/> leaves it, with two segments of 1 m that aren't joined.</summary>
    private async Task<DrawnModule> UploadAndDownloadAsync(Action<Tellurian.Trains.Models.Layouts.StationTrack> edit)
    {
        await SeedLayoutStationAsync();
        var file = Read((await StationInLayoutAsync()).File);
        var one = file.Module.OperationLocation!["1"];
        edit(one);
        file.Module.Id = Guid.NewGuid();
        file.Module.Drawing = new() { TrackElements = [Segment(0, 1000, one.Id), Segment(50, 1000, one.Id)] };
        var upload = await Documents.SaveModuleDrawingAsync(Owner, StationModule, Write(file));
        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, upload.Status, upload.MessageKey);
        return Read((await StationInLayoutAsync()).File).Module;
    }

    [TestMethod]
    [DataRow(1.6, DisplayName = "Shorter than its segments")]
    [DataRow(5.0, DisplayName = "Longer than its segments so far, which Module Draw warns about")]
    public async Task AnEnteredTrackLengthIsKept(double entered)
    {
        var module = await UploadAndDownloadAsync(t => { t.Length = entered; t.IsLengthEntered = true; });

        Assert.AreEqual(entered, (await StationTracksAsync())["1"].MaxTrainLength);
        Assert.AreEqual((entered, true), (module.OperationLocation!["1"].Length, module.OperationLocation["1"].IsLengthEntered));
        Assert.AreEqual(2, module.Drawing.TrackElements.Count(e => e.StationTrackId == module.OperationLocation["1"].Id));
    }

    [TestMethod]
    public async Task AWorkedOutTrackLengthFollowsTheDrawingUntilTheRegistrysIsChanged()
    {
        var module = await UploadAndDownloadAsync(t => { t.Length = 1.9; t.IsLengthEntered = false; });
        Assert.AreEqual((1.9, false), (module.OperationLocation!["1"].Length, module.OperationLocation["1"].IsLengthEntered));

        using (var dbContext = _factory.CreateDbContext())
        {
            (await dbContext.StationTracks.SingleAsync(t => t.StationId == TheStation && t.Designation == "1")).MaxTrainLength = 1.2;
            await dbContext.SaveChangesAsync();
        }

        var changed = Read((await StationInLayoutAsync()).File).Module.OperationLocation!["1"];
        Assert.AreEqual((1.2, true), (changed.Length, changed.IsLengthEntered));
    }

    [TestMethod]
    public async Task ATracksSpeedLimitIsInTheDrawingAndTakenWhenTheRegistryHasNone()
    {
        using (var dbContext = _factory.CreateDbContext())
        {
            (await dbContext.StationTracks.SingleAsync(t => t.StationId == TheStation && t.Designation == "2")).SpeedLimit = 30;
            await dbContext.SaveChangesAsync();
        }

        var module = await UploadAndDownloadAsync(t => t.SpeedLimit = 40);

        Assert.AreEqual((40, 30), (module.OperationLocation!["1"].SpeedLimit, module.OperationLocation["2"].SpeedLimit));
        Assert.AreEqual((short)40, (await StationTracksAsync())["1"].SpeedLimit);
    }

    [TestMethod]
    public async Task ADrawingUploadedAsItWasDownloadedIsNoConflict()
    {
        await SeedLayoutStationAsync();
        await Documents.SaveModuleDrawingAsync(Owner, StationModule, Write(new() { Module = new DrawnModule { Id = Guid.NewGuid(), Name = "Drawn", Drawing = new() { TrackElements = [Segment(0, 2000)] } } }));

        var result = await Documents.SaveModuleDrawingAsync(Owner, StationModule, Encoding.UTF8.GetBytes((await StationInLayoutAsync()).File.GetRawText()));

        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, result.Status, result.MessageKey);
    }

    [TestMethod]
    public async Task TracksAsAutoDrawMadeThemAreNotTaken()
    {
        var segment = Segment(0, 2000, 1);
        segment.IsGenerated = true;
        var drawn = new DrawnModule
        {
            Id = Guid.NewGuid(), Name = "Drawn",
            Tracks = [new(1, "1") { Length = 2 }, new(2, "9") { Length = 2 }],
            Drawing = new() { AutoDraw = new() { GeneratorVersion = "1", Parameters = new() { Name = "Drawn", Standard = "FREMO/H0-RE" } }, TrackElements = [segment] },
        };

        await Documents.SaveModuleDrawingAsync(Owner, StationModule, Write(new() { Module = drawn }));

        var tracks = await StationTracksAsync();
        CollectionAssert.AreEquivalent(new[] { "1", "2" }, tracks.Keys);
        Assert.AreEqual(3d, tracks["1"].MaxTrainLength);
    }

    [TestMethod]
    public async Task AShorterConfigurationIsTheStationWhenThePrimaryModuleIsNotRegistered()
    {
        using (var dbContext = _factory.CreateDbContext())
        {
            (await dbContext.Modules.SingleAsync(m => m.Id == LineModule)).StationId = TheStation;
            await dbContext.SaveChangesAsync();
        }
        await SeedLayoutStationAsync();
        var both = (await Service.ModulesAsync(Other, OpenLayout))!.Modules;
        Assert.AreEqual(StationModule, both.Single(m => Read(m.File).Module.OperationLocation is not null).ModuleId, "A station is there once.");
        using (var dbContext = _factory.CreateDbContext())
        {
            dbContext.LayoutModules.Remove(await dbContext.LayoutModules.SingleAsync(lm => lm.LayoutParticipantId == OpenLayout && lm.ModuleId == StationModule));
            await dbContext.SaveChangesAsync();
        }

        var module = (await Service.ModulesAsync(Other, OpenLayout))!.Modules.Single();

        Assert.AreEqual("Mötesby", Read(module.File).Module.OperationLocation?.Name);
    }
}
