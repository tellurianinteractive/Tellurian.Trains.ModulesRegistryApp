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
using DrawnModule = Tellurian.Trains.Models.Drawings.Module;
using Country = ModulesRegistry.Data.Country;
using ExportOptions = Tellurian.Trains.Models.Layouts.ExportOptions;
using Module = ModulesRegistry.Data.Module;
using ModuleExit = ModulesRegistry.Data.ModuleExit;
using ModuleStandard = ModulesRegistry.Data.ModuleStandard;
using Scale = ModulesRegistry.Data.Scale;
using Station = ModulesRegistry.Data.Station;
using StationTrack = ModulesRegistry.Data.StationTrack;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// What Module Draw gets to draw the modules a user may edit (decided 2026-12-05): whose modules the user may choose, those modules,
/// a module's data to auto-draw it from, and its SketchUp drawing. Only modules the user may edit are given.
/// </summary>
[TestClass]
public sealed class ModuleForDrawingTests
{
    private const int Sweden = 1, Norway = 2;
    private const int OwnerId = 10, OtherId = 11, DataAdministratorId = 12, AdministratorId = 13, NorwegianId = 14, MemberId = 15, MemberWithoutModulesId = 16;
    private const int ClubId = 3, NorwegianClubId = 4;
    private const int LineModule = 1, StationModule = 2, ClubModule = 3, OthersModule = 4, NorwegianModule = 5, NorwegianClubModule = 6, MembersModule = 7;
    private const int B96 = 7;
    private const int SkpDocument = 30;
    private SqliteDbContextFactory _factory = null!;

    private static ClaimsPrincipal Principal(int personId, int countryId = Sweden, params Claim[] claims) => new(new ClaimsIdentity(
    [
        new Claim(AppClaimTypes.ObjectId, Guid.NewGuid().ToString()),
        new Claim(AppClaimTypes.UserId, personId.ToString()),
        new Claim(AppClaimTypes.PersonId, personId.ToString()),
        new Claim(AppClaimTypes.CountryId, countryId.ToString()),
        .. claims,
    ], "Test"));

    private static ClaimsPrincipal Owner => Principal(OwnerId);
    private static ClaimsPrincipal Other => Principal(OtherId);
    private static ClaimsPrincipal DataAdministrator => Principal(DataAdministratorId);
    private static ClaimsPrincipal CountryAdministrator => Principal(AdministratorId, Sweden, new Claim(AppClaimTypes.CountryAdministrator, "true"));
    private static ClaimsPrincipal GlobalAdministrator => Principal(AdministratorId, Sweden, new Claim(AppClaimTypes.GlobalAdministrator, "true"));

