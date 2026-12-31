using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Logging.Testing;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Extensions;
using ModulesRegistry.Services.Implementations;
using System.Security.Claims;
using System.Text;
using Tellurian.Trains.Models.Drawings.Geometry;
using Tellurian.Trains.Models.Drawings.Json;
using ExportOptions = Tellurian.Trains.Models.Layouts.ExportOptions;
using Tellurian.Trains.Models.Layouts.Json;
using DrawnModule = Tellurian.Trains.Models.Drawings.Module;
using ExternalReferences = Tellurian.Trains.Models.Layouts.ExternalReferences;
using Module = ModulesRegistry.Data.Module;
using ModuleMeasures = Tellurian.Trains.Models.Drawings.ModuleMeasures;
using ModuleRegistryDimensions = Tellurian.Trains.Models.Drawings.ModuleRegistryDimensions;
using ModuleShape = Tellurian.Trains.Models.Drawings.ModuleShape;
using ModuleRegistryData = Tellurian.Trains.Models.Drawings.ModuleRegistryData;
using ModuleDrawing = Tellurian.Trains.Models.Drawings.ModuleDrawing;
using PathDrawing = Tellurian.Trains.Models.Drawings.PathDrawing;
using RailSystem = Tellurian.Trains.Models.Drawings.RailSystem;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// The drawing of a module: only a module file from Module Draw is accepted, not one that belongs to another module, and only from
/// those who may edit the module, which then takes what comes from the drawing. Every signed-in user gets it, with what the
/// Registry owns or shares written into it.
/// </summary>
[TestClass]
public sealed class ModuleDrawingTests
{
    private const int Sweden = 1;
    private const int OwnerId = 10, OtherId = 11;
    private const int ModuleId = 1, OtherModuleId = 2;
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

    private static byte[] ModuleFile(int? registryModuleId = null, Action<DrawnModule>? edit = null)
    {
        var module = new DrawnModule { Id = Guid.NewGuid(), Name = "Drawn name" };
        edit?.Invoke(module);
        if (registryModuleId is int id) module.ExternalReferences = ExternalReferences.WithModuleRegistryId(null, ExternalReferences.ModuleId, id);
        return Encoding.UTF8.GetBytes(new ModuleExporter().Write(new ModuleFileContent { Module = module }, ExportOptions.Default));
    }

    private static DrawnModule Read(byte[] content) => new ModuleImporter().Import(Encoding.UTF8.GetString(content)).Item.Module;

    private DocumentService Documents => new(_factory, new SystemTimeProvider(), new FakeLogger<DocumentService>());
    private ModuleService Modules => new(_factory, new SystemTimeProvider());

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(new Country { Id = Sweden, EnglishName = "Sweden", DomainSuffix = "se", Languages = "sv" });
        await _factory.SeedAsync(
            new Person { Id = OwnerId, CountryId = Sweden, FirstName = "Anna", LastName = "Ägare", CityName = "Växjö", FremoOwnerSignature = "AÄ" },
            new Person { Id = OtherId, CountryId = Sweden, FirstName = "Bo", LastName = "Annan", CityName = "Växjö" });
        await _factory.SeedAsync(new Scale { Id = 1, ShortName = "H0", Denominator = 87 });
        await _factory.SeedAsync(new ModuleStandard { Id = 1, ShortName = "FREMO H0-RE", ScaleId = 1, TrackSystem = "Track", PreferredTheme = "Europe" });
        await _factory.SeedAsync(
            new Module { Id = ModuleId, FullName = "Tellby", FremoNumber = 12, ScaleId = 1, StandardId = 1, ModuleOwnerships = [new ModuleOwnership { PersonId = OwnerId, OwnedShare = 1 }] },
            new Module { Id = OtherModuleId, FullName = "Other", ScaleId = 1, StandardId = 1, ModuleOwnerships = [new ModuleOwnership { PersonId = OtherId, OwnedShare = 1 }] });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public void AModuleFileIsAccepted()
    {
        Assert.IsNull(ModuleDrawings.ErrorKey(ModuleFile(), ModuleId));
        Assert.IsNull(ModuleDrawings.ErrorKey([.. Encoding.UTF8.Preamble, .. ModuleFile()], ModuleId));
        Assert.IsNull(ModuleDrawings.ErrorKey(ModuleFile(ModuleId), ModuleId));
    }

