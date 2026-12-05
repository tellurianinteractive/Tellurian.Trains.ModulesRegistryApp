using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Logging.Testing;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Implementations;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Tellurian.Trains.Models.Drawings.Json;
using ExportOptions = Tellurian.Trains.Models.Layouts.ExportOptions;
using LocalityDrawing = Tellurian.Trains.Models.Drawings.LocalityDrawing;
using ExternalReferences = Tellurian.Trains.Models.Layouts.ExternalReferences;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// The locality drawing of a meeting venue: only a locality drawing file from Module Draw is accepted, only for a meeting venue and by those who may edit it. It is
/// given with the Registry's name, address and reference, only to users who see the locality.
/// </summary>
[TestClass]
public sealed class LocalityDrawingTests
{
    private const int Sweden = 1, Norway = 2;
    private const int MeetingVenue = 1, Storage = 2, ClubStorage = 3;
    private const int Club = 1;
    private SqliteDbContextFactory _factory = null!;

    private static ClaimsPrincipal Principal(int countryId = Sweden, params Claim[] role) => new(new ClaimsIdentity(
    [
        new Claim(AppClaimTypes.ObjectId, Guid.NewGuid().ToString()),
        new Claim(AppClaimTypes.UserId, "999"),
        new Claim(AppClaimTypes.PersonId, "999"),
        new Claim(AppClaimTypes.CountryId, countryId.ToString()),
        .. role,
    ], "Test"));

    private static ClaimsPrincipal CountryAdministrator => Principal(Sweden, new Claim(AppClaimTypes.CountryAdministrator, "true"));
    private static ClaimsPrincipal NorwegianAdministrator => Principal(Norway, new Claim(AppClaimTypes.CountryAdministrator, "true"));
    private static ClaimsPrincipal User => Principal();

    private static byte[] LocalityDrawingFile(string name = "Drawn name", int revision = 0, int? registryLocalityId = null)
    {
        var drawing = LocalityDrawing.Rectangle(name, 30000, 20000);
        drawing.Revision = revision;
        if (registryLocalityId is int id) drawing.ExternalReferences = ExternalReferences.WithModuleRegistryId(null, ExternalReferences.LocalityId, id);
        return Encoding.UTF8.GetBytes(new LocalityDrawingExporter().Write(drawing, ExportOptions.Default));
    }

    [TestMethod]
    public async Task ThroughTheApiAnAdministratorSavesTheDrawingOfAMeetingVenue()
    {
        var result = await Documents.SaveLocalityDrawingAsync(CountryAdministrator, MeetingVenue, LocalityDrawingFile(revision: 1, registryLocalityId: MeetingVenue));

        Assert.AreEqual(new LocalityDrawingUpload(LocalityDrawingUploadStatus.Saved), result);
        Assert.IsNotNull((await _factory.FindAsync<Locality>(MeetingVenue))!.DrawingId);
    }

    [TestMethod]
    public async Task ThroughTheApiOthersMayNotSaveADrawing()
    {
        foreach (var principal in new[] { User, NorwegianAdministrator })
            Assert.AreEqual(LocalityDrawingUploadStatus.NotAuthorised, (await Documents.SaveLocalityDrawingAsync(principal, MeetingVenue, LocalityDrawingFile())).Status);
        Assert.IsNull((await _factory.FindAsync<Locality>(MeetingVenue))!.DrawingId);
    }

    [TestMethod]
    public async Task ThroughTheApiOnlyAMeetingVenueIsFound()
    {
        Assert.AreEqual(LocalityDrawingUploadStatus.NotFound, (await Documents.SaveLocalityDrawingAsync(CountryAdministrator, Storage, LocalityDrawingFile())).Status);
        Assert.AreEqual(LocalityDrawingUploadStatus.NotFound, (await Documents.SaveLocalityDrawingAsync(CountryAdministrator, 99, LocalityDrawingFile())).Status);
    }

    [TestMethod]
    public async Task ThroughTheApiOnlyALocalityDrawingOfTheLocalityIsSaved()
    {
        Assert.AreEqual(new LocalityDrawingUpload(LocalityDrawingUploadStatus.Invalid, "NotALocalityDrawing"), await Documents.SaveLocalityDrawingAsync(CountryAdministrator, MeetingVenue, Encoding.UTF8.GetBytes("{}")));
        Assert.AreEqual(new LocalityDrawingUpload(LocalityDrawingUploadStatus.Invalid, "LocalityDrawingOfAnotherLocality"), await Documents.SaveLocalityDrawingAsync(CountryAdministrator, MeetingVenue, LocalityDrawingFile(registryLocalityId: Storage)));
    }

