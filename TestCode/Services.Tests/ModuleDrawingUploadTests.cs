using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Testing;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Implementations;
using System.Security.Claims;
using System.Text;
using Module = ModulesRegistry.Data.Module;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// A module's drawing from Module Draw through the public API (decided 2026-12-05): every module drawing can be uploaded, whatever end
/// profiles it has, by those who may edit the module, and only when it isn't older than the stored one. The module's exits in the
/// Registry are left as they are: a module's exits are those of its drawing.
/// </summary>
[TestClass]
public sealed class ModuleDrawingUploadTests
{
    private const int Sweden = 1;
    private const int OwnerId = 10, OtherId = 11;
    private const int ModuleId = 1, OtherModuleId = 2;
    private const int OtherProfile = 2;
    private const int ExitId = 21;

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

    private DocumentService Documents => new(_factory, new SystemTimeProvider(), new FakeLogger<DocumentService>());

    /// <summary>
    /// The example module file from Module Draw's schemas/examples: exits W and E on the FREMO-H0-B96 end profile it embeds, which
    /// the Registry doesn't have.
    /// </summary>
    private static string Example => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Test data", "straight-1200.module.json"));

    private static byte[] ModuleFile(int revision = 0, string name = "Straight 1200")
    {
        const string first = "\"revision\": 0,";
        var json = Example.Replace("\"Straight 1200\"", $"\"{name}\"");
        var at = json.IndexOf(first, StringComparison.Ordinal);
        return Encoding.UTF8.GetBytes(json[..at] + $"\"revision\": {revision}," + json[(at + first.Length)..]);
    }

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(new Country { Id = Sweden, EnglishName = "Sweden", DomainSuffix = "se", Languages = "sv" });
        await _factory.SeedAsync(
            new Person { Id = OwnerId, CountryId = Sweden, FirstName = "Anna", LastName = "Ägare", CityName = "Växjö" },
            new Person { Id = OtherId, CountryId = Sweden, FirstName = "Bo", LastName = "Annan", CityName = "Växjö" });
        await _factory.SeedAsync(new Scale { Id = 1, ShortName = "H0", Denominator = 87 });
        await _factory.SeedAsync(new ModuleStandard { Id = 1, ShortName = "FREMO/H0-RE", ScaleId = 1, TrackSystem = "Track", PreferredTheme = "Europe" });
        await _factory.SeedAsync(new ModuleEndProfile { Id = OtherProfile, Designation = "F96L", ScaleId = 1 });
        await _factory.SeedAsync(
            new Module { Id = ModuleId, FullName = "Tellby", ScaleId = 1, StandardId = 1, ModuleOwnerships = [new ModuleOwnership { PersonId = OwnerId, OwnedShare = 1 }] },
            new Module { Id = OtherModuleId, FullName = "Other", ScaleId = 1, StandardId = 1, ModuleOwnerships = [new ModuleOwnership { PersonId = OtherId, OwnedShare = 1 }] });
        await _factory.SeedAsync(new ModuleExit { Id = ExitId, ModuleId = ModuleId, Label = "Old", EndProfileId = OtherProfile });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    // As a station built as several modules: an end joining the next module without an end profile (Models 1.3.0).
    [TestMethod]
    public async Task ADrawingWithAnExitWithoutEndProfileIsSaved()
    {
        var file = System.Text.Json.Nodes.JsonNode.Parse(ModuleFile())!;
        var exits = file["content"]!["module"]!["drawing"]!["exits"]!.AsArray();
        Assert.IsTrue(exits[1]!.AsObject().Remove("endProfile"));

        var result = await Documents.SaveModuleDrawingAsync(Owner, ModuleId, Encoding.UTF8.GetBytes(file.ToJsonString()));

        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, result.Status, result.MessageKey);
    }

    [TestMethod]
    public async Task ADrawingWithEndProfilesTheRegistryLacksIsSaved()
    {
        var result = await Documents.SaveModuleDrawingAsync(Owner, ModuleId, ModuleFile());

        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, result.Status, result.MessageKey);
        var module = (await _factory.FindAsync<Module>(ModuleId))!;
        Assert.IsNotNull(module.ModuleDrawingId);
        Assert.AreEqual(1200, module.Length, "The module takes the drawing's measures.");
    }

    [TestMethod]
    public async Task TheExitsInTheRegistryAreLeftAsTheyAre()
    {
        await Documents.SaveModuleDrawingAsync(Owner, ModuleId, ModuleFile());

        using var dbContext = _factory.CreateDbContext();
        var exit = await dbContext.ModuleExits.AsNoTracking().SingleAsync(e => e.ModuleId == ModuleId);
        Assert.AreEqual((ExitId, "Old", OtherProfile), (exit.Id, exit.Label, exit.EndProfileId));
    }

    [TestMethod]
    public async Task AnOlderDrawingIsAConflict()
    {
        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, (await Documents.SaveModuleDrawingAsync(Owner, ModuleId, ModuleFile(revision: 2))).Status);

        var same = await Documents.SaveModuleDrawingAsync(Owner, ModuleId, ModuleFile(revision: 2));
        var older = await Documents.SaveModuleDrawingAsync(Owner, ModuleId, ModuleFile(revision: 2, name: "Changed"));
        var newer = await Documents.SaveModuleDrawingAsync(Owner, ModuleId, ModuleFile(revision: 3, name: "Changed"));

        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, same.Status, "The same content again is fine.");
        Assert.AreEqual((ModuleDrawingUploadStatus.Conflict, "ModuleDrawingIsOlder"), (older.Status, older.MessageKey));
        Assert.AreEqual(ModuleDrawingUploadStatus.Saved, newer.Status);
    }

    [TestMethod]
    public async Task TheApiRefusesADrawingOfAnotherModule()
    {
        var file = Encoding.UTF8.GetString(ModuleFile()).Replace("\"name\": \"Straight 1200\",", $"\"name\": \"Straight 1200\", \"externalReferences\": {{ \"moduleRegistry\": {{ \"moduleId\": {OtherModuleId} }} }},");

        var result = await Documents.SaveModuleDrawingAsync(Owner, ModuleId, Encoding.UTF8.GetBytes(file));

        Assert.AreEqual((ModuleDrawingUploadStatus.Invalid, "ModuleDrawingOfAnotherModule"), (result.Status, result.MessageKey));
    }

    [TestMethod]
    public async Task OnlyAModuleFileIsSaved()
    {
        var result = await Documents.SaveModuleDrawingAsync(Owner, ModuleId, Encoding.UTF8.GetBytes("{}"));

        Assert.AreEqual((ModuleDrawingUploadStatus.Invalid, "NotAModuleDrawing"), (result.Status, result.MessageKey));
    }

    [TestMethod]
    public async Task OnlyThoseWhoMayEditTheModuleUploadThroughTheApi()
    {
        Assert.AreEqual(ModuleDrawingUploadStatus.NotAuthorised, (await Documents.SaveModuleDrawingAsync(Other, ModuleId, ModuleFile())).Status);
        Assert.AreEqual(ModuleDrawingUploadStatus.NotFound, (await Documents.SaveModuleDrawingAsync(Owner, 99, ModuleFile())).Status);
        Assert.AreEqual(ModuleDrawingUploadStatus.TooLarge, (await Documents.SaveModuleDrawingAsync(Owner, ModuleId, new byte[DocumentService.MaxModuleDrawingSize + 1])).Status);
        Assert.IsNull((await _factory.FindAsync<Module>(ModuleId))!.ModuleDrawingId);
    }
}