    private ModuleForDrawingService Service => new(_factory);

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(
            new Country { Id = Sweden, EnglishName = "Sweden", DomainSuffix = "se", IsoCode = "SE", Languages = "sv" },
            new Country { Id = Norway, EnglishName = "Norway", DomainSuffix = "no", IsoCode = "NO", Languages = "nb" });
        await _factory.SeedAsync(
            new Person { Id = OwnerId, CountryId = Sweden, FirstName = "Anna", LastName = "Ägare", CityName = "Växjö" },
            new Person { Id = OtherId, CountryId = Sweden, FirstName = "Bo", LastName = "Annan", CityName = "Växjö" },
            new Person { Id = DataAdministratorId, CountryId = Sweden, FirstName = "Cecilia", LastName = "Data", CityName = "Växjö" },
            new Person { Id = AdministratorId, CountryId = Sweden, FirstName = "Dan", LastName = "Admin", CityName = "Växjö" },
            new Person { Id = MemberId, CountryId = Sweden, FirstName = "Eva", LastName = "Medlem", CityName = "Växjö" },
            new Person { Id = MemberWithoutModulesId, CountryId = Sweden, FirstName = "Filip", LastName = "Medlem", CityName = "Växjö" },
            new Person { Id = NorwegianId, CountryId = Norway, FirstName = "Anna", LastName = "Nordmann", CityName = "Oslo" },
            new Group { Id = ClubId, CountryId = Sweden, FullName = "Tellby modulklubb", ShortName = "TMK", Category = "Club", CityName = "Växjö" },
            new Group { Id = NorwegianClubId, CountryId = Norway, FullName = "Oslo modulklubb", ShortName = "OMK", Category = "Club", CityName = "Oslo" });
        await _factory.SeedAsync(
            new GroupMember { Id = 1, GroupId = ClubId, PersonId = DataAdministratorId, IsDataAdministrator = true },
            new GroupMember { Id = 2, GroupId = ClubId, PersonId = MemberId },
            new GroupMember { Id = 3, GroupId = ClubId, PersonId = MemberWithoutModulesId });
        await _factory.SeedAsync(new Scale { Id = 1, ShortName = "H0", Denominator = 87 }, new Scale { Id = 2, ShortName = "N", Denominator = 160 });
        await _factory.SeedAsync(
            new ModuleStandard { Id = 1, ShortName = "FREMO/H0-RE", ScaleId = 1, TrackSystem = "Track", PreferredTheme = "Europe" },
            new ModuleEndProfile { Id = B96, Designation = "B96L", ScaleId = 1 },
            new Document { Id = SkpDocument, FileExtension = "skp", ContentType = "application/octet-stream", Content = [1, 2, 3] });
        await _factory.SeedAsync(
            new Module
            {
                Id = LineModule, FullName = "Tellby kurva", ScaleId = 1, StandardId = 1, Radius = 2000, Angle = 15, Length = 523.6, Width = 500,
                NumberOfThroughTracks = 1, NumberOfSections = 1, FremoNumber = 12, IsEndProfileSwitcher = true,
                ModuleOwnerships = [new ModuleOwnership { PersonId = OwnerId, OwnedShare = 1 }],
                ModuleExits =
                [
                    new ModuleExit { Label = "A", EndProfileId = B96, Direction = (int)ModuleExitDirection.Westwards },
                    new ModuleExit { Label = "B", EndProfileId = B96, Direction = (int)ModuleExitDirection.Eastwards },
                ],
            },
            new Module { Id = StationModule, FullName = "Tellby", ScaleId = 1, StandardId = 1, Length = 2000, SkpDrawingId = SkpDocument, ModuleOwnerships = [new ModuleOwnership { PersonId = OwnerId, OwnedShare = 1 }] },
            new Module { Id = ClubModule, FullName = "Klubbmodul", ScaleId = 1, StandardId = 1, Length = 1000, ModuleOwnerships = [new ModuleOwnership { GroupId = ClubId, OwnedShare = 1 }] },
            new Module { Id = OthersModule, FullName = "Annans", ScaleId = 1, StandardId = 1, Length = 1000, ModuleOwnerships = [new ModuleOwnership { PersonId = OtherId, OwnedShare = 1 }] },
            new Module { Id = NorwegianModule, FullName = "Norsk", ScaleId = 1, StandardId = 1, Length = 1000, ModuleOwnerships = [new ModuleOwnership { PersonId = NorwegianId, OwnedShare = 1 }] },
            new Module { Id = NorwegianClubModule, FullName = "Norsk klubb", ScaleId = 1, StandardId = 1, Length = 1000, ModuleOwnerships = [new ModuleOwnership { GroupId = NorwegianClubId, OwnedShare = 1 }] },
            new Module { Id = MembersModule, FullName = "Medlemmens", ScaleId = 2, StandardId = 1, Length = 1000, ModuleOwnerships = [new ModuleOwnership { PersonId = MemberId, OwnedShare = 1 }] });
        await _factory.SeedAsync(new Station { Id = 40, FullName = "Tellby", Signature = "Tby", PrimaryModuleId = StationModule });
        using var dbContext = _factory.CreateDbContext();
        var station = dbContext.Modules.Single(m => m.Id == StationModule);
        station.StationId = 40;
        await dbContext.SaveChangesAsync();
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task AnOwnerGetsTheirOwnModules()
    {
        var modules = await Service.ModulesAsync(Owner, null, null);

        CollectionAssert.AreEqual(new[] { StationModule, LineModule }, modules.Select(m => m.Id).ToArray(), "Ordered by name.");
        var line = modules.Single(m => m.Id == LineModule);
        Assert.AreEqual(("FREMO/H0-RE", "H0", 1, 2, false), (line.Standard, line.Scale, line.NumberOfThroughTracks, line.NumberOfExits, line.IsStation));
        var station = modules.Single(m => m.Id == StationModule);
        Assert.IsTrue(station.IsStation);
        Assert.IsTrue(station.HasSkpDrawing);
    }