    [TestMethod]
    public void OtherFilesAreNotModuleDrawings()
    {
        Assert.AreEqual("NotAModuleDrawing", ModuleDrawings.ErrorKey(Encoding.UTF8.GetBytes("not json"), ModuleId));
        Assert.AreEqual("NotAModuleDrawing", ModuleDrawings.ErrorKey(Encoding.UTF8.GetBytes("""{ "name": "Module" }"""), ModuleId));
        Assert.AreEqual("NotAModuleDrawing", ModuleDrawings.ErrorKey([0x50, 0x4B, 0x03, 0x04], ModuleId));
    }

    [TestMethod]
    public void AFileOfAnotherModuleIsRefused()
    {
        Assert.AreEqual("ModuleDrawingOfAnotherModule", ModuleDrawings.ErrorKey(ModuleFile(OtherModuleId), ModuleId));
    }

    private static Module Registered => new() { Id = ModuleId, FullName = "Tellby", SpeedLimit = 60, IsStandAlone = false, FunctionalState = 2 };

    private static Module RegisteredWithOwner
    {
        get
        {
            var module = Registered;
            module.ModuleOwnerships = [new ModuleOwnership { OwnedShare = 1, Module = module, Person = new Person { FirstName = "Anna", LastName = "Ägare" } }];
            return module;
        }
    }

    [TestMethod]
    public void TheRegistrysDataIsWrittenIntoTheFile()
    {
        var module = Read(ModuleDrawings.WithRegistryData(ModuleFile(), RegisteredWithOwner));

        Assert.AreEqual(ModuleId, ExternalReferences.ModuleRegistryId(module.ExternalReferences, ExternalReferences.ModuleId));
        Assert.AreEqual("Anna Ägare", module.ModuleOwners);
        Assert.AreEqual("Tellby", module.Name);
        Assert.AreEqual(60, module.SpeedLimit);
        Assert.IsFalse(module.IsStandAlone);
        Assert.AreEqual(2, module.FunctionalState);
    }

    [TestMethod]
    public void ASharedValueTheRegistryLacksKeepsTheDrawings()
    {
        var module = Read(ModuleDrawings.WithRegistryData(ModuleFile(edit: m => m.PackageLabel = "Tellby package"), Registered));

        Assert.AreEqual("Tellby package", module.PackageLabel);
    }

    [TestMethod]
    public void AFileThatCantBeReadIsGivenAsStored()
    {
        byte[] content = [1, 2, 3];
        Assert.AreSequenceEqual(content, ModuleDrawings.WithRegistryData(content, RegisteredWithOwner));
    }

    [TestMethod]
    public void TheModuleTakesWhatComesFromTheDrawing()
    {
        var module = new Module { Is2R = true, IsDuckunder = false, Length = 1, PackageLabel = "Registry package" };
        var shared = new ModuleRegistryData
        {
            Name = "Drawn name",
            PackageLabel = "Drawn package",
            SpeedLimit = 80,
            RailSystems = [RailSystem.ThreeRail],
            IsDuckunder = true,
            NumberOfThroughTracks = 2,
            Measures = new ModuleMeasures { NumberOfSections = 2 },
            Dimensions = new() { Shape = ModuleShape.Regular, Radius = 2000, Angle = 15, Straight = 0, Length = 523.6, Width = 500 },
        };

        module.TakeFromDrawing(shared);

        Assert.IsFalse(module.Is2R);
        Assert.IsTrue(module.Is3R);
        Assert.IsTrue(module.IsDuckunder);
        Assert.AreEqual(2, module.NumberOfThroughTracks);
        Assert.AreEqual(2000, module.Radius);
        Assert.AreEqual(15, module.Angle);
        Assert.AreEqual(523.6, module.Length);
        Assert.AreEqual(500, module.Width);
        Assert.AreEqual((short)2, module.NumberOfSections);
        Assert.AreEqual("Registry package", module.PackageLabel, "What goes both ways is only taken where the Registry has none.");
        Assert.AreEqual((short)80, module.SpeedLimit);
    }

    /// <summary>
    /// A straight module 1000 mm long and 500 mm wide, whose first side starts <paramref name="gap"/> mm from the corner of its end plate.
    /// </summary>
    private static byte[] StraightModuleFile(double gap) => ModuleFile(edit: m =>
    {
        m.PackageLabel = "Drawn package";
        m.Drawing = new ModuleDrawing
        {
            EndPlates =
            [
                new() { Id = 1, Pose = new(Point.Origin, Angle.Half), Width = 500 },
                new() { Id = 2, Pose = new(new(1000, 0), Angle.Zero), Width = 500 },
            ],
            MainPath = PathDrawing.Polyline([new(0, 0), new(1000, 0)]),
            Sides =
            [
                new() { FromPlate = 1, ToPlate = 2, Path = PathDrawing.Polyline([new(0, -250 + gap), new(1000, -250)]) },
                new() { FromPlate = 2, ToPlate = 1, Path = PathDrawing.Polyline([new(1000, 250), new(0, 250)]) },
            ],
        };
    });

