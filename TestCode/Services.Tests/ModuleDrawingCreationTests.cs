using Microsoft.Extensions.Logging.Testing;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Implementations;
using System.Security.Claims;
using System.Text;
using Tellurian.Trains.Models.Drawings.Json;
using CurveSides = Tellurian.Trains.Models.Drawings.CurveSides;
using DrawnModule = Tellurian.Trains.Models.Drawings.Module;
using LineStep = Tellurian.Trains.Models.Drawings.LineStep;
using ExternalReferences = Tellurian.Trains.Models.Layouts.ExternalReferences;
using Module = ModulesRegistry.Data.Module;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// Creating the drawing of a module that has none from its measures and the end profiles chosen for its ends, with Module Draw's
/// auto-draw: only for those who may edit the module, only with an end profile for every end, and saved as an uploaded drawing.
/// </summary>
[TestClass]
public sealed class ModuleDrawingCreationTests
{
    private const int Sweden = 1, H0 = 1, Fremo = 1;
    private const int OwnerId = 10, OtherId = 11;
    private const int Straight = 1, Unmeasured = 2, Curved = 3;
    private const int SingleTrack = 1;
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

    private static byte[] EndProfileFile => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Test data", "FREMO-1A00.endprofile.json"));

    private ModuleDrawingCreationService Service => new(_factory, new ModuleCatalogueService(_factory, _factory.Time), new DocumentService(_factory, new SystemTimeProvider(), new FakeLogger<DocumentService>()));

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(new Country { Id = Sweden, EnglishName = "Sweden", IsoCode = "se", DomainSuffix = "se", Languages = "sv" });
        await _factory.SeedAsync(
            new Person { Id = OwnerId, CountryId = Sweden, FirstName = "Anna", LastName = "Ägare", CityName = "Växjö" },
            new Person { Id = OtherId, CountryId = Sweden, FirstName = "Bo", LastName = "Annan", CityName = "Växjö" });
        await _factory.SeedAsync(new Scale { Id = H0, ShortName = "H0", Denominator = 87 });
        await _factory.SeedAsync(new ModuleStandard { Id = Fremo, ShortName = "FREMO/H0-RE", ScaleId = H0, TrackSystem = "CODE 75-100", MainThemeId = 1 });
        await _factory.SeedAsync(new Document { Id = 5, FileExtension = EndProfileDrawings.FileExtension, ContentType = EndProfileDrawings.ContentType, Content = EndProfileFile });
        await _factory.SeedAsync(new ModuleEndProfile { Id = SingleTrack, ScaleId = H0, Designation = "FREMO/1A00", ModuleStandardId = Fremo, DrawingId = 5, WidthMillimeter = 500, NumberOfTracks = 1, IsDefault = true });
        await _factory.SeedAsync(
            new Module { Id = Straight, FullName = "Rakt", ScaleId = H0, StandardId = Fremo, Straight = 900, Length = 900, Width = 500, NumberOfThroughTracks = 1, ModuleOwnerships = [new ModuleOwnership { PersonId = OwnerId, OwnedShare = 1 }] },
            new Module { Id = Unmeasured, FullName = "Okänd", ScaleId = H0, StandardId = Fremo, NumberOfThroughTracks = 1, ModuleOwnerships = [new ModuleOwnership { PersonId = OwnerId, OwnedShare = 1 }] },
            new Module { Id = Curved, FullName = "Kurva", ScaleId = H0, StandardId = Fremo, Radius = 2000, Angle = 15, Width = 500, NumberOfThroughTracks = 1, ModuleOwnerships = [new ModuleOwnership { PersonId = OwnerId, OwnedShare = 1 }] });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    private static DrawnModule Read(byte[] content) => new ModuleImporter().Import(Encoding.UTF8.GetString(content)).Item.Module;

    [TestMethod]
    public async Task TwoEndsAreProposedTheStandardsEndProfile()
    {
        var data = await Service.GetAsync(Owner, Straight);

        Assert.IsNotNull(data);
        CollectionAssert.AreEqual(new[] { new ModuleDrawingEnd("A", SingleTrack), new ModuleDrawingEnd("B", SingleTrack) }, data.Ends.ToArray());
        Assert.AreEqual("FREMO/1A00", data.EndProfiles.Single().Designation);
    }

    [TestMethod]
    public async Task OnlyThoseWhoMayEditTheModuleCreateItsDrawing()
    {
        Assert.IsNull(await Service.GetAsync(Other, Straight));
        Assert.AreEqual("NotAuthorised", (await Service.CreateAsync(Other, Straight, [SingleTrack, SingleTrack])).MessageKey);
        Assert.IsNull((await _factory.FindAsync<Module>(Straight))!.ModuleDrawingId);
    }