    [TestMethod]
    public async Task OthersDontGetSomeonesModules()
    {
        Assert.IsEmpty(await Service.ModulesAsync(Other, OwnerId, null));
        Assert.IsEmpty(await Service.ModulesAsync(null, OwnerId, null));
    }

    [TestMethod]
    public async Task AGroupDataAdministratorGetsTheGroupsModules()
    {
        Assert.AreEqual(ClubModule, (await Service.ModulesAsync(DataAdministrator, null, ClubId)).Single().Id);
        Assert.IsEmpty(await Service.ModulesAsync(Other, null, ClubId));
    }

    [TestMethod]
    public async Task ACountryAdministratorGetsTheModulesInTheCountry()
    {
        Assert.HasCount(2, await Service.ModulesAsync(CountryAdministrator, OwnerId, null));
        Assert.IsEmpty(await Service.ModulesAsync(CountryAdministrator, NorwegianId, null));
        Assert.AreEqual(NorwegianModule, (await Service.ModulesAsync(GlobalAdministrator, NorwegianId, null)).Single().Id);
    }

    [TestMethod]
    public async Task ADataAdministratorChoosesThemselvesTheGroupAndItsMembersWithModules()
    {
        var owners = await Service.OwnersAsync(DataAdministrator, "Anna");

        CollectionAssert.AreEqual(
            new[] { (ModuleOwnerChoice.Person, DataAdministratorId), (ModuleOwnerChoice.Group, ClubId), (ModuleOwnerChoice.Person, MemberId) },
            Ids(owners), "Only administrators search.");
        foreach (var owner in owners.Skip(1))
            Assert.IsNotEmpty(await Service.ModulesAsync(DataAdministrator, owner.Kind == ModuleOwnerChoice.Person ? owner.Id : null, owner.Kind == ModuleOwnerChoice.Group ? owner.Id : null), owner.Name);
    }

    [TestMethod]
    public async Task AnOrdinaryMemberChoosesOnlyThemselves() =>
        CollectionAssert.AreEqual(new[] { (ModuleOwnerChoice.Person, MemberId) }, Ids(await Service.OwnersAsync(Principal(MemberId), "Anna", "se")));

    [TestMethod]
    public async Task ACountryAdministratorGetsAllOwnersInTheCountryWithoutASearch()
    {
        var owners = Ids(await Service.OwnersAsync(CountryAdministrator, null));

        CollectionAssert.AreEquivalent(
            new[] { (ModuleOwnerChoice.Person, AdministratorId), (ModuleOwnerChoice.Group, ClubId), (ModuleOwnerChoice.Person, OwnerId), (ModuleOwnerChoice.Person, OtherId), (ModuleOwnerChoice.Person, MemberId) },
            owners);
        CollectionAssert.AreEqual(new[] { (ModuleOwnerChoice.Person, AdministratorId) }, Ids(await Service.OwnersAsync(CountryAdministrator, null, "no")), "Another country gives no more rights.");
    }

    [TestMethod]
    public async Task AGlobalAdministratorGetsTheOwnersOfACountry()
    {
        CollectionAssert.AreEquivalent(
            new[] { (ModuleOwnerChoice.Person, AdministratorId), (ModuleOwnerChoice.Group, NorwegianClubId), (ModuleOwnerChoice.Person, NorwegianId) },
            Ids(await Service.OwnersAsync(GlobalAdministrator, null, "NO")));
        Assert.HasCount(1, await Service.OwnersAsync(GlobalAdministrator, null), "Not everyone in every country.");
    }

