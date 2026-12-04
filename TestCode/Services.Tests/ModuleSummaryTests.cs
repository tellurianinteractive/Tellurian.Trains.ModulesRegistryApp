using ModulesRegistry.Data;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// Modules for other systems (the MCP server): the filters, the countries of the owners, every module shown whatever its visibility,
/// and never the owners.
/// </summary>
[TestClass]
public sealed class ModuleSummaryTests
{
    private const int Sweden = 1, Germany = 2;
    private const int H0 = 1, N = 2;
    private const int Anna = 1, Hans = 2, Club = 1;
    private const int Curve = 1, Station = 2, Straight = 3, Shared = 4;
    private SqliteDbContextFactory _factory = null!;

    private ModuleSummaryService Service => new(_factory);

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(
            new Country { Id = Sweden, EnglishName = "Sweden", IsoCode = "se", DomainSuffix = "se", Languages = "sv" },
            new Country { Id = Germany, EnglishName = "Germany", IsoCode = "de", DomainSuffix = "de", Languages = "de" });
        await _factory.SeedAsync(new Region { Id = 1, CountryId = Sweden, LocalName = "Väster", EnglishName = "West", ForeColor = "#FFFFFF", BackColor = "#009933" });
        await _factory.SeedAsync(new Scale { Id = H0, ShortName = "H0", Denominator = 87 }, new Scale { Id = N, ShortName = "N", Denominator = 160 });
        await _factory.SeedAsync(
            new ModuleStandard { Id = H0, ShortName = "FREMO/H0-RE", ScaleId = H0, TrackSystem = "Track", PreferredTheme = "Europe" },
            new ModuleStandard { Id = N, ShortName = "FREMO/N-RE", ScaleId = N, TrackSystem = "Track", PreferredTheme = "Europe" });
        await _factory.SeedAsync(new ModuleEndProfile { Id = 1, ScaleId = N, Designation = "N-RE" });
        await _factory.SeedAsync(
            new Person { Id = Anna, FirstName = "Anna", LastName = "Berg", CityName = "Kungälv", CountryId = Sweden },
            new Person { Id = Hans, FirstName = "Hans", LastName = "Müller", CityName = "Fulda", CountryId = Germany });
        await _factory.SeedAsync(new Group { Id = Club, CountryId = Germany, FullName = "Club", ShortName = "C", Category = "Club" });
        await _factory.SeedAsync(
            new Module { Id = Curve, FullName = "Curve", ScaleId = N, StandardId = N, Angle = 30, Radius = 1000, Straight = 100, NumberOfThroughTracks = 1, RepresentsFromYear = 1950, RepresentsUptoYear = 1970, ObjectVisibilityId = (int)ObjectVisibility.Private },
            new Module { Id = Station, FullName = "Ytterby", ConfigurationLabel = "Part A", ScaleId = N, StandardId = N, Straight = 1500, NumberOfThroughTracks = 1, ObjectVisibilityId = (int)ObjectVisibility.GroupMembers },
            new Module { Id = Straight, FullName = "Straight", ScaleId = H0, StandardId = H0, Straight = 500, NumberOfThroughTracks = 2, ObjectVisibilityId = (int)ObjectVisibility.Public },
            new Module { Id = Shared, FullName = "Bridge", ScaleId = N, StandardId = N, Straight = 600, NumberOfThroughTracks = 2, ObjectVisibilityId = (int)ObjectVisibility.Users });
        await _factory.SeedAsync(new Station { Id = 1, FullName = "Ytterby", Signature = "Yb", RegionId = 1, PrimaryModuleId = Station });
        using (var dbContext = _factory.CreateDbContext())
        {
            var station = await dbContext.Modules.FindAsync(Station);
            station!.StationId = 1;
            await dbContext.SaveChangesAsync();
        }
        await _factory.SeedAsync(
            new ModuleExit { Id = 1, ModuleId = Curve, EndProfileId = 1, Label = "A" },
            new ModuleExit { Id = 2, ModuleId = Curve, EndProfileId = 1, Label = "B" });
        await _factory.SeedAsync(
            new ModuleOwnership { Id = 1, ModuleId = Curve, PersonId = Anna, OwnedShare = 1.0 },
            new ModuleOwnership { Id = 2, ModuleId = Station, PersonId = Anna, OwnedShare = 1.0 },
            new ModuleOwnership { Id = 3, ModuleId = Straight, PersonId = Hans, OwnedShare = 1.0 },
            new ModuleOwnership { Id = 4, ModuleId = Shared, PersonId = Anna, OwnedShare = 0.5 },
            new ModuleOwnership { Id = 5, ModuleId = Shared, GroupId = Club, OwnedShare = 0.5 });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task EveryModuleIsShownWhateverItsVisibility()
    {
        var result = await Service.SearchModulesAsync();

        Assert.AreEqual(4, result.Total);
        // Ordered by scale, H0 before N, then by name.
        CollectionAssert.AreEqual(new[] { "Straight", "Bridge", "Curve", "Ytterby" }, result.Modules.Select(m => m.Name).ToArray());
    }