    [TestMethod]
    public async Task TheDrawingIsCreatedAndSaved()
    {
        var result = await Service.CreateAsync(Owner, Straight, [SingleTrack, SingleTrack]);

        Assert.IsTrue(result.IsSaved, $"{result.MessageKey}: {string.Join(" ", result.Notes)}");
        var documentId = (await _factory.FindAsync<Module>(Straight))!.ModuleDrawingId;
        Assert.IsNotNull(documentId);
        var drawn = Read((await _factory.FindAsync<Document>(documentId.Value))!.Content);
        Assert.AreEqual(Straight, ExternalReferences.ModuleRegistryId(drawn.ExternalReferences, ExternalReferences.ModuleId));
        Assert.AreEqual("Rakt", drawn.Name);
        Assert.AreEqual("Anna Ägare", drawn.ModuleOwners);
        Assert.HasCount(2, drawn.Drawing.EndPlates);
        Assert.IsNull(await Service.GetAsync(Owner, Straight), "A module with a drawing gets no new one.");
    }

    [TestMethod]
    public async Task TheDrawingOfAStationHasItsTracksUnassigned()
    {
        await _factory.SeedAsync(new Station { Id = 40, FullName = "Rakt", Signature = "Rkt", PrimaryModuleId = Straight, StationTracks = [new StationTrack { Designation = "1", DisplayOrder = 1, MaxTrainLength = 0.7, DirectionId = (int)StationTrackDirection.Bidirectional }] });
        using (var dbContext = _factory.CreateDbContext())
        {
            dbContext.Modules.Single(m => m.Id == Straight).StationId = 40;
            await dbContext.SaveChangesAsync();
        }

        var result = await Service.CreateAsync(Owner, Straight, [SingleTrack, SingleTrack]);

        Assert.IsTrue(result.IsSaved, $"{result.MessageKey}: {string.Join(" ", result.Notes)}");
        var drawn = Read((await _factory.FindAsync<Document>((await _factory.FindAsync<Module>(Straight))!.ModuleDrawingId!.Value))!.Content);
        Assert.AreEqual(("1", 0.7), (drawn.Tracks.Single().Designation, drawn.Tracks.Single().Length));
        Assert.IsNotEmpty(drawn.Drawing.TrackElements);
        Assert.IsTrue(drawn.Drawing.TrackElements.All(e => e.StationTrackId is null));
        using var after = _factory.CreateDbContext();
        Assert.AreEqual(0.7, after.StationTracks.Single().MaxTrainLength, "Not the length auto-draw gave the track.");
    }

    [TestMethod]
    public async Task EveryEndMustHaveAnEndProfile()
    {
        Assert.AreEqual("SelectEndProfileForEveryEnd", (await Service.CreateAsync(Owner, Straight, [SingleTrack, null])).MessageKey);
        Assert.AreEqual("SelectEndProfileForEveryEnd", (await Service.CreateAsync(Owner, Straight, [SingleTrack])).MessageKey);
        Assert.AreEqual("SelectEndProfileForEveryEnd", (await Service.CreateAsync(Owner, Straight, [SingleTrack, 99])).MessageKey);
    }

    [TestMethod]
    public async Task AModuleWithoutMeasuresIsNotDrawn()
    {
        var result = await Service.CreateAsync(Owner, Unmeasured, [SingleTrack, SingleTrack]);

        Assert.IsFalse(result.IsSaved);
        Assert.AreEqual("ModuleDrawingNotCreated", result.MessageKey);
        Assert.IsNotEmpty(result.Notes);
        Assert.IsNull((await _factory.FindAsync<Module>(Unmeasured))!.ModuleDrawingId);
    }

    [TestMethod]
    public async Task OnlyACurveCanHaveStraightSides()
    {
        Assert.IsTrue((await Service.GetAsync(Owner, Curved))!.HasCurve);
        Assert.IsFalse((await Service.GetAsync(Owner, Straight))!.HasCurve);
    }

    [TestMethod]
    public async Task ACurveIsDrawnWithStraightSidesWhenChosen()
    {
        var result = await Service.CreateAsync(Owner, Curved, [SingleTrack, SingleTrack], hasStraightSides: true);

        Assert.IsTrue(result.IsSaved, $"{result.MessageKey}: {string.Join(" ", result.Notes)}");
        var drawn = Read((await _factory.FindAsync<Document>((await _factory.FindAsync<Module>(Curved))!.ModuleDrawingId!.Value))!.Content);
        Assert.AreEqual(CurveSides.Straight, drawn.Drawing.AutoDraw!.Parameters!.CurveSides);
        Assert.IsTrue(drawn.Drawing.Sides.All(side => side.Path.Steps.All(step => step is LineStep)));
    }

    [TestMethod]
    public async Task ACurveIsDrawnWithSidesThatFollowItByDefault()
    {
        var result = await Service.CreateAsync(Owner, Curved, [SingleTrack, SingleTrack]);

        Assert.IsTrue(result.IsSaved, $"{result.MessageKey}: {string.Join(" ", result.Notes)}");
        var drawn = Read((await _factory.FindAsync<Document>((await _factory.FindAsync<Module>(Curved))!.ModuleDrawingId!.Value))!.Content);
        Assert.AreEqual(CurveSides.Curved, drawn.Drawing.AutoDraw!.Parameters!.CurveSides);
        Assert.IsFalse(drawn.Drawing.Sides.All(side => side.Path.Steps.All(step => step is LineStep)));
    }
}