    [TestMethod]
    public async Task ThroughTheApiAnOlderRevisionIsAConflictButTheSameContentIsNot()
    {
        var stored = LocalityDrawingFile(revision: 3);
        await Documents.SaveLocalityDrawingAsync(CountryAdministrator, MeetingVenue, stored);

        Assert.AreEqual(new LocalityDrawingUpload(LocalityDrawingUploadStatus.Conflict, "LocalityDrawingIsOlder"), await Documents.SaveLocalityDrawingAsync(CountryAdministrator, MeetingVenue, LocalityDrawingFile(revision: 3)));
        Assert.AreEqual(LocalityDrawingUploadStatus.Saved, (await Documents.SaveLocalityDrawingAsync(CountryAdministrator, MeetingVenue, stored)).Status);
        Assert.AreEqual(LocalityDrawingUploadStatus.Saved, (await Documents.SaveLocalityDrawingAsync(CountryAdministrator, MeetingVenue, LocalityDrawingFile(revision: 4))).Status);
    }

    private DocumentService Documents => new(_factory, new SystemTimeProvider(), new FakeLogger<DocumentService>());
    private LocalityService Localities => new(_factory);

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(
            new Country { Id = Sweden, EnglishName = "Sweden", DomainSuffix = "se", Languages = "sv" },
            new Country { Id = Norway, EnglishName = "Norway", DomainSuffix = "no", Languages = "nb" });
        await _factory.SeedAsync(new Group { Id = Club, CountryId = Sweden, FullName = "Club", ShortName = "C", Category = "Club", CityName = "City" });
        await _factory.SeedAsync(
            new Locality { Id = MeetingVenue, CountryId = Sweden, Name = "Sporthallen", StreetAddress = "Storgatan 1", PostalCode = "331 30", PostalName = "Värnamo", IsMeetingVenue = true },
            new Locality { Id = Storage, CountryId = Sweden, Name = "Garage", PostalName = "Jönköping", IsModuleStorage = true },
            new Locality { Id = ClubStorage, CountryId = Sweden, Name = "Club store", PostalName = "Jönköping", IsModuleStorage = true, UsedByGroupId = Club });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public void ALocalityDrawingFileIsAccepted()
    {
        Assert.IsNull(LocalityDrawings.ErrorKey(LocalityDrawingFile()));
        Assert.IsNull(LocalityDrawings.ErrorKey([.. Encoding.UTF8.Preamble, .. LocalityDrawingFile()]));
    }

    [TestMethod]
    public void OtherFilesAreNotLocalityDrawings()
    {
        Assert.AreEqual("NotALocalityDrawing", LocalityDrawings.ErrorKey(Encoding.UTF8.GetBytes("not json")));
        Assert.AreEqual("NotALocalityDrawing", LocalityDrawings.ErrorKey(Encoding.UTF8.GetBytes("""{ "name": "Hall" }""")));
        Assert.AreEqual("NotALocalityDrawing", LocalityDrawings.ErrorKey([0x50, 0x4B, 0x03, 0x04]));
    }

    [TestMethod]
    public async Task TheRegistrysDataIsWrittenIntoTheFile()
    {
        var locality = (await _factory.FindAsync<Locality>(MeetingVenue))!;

        var written = LocalityDrawings.WithRegistryData(LocalityDrawingFile(), locality);

        var drawing = new LocalityDrawingImporter().Import(Encoding.UTF8.GetString(written)).Item;
        Assert.AreEqual("Sporthallen", drawing.Name);
        Assert.AreEqual("Storgatan 1, 331 30 Värnamo", drawing.Address);
        Assert.AreEqual(MeetingVenue, drawing.ExternalReferences![LocalityDrawings.ExternalReferenceKey].GetProperty("localityId").GetInt32());
        Assert.AreEqual(4, drawing.WallCount);
    }

    [TestMethod]
    public void AFileThatCantBeReadIsGivenAsStored()
    {
        byte[] content = [1, 2, 3];
        CollectionAssert.AreEqual(content, LocalityDrawings.WithRegistryData(content, new Locality { Id = 1, Name = "Hall", PostalName = "City" }));
    }

    [TestMethod]
    public async Task AnAdministratorUploadsTheDrawingOfAMeetingVenue()
    {
        var (count, _, document) = await Documents.SaveAsync(CountryAdministrator, new FakeFile(LocalityDrawingFile()), new Locality { Id = MeetingVenue }, LocalityDrawings.FileExtension, 100_000);

        Assert.AreEqual(1, Math.Sign(count));
        Assert.AreEqual(LocalityDrawings.ContentType, document!.ContentType);
        Assert.AreEqual(document.Id, (await _factory.FindAsync<Locality>(MeetingVenue))!.DrawingId);
        Assert.AreEqual("Sporthallen.locality", await Documents.GetDocumentName(document.Id));
    }