    [TestMethod]
    public async Task CountryAndScaleFindTheModulesOfOwnersInTheCountry()
    {
        var result = await Service.SearchModulesAsync(country: "SE", scale: "n");

        CollectionAssert.AreEqual(new[] { Shared, Curve, Station }, result.Modules.Select(m => m.Id).ToArray());
        CollectionAssert.AreEqual(new[] { "DE", "SE" }, result.Modules[0].Countries.ToArray(), "Both owners' countries.");
    }

    [TestMethod]
    public async Task QueryFindsTheModuleByItsStation()
    {
        var module = (await Service.SearchModulesAsync(query: "yb")).Modules.Single();

        Assert.AreEqual("Part A", module.Configuration);
        Assert.AreEqual(new ModuleStationReference(1, "Ytterby", "Yb", true), module.Station);
    }

    [TestMethod]
    public async Task FiltersByStationTracksStandardAndYear()
    {
        CollectionAssert.AreEqual(new[] { Station }, (await Service.SearchModulesAsync(hasStation: true)).Modules.Select(m => m.Id).ToArray());
        CollectionAssert.AreEqual(new[] { Straight, Shared }, (await Service.SearchModulesAsync(throughTracks: 2)).Modules.Select(m => m.Id).ToArray());
        CollectionAssert.AreEqual(new[] { Straight }, (await Service.SearchModulesAsync(standard: "h0-re")).Modules.Select(m => m.Id).ToArray());
        // A module without years represents every year.
        CollectionAssert.AreEqual(new[] { Straight, Shared, Station }, (await Service.SearchModulesAsync(year: 1980)).Modules.Select(m => m.Id).ToArray());
    }

    [TestMethod]
    public async Task ModuleHasItsGeometryAndExits()
    {
        var curve = (await Service.SearchModulesAsync(query: "curve")).Modules.Single();

        Assert.AreEqual(624, curve.Length, "The curve, π·30·1000/180 rounded, and 100 straight.");
        Assert.AreEqual("Europe", curve.Theme);
        CollectionAssert.AreEqual(new[] { new ModuleExitSummary("A", "N-RE"), new ModuleExitSummary("B", "N-RE") }, curve.Exits.ToArray());
    }

    [TestMethod]
    public async Task LimitKeepsTheTotal()
    {
        var result = await Service.SearchModulesAsync(limit: 1);

        Assert.AreEqual(4, result.Total);
        Assert.HasCount(1, result.Modules);
    }

    [TestMethod]
    public void ModuleSummaryHasNoOwners()
    {
        var properties = typeof(ModuleSummary).GetProperties().Select(p => p.Name).ToArray();

        Assert.IsFalse(properties.Any(p => p.Contains("Owner") || p.Contains("Person") || p.Contains("Note") || p.Contains("Fremo")), string.Join(", ", properties));
    }
}