    [TestMethod]
    public async Task OwnersAndModulesAreLimitedToAScale()
    {
        CollectionAssert.AreEqual(
            new[] { (ModuleOwnerChoice.Person, DataAdministratorId), (ModuleOwnerChoice.Person, MemberId) },
            Ids(await Service.OwnersAsync(DataAdministrator, null, scale: "n")));
        Assert.HasCount(2, await Service.ModulesAsync(Owner, null, null, "h0"));
        Assert.IsEmpty(await Service.ModulesAsync(Owner, null, null, "N"));
    }

    private static (string, int)[] Ids(IEnumerable<ModuleOwnerChoice> owners) => [.. owners.Select(o => (o.Kind, o.Id))];

    [TestMethod]
    public async Task ADrawingIsDownloadedChangedAndUploadedAgain()
    {
        var documents = new DocumentService(_factory, new SystemTimeProvider(), new FakeLogger<DocumentService>());
        var file = new ModuleFileContent { Module = new DrawnModule { Id = Guid.NewGuid(), Name = "Drawn", Revision = 4 } };
        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, (await documents.SaveModuleDrawingAsync(Owner, LineModule, Write(file))).Status);

        var (status, json) = await Service.DrawingAsync(Owner, LineModule);

        Assert.AreEqual(ModuleApiStatus.Found, status);
        var downloaded = new ModuleImporter().Import(json!).Item;
        Assert.AreEqual(("Tellby kurva", 4, "Anna Ägare"), (downloaded.Module.Name, downloaded.Module.Revision, downloaded.Module.ModuleOwners));
        Assert.AreEqual(LineModule, downloaded.Module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId));
        downloaded.Module.Revision++;
        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, (await documents.SaveModuleDrawingAsync(Owner, LineModule, Write(downloaded))).Status);
        Assert.AreEqual(5, new ModuleImporter().Import((await Service.DrawingAsync(Owner, LineModule)).Json!).Item.Module.Revision);
    }

    [TestMethod]
    public async Task AModuleWithoutADrawingIsDownloadedDrawnAndUploaded()
    {
        await _factory.SeedAsync(new StationTrack { Id = 1, StationId = 40, Designation = "1", DisplayOrder = 1, MaxTrainLength = 2.5 });

        var (status, json) = await Service.DrawingAsync(Owner, StationModule);

        Assert.AreEqual(ModuleApiStatus.Found, status);
        var file = new ModuleImporter().Import(json!).Item;
        Assert.IsFalse(file.Module.HasDrawing);
        Assert.AreEqual(("Tellby", CatalogueIds.Standard(1), "Anna Ägare"), (file.Module.Name, file.Module.Standard!.Id, file.Module.ModuleOwners));
        Assert.AreEqual(StationModule, file.Module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId));
        Assert.AreEqual("1", file.Module.OperationLocation!.Tracks.Single().Designation);

        file.Module.Drawing = new() { TrackElements = [new StraightTrack { Start = new Pose(new Point(0, 0), Angle.Zero), Length = 2000 }] };
        file.Module.Revision++;
        var documents = new DocumentService(_factory, new SystemTimeProvider(), new FakeLogger<DocumentService>());
        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, (await documents.SaveModuleDrawingAsync(Owner, StationModule, Write(file))).Status);
        Assert.IsTrue((await Service.ModulesAsync(Owner, null, null)).Single(m => m.Id == StationModule).HasDrawing);
        Assert.IsTrue(new ModuleImporter().Import((await Service.DrawingAsync(Owner, StationModule)).Json!).Item.Module.HasDrawing);
    }

    [TestMethod]
    public async Task ADrawingIsGivenOnlyToThoseWhoMayEditTheModule()
    {
        Assert.AreEqual(ModuleApiStatus.NotAuthorised, (await Service.DrawingAsync(Other, LineModule)).Status);
        Assert.AreEqual(ModuleApiStatus.NotAuthorised, (await Service.DrawingAsync(null, LineModule)).Status);
        Assert.AreEqual(ModuleApiStatus.NotFound, (await Service.DrawingAsync(Owner, 99)).Status);
    }

    private static byte[] Write(ModuleFileContent file) => Encoding.UTF8.GetBytes(new ModuleExporter().Write(file, ExportOptions.Default));

    [TestMethod]
    public async Task ACountryAdministratorSearchesPersonsAndGroupsInTheCountry()
    {
        var owners = await Service.OwnersAsync(CountryAdministrator, "Anna");
        var groups = await Service.OwnersAsync(CountryAdministrator, "modulklubb");

        Assert.Contains((ModuleOwnerChoice.Person, OwnerId), owners.Select(o => (o.Kind, o.Id)));
        Assert.DoesNotContain((ModuleOwnerChoice.Person, NorwegianId), owners.Select(o => (o.Kind, o.Id)));
        Assert.Contains((ModuleOwnerChoice.Group, ClubId), groups.Select(o => (o.Kind, o.Id)));
        Assert.DoesNotContain((ModuleOwnerChoice.Group, NorwegianClubId), groups.Select(o => (o.Kind, o.Id)));
    }

    [TestMethod]
    public async Task AGlobalAdministratorSearchesEveryCountry()
    {
        var owners = await Service.OwnersAsync(GlobalAdministrator, "modulklubb");

        Assert.Contains((ModuleOwnerChoice.Group, NorwegianClubId), owners.Select(o => (o.Kind, o.Id)));
    }

    [TestMethod]
    public async Task TheAutoDrawParametersAreTheRegistrysData()
    {
        var (status, json) = await Service.AutoDrawParametersAsync(Owner, LineModule);

        Assert.AreEqual(ModuleApiStatus.Found, status);
        var parameters = JsonSerializer.Deserialize(json!, DrawingJsonContext.Default.AutoDrawParameters)!;
        Assert.AreEqual(("Tellby kurva", "FREMO/H0-RE", 12), (parameters.Name, parameters.Standard, parameters.Number));
        Assert.AreEqual((2000d, 15d, 500d), (parameters.Radius!.Value, parameters.Angle!.Value, parameters.Width!.Value));
        Assert.AreEqual((1, 1), (parameters.NumberOfThroughTracks!.Value, parameters.NumberOfSections!.Value));
        Assert.IsTrue(parameters.IsEndProfileSwitcher);
        Assert.AreEqual("Anna Ägare", parameters.ModuleOwners);
        Assert.HasCount(2, parameters.Exits);
        var (a, b) = (parameters.Exits[0], parameters.Exits[1]);
        Assert.AreEqual(("A", "B96L", CatalogueIds.EndProfile(B96)), (a.Label, a.EndProfile, a.EndProfileId!.Value));
        Assert.AreEqual("B", b.Label);
    }

    [TestMethod]
    public async Task AStationsPrimaryModuleIsItsOperationPlace()
    {
        var (_, json) = await Service.AutoDrawParametersAsync(Owner, StationModule);

        Assert.IsTrue(JsonSerializer.Deserialize(json!, DrawingJsonContext.Default.AutoDrawParameters)!.IsOperationPlace);
    }

    [TestMethod]
    public async Task OnlyThoseWhoMayEditAModuleGetItsData()
    {
        Assert.AreEqual(ModuleApiStatus.NotAuthorised, (await Service.AutoDrawParametersAsync(Other, LineModule)).Status);
        Assert.AreEqual(ModuleApiStatus.NotFound, (await Service.AutoDrawParametersAsync(Owner, 99)).Status);
        Assert.AreEqual(ModuleApiStatus.NotAuthorised, (await Service.SkpDrawingAsync(Other, StationModule)).Status);
    }

    [TestMethod]
    public async Task TheSkpDrawingIsGivenWithAFileName()
    {
        var (status, content, fileName) = await Service.SkpDrawingAsync(Owner, StationModule);

        Assert.AreEqual(ModuleApiStatus.Found, status);
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, content);
        Assert.AreEqual("Tellby.skp", fileName);
        Assert.AreEqual(ModuleApiStatus.NotFound, (await Service.SkpDrawingAsync(Owner, LineModule)).Status, "It has no SketchUp drawing.");
    }
}