    [TestMethod]
    public async Task ADrawingStartedFromAnotherLocalityIsUploadedNamingThisOne()
    {
        var (count, _, document) = await Documents.SaveAsync(CountryAdministrator, new FakeFile(LocalityDrawingFile(registryLocalityId: Storage)), new Locality { Id = MeetingVenue }, LocalityDrawings.FileExtension, 100_000);

        Assert.AreEqual(1, Math.Sign(count));
        Assert.AreEqual(MeetingVenue, LocalityDrawings.NamedLocalityId((await _factory.FindAsync<Document>(document!.Id))!.Content));
    }

    [TestMethod]
    public async Task OnlyALocalityDrawingFileIsUploaded()
    {
        var (count, message, _) = await Documents.SaveAsync(CountryAdministrator, new FakeFile(Encoding.UTF8.GetBytes("{}")), new Locality { Id = MeetingVenue }, LocalityDrawings.FileExtension, 100_000);

        Assert.AreEqual(0, count);
        Assert.AreEqual("NotALocalityDrawing", message);
        Assert.IsNull((await _factory.FindAsync<Locality>(MeetingVenue))!.DrawingId);
    }

    [TestMethod]
    public async Task OnlyAMeetingVenueHasALocalityDrawing()
    {
        var (count, _, _) = await Documents.SaveAsync(CountryAdministrator, new FakeFile(LocalityDrawingFile()), new Locality { Id = Storage }, LocalityDrawings.FileExtension, 100_000);

        Assert.AreEqual(0, count);
    }

    [TestMethod]
    public async Task OnlyThoseWhoMayEditTheLocalityUpload()
    {
        Assert.AreEqual(0, (await Documents.SaveAsync(User, new FakeFile(LocalityDrawingFile()), new Locality { Id = MeetingVenue }, LocalityDrawings.FileExtension, 100_000)).Count);
        Assert.AreEqual(0, (await Documents.SaveAsync(NorwegianAdministrator, new FakeFile(LocalityDrawingFile()), new Locality { Id = MeetingVenue }, LocalityDrawings.FileExtension, 100_000)).Count);
    }

    [TestMethod]
    public async Task EveryoneSeesTheDrawingOfAMeetingVenueWithTheRegistrysData()
    {
        await Documents.SaveAsync(CountryAdministrator, new FakeFile(LocalityDrawingFile()), new Locality { Id = MeetingVenue }, LocalityDrawings.FileExtension, 100_000);

        var drawing = await Localities.FindLocalityDrawingAsync(User, MeetingVenue);
        var documentId = (await _factory.FindAsync<Locality>(MeetingVenue))!.DrawingId!.Value;
        var download = await Localities.FindLocalityDrawingByDocumentIdAsync(User, documentId);

        Assert.IsNotNull(drawing);
        StringAssert.Contains(Encoding.UTF8.GetString(drawing.Value.Content), "Sporthallen");
        Assert.IsTrue(download.IsLocalityDrawing);
        CollectionAssert.AreEqual(drawing.Value.Content, download.Content);
    }

    [TestMethod]
    public async Task ADrawingOfAGroupsLocalityIsOnlyForThoseWhoSeeIt()
    {
        await _factory.SeedAsync(new Document { Id = 1, FileExtension = LocalityDrawings.FileExtension, ContentType = LocalityDrawings.ContentType, Content = LocalityDrawingFile() });
        await using (var dbContext = _factory.CreateDbContext())
        {
            (await dbContext.Localities.FindAsync(ClubStorage))!.DrawingId = 1;
            await dbContext.SaveChangesAsync();
        }

        var download = await Localities.FindLocalityDrawingByDocumentIdAsync(User, 1);

        Assert.IsTrue(download.IsLocalityDrawing);
        Assert.IsNull(download.Content);
        Assert.IsNull(await Localities.FindLocalityDrawingAsync(User, ClubStorage));
        Assert.IsNotNull(await Localities.FindLocalityDrawingAsync(CountryAdministrator, ClubStorage));
    }

    [TestMethod]
    public async Task OtherDocumentsAreNotLocalityDrawings()
    {
        await _factory.SeedAsync(new Document { Id = 7, FileExtension = "pdf", ContentType = "application/pdf", Content = [1] });

        Assert.IsFalse((await Localities.FindLocalityDrawingByDocumentIdAsync(User, 7)).IsLocalityDrawing);
    }

    private sealed class FakeFile(byte[] content) : IBrowserFile
    {
        public string Name => "Sporthallen.locality.json";
        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;
        public long Size => content.Length;
        public string ContentType => "application/json";
        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) => new MemoryStream(content);
    }
}