    [TestMethod]
    [DataRow(0, 500.0, DisplayName = "Sides that meet the end plates give the width")]
    [DataRow(2, null, DisplayName = "A gap of 2 mm gives everything but the width")]
    public void ADrawingIsReadAlsoWhenASideDoesNotMeetItsEndPlate(double gap, double? expectedWidth)
    {
        var shared = ModuleDrawings.SharedData(StraightModuleFile(gap));

        Assert.IsNotNull(shared?.Measures);
        Assert.AreEqual(1000, shared.Dimensions!.Straight);
        Assert.AreEqual(expectedWidth, shared.Dimensions.Width);
        Assert.AreEqual("Drawn package", shared.PackageLabel);
    }

    [TestMethod]
    public async Task ADrawingWithASideThatDoesNotMeetItsEndPlateIsUploadedFromModuleDraw()
    {
        var file = StraightModuleFile(gap: 2);

        var result = await Documents.SaveModuleDrawingAsync(Owner, ModuleId, file);

        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, result.Status);
        var module = (await _factory.FindAsync<Module>(ModuleId))!;
        Assert.AreEqual(1000, module.Length);
        Assert.AreEqual(1000, module.Straight);
        var stored = Read((await _factory.FindAsync<Document>(module.ModuleDrawingId!.Value))!.Content);
        Assert.AreEqual("Tellby", stored.Name);
        Assert.HasCount(2, stored.Drawing.Sides, "The drawing itself is stored as drawn.");
        Assert.AreEqual(-248, stored.Drawing.Sides[0].Path.ToPath().Start.Y, 0.001);
    }

    [TestMethod]
    public void TheMeasuresOfADrawingAreRounded()
    {
        var module = new Module();
        var shared = new ModuleRegistryData
        {
            Name = "Drawn name",
            Dimensions = new() { Shape = ModuleShape.Regular, Radius = 2999.9999999999995, Angle = 44.999999999999993, Straight = 120.00000000000001, Length = 2356.1944901923448, Width = 500.00000000000068 },
        };

        module.TakeFromDrawing(shared);

        Assert.AreEqual(3000, module.Radius);
        Assert.AreEqual(45, module.Angle);
        Assert.AreEqual(120, module.Straight);
        Assert.AreEqual(2356.2, module.Length);
        Assert.AreEqual(500, module.Width);
    }

    [TestMethod]
    [DataRow(null, DisplayName = "Without a drawn length")]
    [DataRow(1180.0, DisplayName = "With a track beside the centre line")]
    public void ADrawingThatDoesNotTellTheShapeLeavesTheDimensionsThatFitIt(double? drawnLength)
    {
        var module = new Module { ModuleDrawingId = 1, Radius = 2000, Angle = 30, Straight = 120, Length = 1167.2, Width = 520 };

        Assert.IsFalse(module.TakeDimensions(new() { Shape = ModuleShape.Unknown, Length = drawnLength }));

        Assert.AreEqual((2000, 30, 120, 1167.2, 520), (module.Radius, module.Angle, module.Straight, module.Length, module.Width));
        Assert.IsFalse(module.HasDimensionsInDrawing());
    }

    [TestMethod]
    [DataRow(ModuleShape.Unknown, DisplayName = "The drawn length contradicts them")]
    [DataRow(ModuleShape.Irregular, DisplayName = "The shape can't be described")]
    public void DimensionsThatDoNotDescribeTheModuleAreCleared(ModuleShape shape)
    {
        var module = new Module { ModuleDrawingId = 1, Radius = 2000, Angle = 30, Straight = 120, Length = 1167.2, Width = 520 };

        Assert.IsTrue(module.TakeDimensions(new() { Shape = shape, Length = 1500 }));

        Assert.AreEqual((null, null, null, 1500, null), (module.Radius, module.Angle, module.Straight, module.Length, module.Width));
        Assert.IsTrue(module.HasDimensionsInDrawing());
        Assert.AreEqual(1500, module.TotalLength());
        Assert.Contains("1500mm", module.Description().Value);
        module.ModuleDrawingId = null;
        Assert.AreEqual(0, module.TotalLength(), "Without the drawing, the length is calculated again.");
    }

    [TestMethod]
    public void AStraightDrawingClearsTheRadius()
    {
        var module = new Module { Radius = 2000, Angle = 30, Length = 1047 };

        module.TakeFromDrawing(new ModuleRegistryData { Name = "Drawn name", Dimensions = new() { Shape = ModuleShape.Regular, Length = 1000, Straight = 1000 } });

        Assert.IsNull(module.Radius, "The drawing's main path is straight.");
        Assert.AreEqual(1000, module.Straight);
    }

    [TestMethod]
    public void ADrawingWithoutEndProfilesLeavesTheRailSystems()
    {
        var module = new Module { Is2R = true, Is3R = true };

        module.TakeFromDrawing(new ModuleRegistryData { Name = "Drawn name" });

        Assert.IsTrue(module.Is2R);
        Assert.IsTrue(module.Is3R);
    }

    [TestMethod]
    public void AModulesJsonDocumentIsItsDrawing()
    {
        Assert.AreEqual((ModuleId, (int?)7, nameof(Module)), DocumentService.DocumentedObject(new Module { Id = ModuleId, ModuleDrawingId = 7 }, ModuleDrawings.FileExtension));
        Assert.AreEqual(nameof(Module.ModuleDrawing), DocumentService.DocumentKind(new Module(), ModuleDrawings.FileExtension));
    }

    [TestMethod]
    public async Task TheOwnerUploadsTheDrawing()
    {
        var (count, _, document) = await Documents.SaveAsync(Owner, new FakeFile(ModuleFile()), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000);

        Assert.AreEqual(1, Math.Sign(count));
        Assert.AreEqual(ModuleDrawings.ContentType, document!.ContentType);
        Assert.AreEqual(document.Id, (await _factory.FindAsync<Module>(ModuleId))!.ModuleDrawingId);
    }

    [TestMethod]
    public async Task AnUploadedDrawingSetsWhatComesFromIt()
    {
        await Documents.SaveAsync(Owner, new FakeFile(ModuleFile(edit: m => { m.NumberOfThroughTracks = 2; m.PackageLabel = "Tellby package"; })), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000);

        var module = (await _factory.FindAsync<Module>(ModuleId))!;
        Assert.AreEqual(2, module.NumberOfThroughTracks);
        Assert.AreEqual("Tellby package", module.PackageLabel);
        Assert.AreEqual("Tellby", module.FullName, "The Registry's name stays.");
    }

    [TestMethod]
    public async Task AnUploadedDrawingIsStoredWithTheRegistrysOwnersNameAndNumber()
    {
        var file = ModuleFile(edit: m => { m.Prefix = "XX"; m.Number = 99; m.ModuleOwners = "Drawn owner"; });
        var (_, _, document) = await Documents.SaveAsync(Owner, new FakeFile(file), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000);

        var stored = Read((await _factory.FindAsync<Document>(document!.Id))!.Content);
        Assert.AreEqual("AÄ", stored.Prefix);
        Assert.AreEqual(12, stored.Number);
        Assert.IsTrue(stored.HasFremoDesignation);
        Assert.AreEqual("Anna Ägare", stored.ModuleOwners);
        Assert.AreEqual("Tellby", stored.Name);
        Assert.AreEqual(ModuleId, ExternalReferences.ModuleRegistryId(stored.ExternalReferences, ExternalReferences.ModuleId));
    }

    [TestMethod]
    public void AGroupsShortNameIsThePrefix()
    {
        var module = Registered;
        module.FremoNumber = 3;
        module.ModuleOwnerships = [new ModuleOwnership { OwnedShare = 1, Module = module, Group = new Group { ShortName = "MC", FullName = "Module Club" } }];

        var drawn = Read(ModuleDrawings.WithRegistryData(ModuleFile(edit: m => m.Prefix = "XX"), module));

        Assert.AreEqual("MC", drawn.Prefix);
        Assert.AreEqual(3, drawn.Number);
        Assert.IsFalse(drawn.HasFremoDesignation, "Only a person's signature is a FREMO prefix.");
    }

    [TestMethod]
    public void TheRegistryIsAuthoritativeForTheIdentityAlsoWhenItHasNone()
    {
        var drawn = Read(ModuleDrawings.WithRegistryData(ModuleFile(edit: m => { m.Prefix = "XX"; m.Number = 99; m.HasFremoDesignation = true; m.ModuleOwners = "Drawn owner"; }), Registered));

        Assert.IsNull(drawn.Prefix);
        Assert.IsNull(drawn.Number);
        Assert.IsFalse(drawn.HasFremoDesignation);
        Assert.IsNull(drawn.ModuleOwners);
        Assert.AreEqual("Tellby", drawn.Name);
    }

    [TestMethod]
    public async Task AReuploadedDrawingIsStoredWithTheRegistrysOwnersNameAndNumber()
    {
        await Documents.SaveAsync(Owner, new FakeFile(ModuleFile()), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000);
        var file = ModuleFile(edit: m => { m.Name = "Renamed"; m.Prefix = "XX"; m.Number = 99; m.ModuleOwners = "Drawn owner"; });

        var (count, _, document) = await Documents.SaveAsync(Owner, new FakeFile(file), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000);

        Assert.AreEqual(1, Math.Sign(count));
        var stored = Read((await _factory.FindAsync<Document>(document!.Id))!.Content);
        Assert.AreEqual(("Tellby", "AÄ", (int?)12, "Anna Ägare"), (stored.Name, stored.Prefix, stored.Number, stored.ModuleOwners));
    }

    [TestMethod]
    public async Task AReuploadThroughTheApiIsStoredWithTheRegistrysOwnersNameAndNumber()
    {
        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, (await Documents.SaveModuleDrawingAsync(Owner, ModuleId, ModuleFile(edit: m => m.Revision = 1))).Status);
        var file = ModuleFile(edit: m => { m.Revision = 2; m.Name = "Renamed"; m.Prefix = "XX"; m.Number = 99; m.ModuleOwners = "Drawn owner"; });

        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, (await Documents.SaveModuleDrawingAsync(Owner, ModuleId, file)).Status);

        var documentId = (await _factory.FindAsync<Module>(ModuleId))!.ModuleDrawingId!.Value;
        var stored = Read((await _factory.FindAsync<Document>(documentId))!.Content);
        Assert.AreEqual(("Tellby", "AÄ", (int?)12, "Anna Ägare"), (stored.Name, stored.Prefix, stored.Number, stored.ModuleOwners));
    }

    private async Task SetPrefixAsync(int personId, string? prefix)
    {
        using var dbContext = _factory.CreateDbContext();
        var person = (await dbContext.People.FindAsync(personId))!;
        person.FremoOwnerSignature = prefix;
        await dbContext.SaveChangesAsync();
    }

    private async Task<string?> PrefixAsync(int personId) => (await _factory.FindAsync<Person>(personId))!.FremoOwnerSignature;

    [TestMethod]
    public async Task AnOwnerWithoutPrefixGetsTheDrawings()
    {
        await SetPrefixAsync(OwnerId, null);

        var (_, _, document) = await Documents.SaveAsync(Owner, new FakeFile(ModuleFile(edit: m => m.Prefix = " SF ")), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000);

        Assert.AreEqual("SF", await PrefixAsync(OwnerId));
        Assert.AreEqual("SF", Read((await _factory.FindAsync<Document>(document!.Id))!.Content).Prefix);
    }

    [TestMethod]
    public async Task AnOwnersPrefixIsNotChangedByTheDrawings()
    {
        await Documents.SaveAsync(Owner, new FakeFile(ModuleFile(edit: m => m.Prefix = "XX")), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000);

        Assert.AreEqual("AÄ", await PrefixAsync(OwnerId));
    }

    [TestMethod]
    public async Task APrefixAnotherPersonHasIsNotTaken()
    {
        await SetPrefixAsync(OwnerId, null);
        await SetPrefixAsync(OtherId, "BA");

        var (_, _, document) = await Documents.SaveAsync(Owner, new FakeFile(ModuleFile(edit: m => m.Prefix = "BA")), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000);

        Assert.IsNull(await PrefixAsync(OwnerId));
        Assert.IsNull(Read((await _factory.FindAsync<Document>(document!.Id))!.Content).Prefix);
    }

    [TestMethod]
    public async Task DrawingsAreAddedAndReplacedOnlyForModulesTheUserMayEdit()
    {
        int[] ids = [ModuleId, OtherModuleId];
        CollectionAssert.AreEquivalent(new[] { ModuleId }, (await Modules.UserMayEditAsync(Owner, ids)).ToArray());
        CollectionAssert.AreEquivalent(new[] { OtherModuleId }, (await Modules.UserMayEditAsync(Other, ids)).ToArray());

        await Documents.SaveAsync(Owner, new FakeFile(ModuleFile()), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000);

        CollectionAssert.AreEquivalent(new[] { ModuleId }, (await Modules.UserMayEditAsync(Owner, ids)).ToArray(), "Also with a drawing, to replace it.");
        Assert.IsEmpty(await Modules.UserMayEditAsync(null, ids));
    }

    [TestMethod]
    public async Task OnlyAModuleFileIsUploaded()
    {
        Assert.AreEqual("NotAModuleDrawing", (await Documents.SaveAsync(Owner, new FakeFile(Encoding.UTF8.GetBytes("{}")), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000)).Message);
        Assert.IsNull((await _factory.FindAsync<Module>(ModuleId))!.ModuleDrawingId);
    }

    [TestMethod]
    public async Task ADrawingStartedFromAnotherModuleIsUploadedNamingThisOne()
    {
        var (count, _, document) = await Documents.SaveAsync(Owner, new FakeFile(ModuleFile(OtherModuleId)), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000);

        Assert.AreEqual(1, Math.Sign(count));
        Assert.AreEqual(document!.Id, (await _factory.FindAsync<Module>(ModuleId))!.ModuleDrawingId);
        var stored = (await _factory.FindAsync<Document>(document.Id))!.Content;
        Assert.AreEqual(ModuleId, ExternalReferences.ModuleRegistryId(Read(stored).ExternalReferences, ExternalReferences.ModuleId));
    }

    [TestMethod]
    public async Task OnlyThoseWhoMayEditTheModuleUpload()
    {
        Assert.AreEqual(0, (await Documents.SaveAsync(Other, new FakeFile(ModuleFile()), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000)).Count);
        Assert.IsNull((await _factory.FindAsync<Module>(ModuleId))!.ModuleDrawingId);
    }

    [TestMethod]
    public async Task EveryoneGetsTheDrawingWithTheRegistrysData()
    {
        await Documents.SaveAsync(Owner, new FakeFile(ModuleFile()), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000);
        var documentId = (await _factory.FindAsync<Module>(ModuleId))!.ModuleDrawingId!.Value;

        var drawing = await Modules.FindDrawingAsync(Other, ModuleId);
        var download = await Modules.FindDrawingByDocumentIdAsync(Other, documentId);

        Assert.IsNotNull(drawing);
        Assert.AreEqual(ModuleId, ExternalReferences.ModuleRegistryId(Read(drawing.Value.Content).ExternalReferences, ExternalReferences.ModuleId));
        Assert.IsTrue(download.IsModuleDrawing);
        CollectionAssert.AreEqual(drawing.Value.Content, download.Content);
        Assert.IsNull(await Modules.FindDrawingAsync(null, ModuleId));
    }

    [TestMethod]
    public async Task AModuleWithoutDrawingHasNone()
    {
        await _factory.SeedAsync(new Document { Id = 7, FileExtension = "pdf", ContentType = "application/pdf", Content = [1] });

        Assert.IsNull(await Modules.FindDrawingAsync(Owner, ModuleId));
        Assert.IsFalse((await Modules.FindDrawingByDocumentIdAsync(Owner, 7)).IsModuleDrawing);
    }

    [TestMethod]
    public async Task DeletingTheDrawingClearsTheReference()
    {
        await Documents.SaveAsync(Owner, new FakeFile(ModuleFile()), new Module { Id = ModuleId }, ModuleDrawings.FileExtension, 100_000);
        var documentId = (await _factory.FindAsync<Module>(ModuleId))!.ModuleDrawingId!.Value;

        var (count, _) = await Documents.DeleteAsync(Owner, documentId);

        Assert.AreEqual(1, Math.Sign(count));
        Assert.IsNull((await _factory.FindAsync<Module>(ModuleId))!.ModuleDrawingId);
        Assert.IsNull(await _factory.FindAsync<Document>(documentId));
    }

    [TestMethod]
    public async Task EveryoneSeesTheModule()
    {
        var module = await Modules.FindForViewAsync(Other, ModuleId);

        Assert.IsNotNull(module);
        Assert.AreEqual("FREMO H0-RE", module.Standard.ShortName);
        Assert.AreEqual(OwnerId, module.ModuleOwnerships.Single().Person!.Id);
        Assert.IsNull(await Modules.FindForViewAsync(null, ModuleId));
    }

    private sealed class FakeFile(byte[] content) : IBrowserFile
    {
        public string Name => "module.module.json";
        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;
        public long Size => content.Length;
        public string ContentType => "application/json";
        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) => new MemoryStream(content);
    }
}