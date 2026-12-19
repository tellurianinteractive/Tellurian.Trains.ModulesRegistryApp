using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Diagnostics;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// Cargo types added by users (the MCP server): any signed-in user may add one; refused for an existing cargo type with the same name
/// in a language or similar names in every language, a missing or too long name, or a missing or unknown NHM code; both outcomes logged.
/// </summary>
[TestClass]
public sealed class CargoTypeAdditionTests
{
    private const int UserId = 7;
    private const int Toys = 95030000, Wood = 44000000;
    private SqliteDbContextFactory _factory = null!;
    private MemoryCache _cache = null!;
    private FakeLogger<CargoTypeAdditionService> _logger = null!;

    private CargoTypeAdditionService Service => new(_factory, _cache, _logger);

    private static ClaimsPrincipal User => new(new ClaimsIdentity([new Claim(AppClaimTypes.ObjectId, Guid.NewGuid().ToString()), new Claim(AppClaimTypes.UserId, UserId.ToString())], "ApiKey"));

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        _factory.CurrentUser.UserId = UserId;
        _cache = new MemoryCache(new MemoryCacheOptions());
        _logger = new FakeLogger<CargoTypeAdditionService>();
        await _factory.SeedAsync(
            new NHM { Id = Wood, Code = "44000000", LevelDigits = 2, DA = "Træ", DE = "Holz", EN = "Wood", NL = "Hout", PL = "Drewno", SV = "Trä" },
            new NHM { Id = Toys, Code = "95030000", LevelDigits = 4, DA = "Legetøj", DE = "Spielzeug", EN = "Toys", NL = "Speelgoed", PL = "Zabawki", SV = "Leksaker" });
        await _factory.SeedAsync(
            new Cargo { Id = 1, NhmCode = 44030000, EN = "Timber", DE = "Rundholz", DA = "Tømmer", SV = "Timmer", NB = "Tømmer", NL = "Rondhout", PL = "Drewno okrągłe", FR = "Bois rond", IT = "Legname tondo" },
            new Cargo { Id = 2, NhmCode = 44070000, EN = "Sawn wood", DE = "Schnittholz", DA = "Savet træ", SV = "Sågat virke", NB = "Skåret trelast", NL = "Gezaagd hout", PL = "Tarcica", FR = "Bois scié", IT = "Legname segato" });
    }

    [TestCleanup]
    public void Cleanup()
    {
        _cache.Dispose();
        _factory.Dispose();
    }

    [TestMethod]
    public async Task AddsACargoTypeForASignedInUserAndLogsIt()
    {
        var result = await Service.AddAsync(User, ToysProposal());

        Assert.IsTrue(result.IsAdded, string.Join("; ", result.Problems.Select(p => p.Message)));
        using var dbContext = _factory.CreateDbContext();
        var added = await dbContext.Cargos.SingleAsync(c => c.Id == result.CargoTypeId);
        Assert.AreEqual(Toys, added.NhmCode);
        Assert.AreEqual("Leksaker", added.SV);
        Assert.AreEqual("Giocattoli", added.IT);
        Assert.AreEqual(UserId, (await dbContext.ChangeLogs.SingleAsync(c => c.EntityType == nameof(Cargo) && c.EntityId == added.Id)).UserId, "In the change log.");
        var record = _logger.Collector.LatestRecord;
        Assert.AreEqual(CargoLog.CargoTypeAddedEventId, record.Id.Id);
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains("Toys", record.Message);
    }

    [TestMethod]
    public async Task NamesAreCorrectedBeforeTheyAreSaved()
    {
        var result = await Service.AddAsync(User, ToysProposal(sv: "  LEKSAKER "));

        using var dbContext = _factory.CreateDbContext();
        Assert.AreEqual("Leksaker", (await dbContext.Cargos.SingleAsync(c => c.Id == result.CargoTypeId)).SV);
    }

    [TestMethod]
    public async Task OnlySignedInUsersMayAdd()
    {
        var result = await Service.AddAsync(new ClaimsPrincipal(new ClaimsIdentity()), ToysProposal());

        Assert.IsFalse(result.IsAdded);
        Assert.AreEqual("NotSignedIn", result.Problems.Single().Code);
        using var dbContext = _factory.CreateDbContext();
        Assert.AreEqual(2, await dbContext.Cargos.CountAsync());
    }

    [TestMethod]
    [DataRow("Sågat virke", DisplayName = "Same name")]
    [DataRow("sågat VIRKE", DisplayName = "Same name in other case")]
    [DataRow("Sagat virke", DisplayName = "Same name without accents")]
    [DataRow("Sågade virke", DisplayName = "Nearly the same")]
    [DataRow("Sågat virke och plank", DisplayName = "All words of the existing name")]
    [DataRow("Virke", DisplayName = "A word of the existing name")]
    [DataRow("Virken", DisplayName = "Begins with a word of the existing name")]
    public void ANameIsSimilar(string swedishName) => Assert.IsTrue(CargoTypeAdditionService.IsSimilar(swedishName, "Sågat virke"));

    [TestMethod]
    public async Task SimilarNamesInEveryLanguageAreRefused()
    {
        var result = await Service.AddAsync(User, SawnWoodProposal());

        Assert.IsFalse(result.IsAdded);
        var problem = result.Problems.Single();
        Assert.AreEqual("SimilarCargoTypeExists", problem.Code);
        Assert.IsNull(problem.Language);
        Assert.AreEqual(2, result.SimilarCargoTypes.Single().Id);
        Assert.AreEqual(CargoLog.CargoTypeRefusedEventId, _logger.Collector.LatestRecord.Id.Id);
        Assert.AreEqual(LogLevel.Warning, _logger.Collector.LatestRecord.Level);
    }

    [TestMethod]
    public async Task ASimilarNameInSomeLanguagesIsAdded()
    {
        var result = await Service.AddAsync(User, ToysProposal(sv: "Sågat virke och plank"));

        Assert.IsTrue(result.IsAdded, string.Join("; ", result.Problems.Select(p => p.Message)));
    }

    [TestMethod]
    public async Task TheSameNameInALanguageIsRefused()
    {
        var result = await Service.AddAsync(User, ToysProposal(sv: "sagat VIRKE"));

        Assert.IsFalse(result.IsAdded);
        var problem = result.Problems.Single();
        Assert.AreEqual("SameNameExists", problem.Code);
        Assert.AreEqual("sv", problem.Language);
        Assert.Contains("Sawn wood", problem.Message);
    }

    [TestMethod]
    [DataRow("Leksaker")]
    [DataRow("Kol")]
    [DataRow("Trämöbler")]
    public async Task ADifferentNameIsNotSimilar(string swedishName)
    {
        var check = await Service.CheckNameAsync(swedishName, "sv");

        Assert.IsTrue(check.MayBeAdded, string.Join("; ", check.Problems.Select(p => p.Message)));
        Assert.IsEmpty(check.SimilarCargoTypes);
    }

    [TestMethod]
    [DataRow("Sylt", "Salt", DisplayName = "Short names differing in one letter")]
    [DataRow("Malt", "Salt", DisplayName = "Short names differing in one letter, again")]
    [DataRow("Kol", "Koks", DisplayName = "Short names differing in two letters")]
    public void ShortNamesDifferingInALetterAreNotSimilar(string first, string second)
    {
        Assert.IsFalse(CargoTypeAdditionService.IsSimilar(first, second));
        Assert.IsFalse(CargoTypeAdditionService.IsSimilar(second, first));
    }

    [TestMethod]
    [DataRow("Salt", "SALT", DisplayName = "Same short name")]
    [DataRow("Kohle", "Kohl", DisplayName = "Short name beginning the other")]
    [DataRow("Kolja", "Kolje", DisplayName = "Typing error in a five-letter name")]
    public void SimilarShortNamesAreSimilar(string first, string second) =>
        Assert.IsTrue(CargoTypeAdditionService.IsSimilar(first, second));

    [TestMethod]
    public async Task ACheckOfTheSameNameIsRefused()
    {
        var check = await Service.CheckNameAsync("TIMMER", "sv");

        Assert.IsFalse(check.MayBeAdded);
        Assert.AreEqual("SameNameExists", check.Problems.Single().Code);
    }

    [TestMethod]
    public async Task ACheckFindsSimilarCargoTypesAndGivesTheLimits()
    {
        var check = await Service.CheckNameAsync("Timmerstockar", "sv");

        Assert.IsTrue(check.MayBeAdded, "Whether it is the same goods is decided by all names.");
        Assert.AreEqual(1, check.SimilarCargoTypes.Single().Id);
        Assert.AreEqual("Timber", check.SimilarCargoTypes.Single().EnglishName);
        Assert.AreEqual(39, check.MaxLengths.Single(m => m.Language == "sv").MaxLength);
        Assert.IsEmpty(_logger.Collector.GetSnapshot(), "A check isn't logged.");
    }

    [TestMethod]
    public async Task ACheckOfAnUnknownLanguageIsRefused()
    {
        var check = await Service.CheckNameAsync("Toys", "xx");

        Assert.IsFalse(check.MayBeAdded);
        Assert.AreEqual("UnknownLanguage", check.Problems.Single().Code);
    }

    [TestMethod]
    public async Task ATooLongNameIsRefusedWithTheLimit()
    {
        var result = await Service.AddAsync(User, ToysProposal(de: new string('x', 31) + "y"));

        Assert.IsFalse(result.IsAdded);
        var problem = result.Problems.Single();
        Assert.AreEqual("NameTooLong", problem.Code);
        Assert.AreEqual("de", problem.Language);
        Assert.Contains("31", problem.Message);
    }

    [TestMethod]
    public async Task ANameAtTheLimitIsAdded()
    {
        var result = await Service.AddAsync(User, ToysProposal(de: "Spielzeug" + new string('e', 22)));

        Assert.IsTrue(result.IsAdded, string.Join("; ", result.Problems.Select(p => p.Message)));
    }

    [TestMethod]
    public async Task EveryLanguageNeedsAName()
    {
        var result = await Service.AddAsync(User, ToysProposal(it: " "));

        Assert.IsFalse(result.IsAdded);
        Assert.AreEqual("NameMissing", result.Problems.Single().Code);
        Assert.AreEqual("it", result.Problems.Single().Language);
    }

    [TestMethod]
    [DataRow(null, "NhmCodeMissing")]
    [DataRow("", "NhmCodeMissing")]
    [DataRow("9", "NhmCodeMissing")]
    [DataRow("9999", "NhmCodeUnknown")]
    public async Task AFittingNhmCodeIsNeeded(string? nhmCode, string expected)
    {
        var result = await Service.AddAsync(User, ToysProposal() with { NhmCode = nhmCode });

        Assert.IsFalse(result.IsAdded);
        Assert.AreEqual(expected, result.Problems.Single().Code);
        Assert.Contains("NHM", _logger.Collector.LatestRecord.Message);
    }

    [TestMethod]
    [DataRow("9503")]
    [DataRow("95030000")]
    [DataRow("9503.00")]
    public async Task TheNhmCodeMayBeShort(string nhmCode)
    {
        var result = await Service.AddAsync(User, ToysProposal() with { NhmCode = nhmCode });

        Assert.IsTrue(result.IsAdded);
    }

    [TestMethod]
    public async Task AllProblemsAreToldAtOnce()
    {
        var result = await Service.AddAsync(User, ToysProposal(sv: "Timmer", it: "") with { NhmCode = "1234" });

        CollectionAssert.AreEquivalent(new[] { "NameMissing", "NhmCodeUnknown", "SameNameExists" }, result.Problems.Select(p => p.Code).ToArray());
        Assert.Contains("NameMissing(it)", _logger.Collector.LatestRecord.Message);
    }

    [TestMethod]
    public async Task AnAddedCargoTypeIsFoundAsSimilarAfterwards()
    {
        await Service.CheckNameAsync("Leksaker", "sv"); // Fills the cache.
        await Service.AddAsync(User, ToysProposal());

        var check = await Service.CheckNameAsync("Leksak", "sv");

        Assert.AreEqual("Leksaker", check.SimilarCargoTypes.Single().Name, "The cache of cargo types is renewed.");
    }

    private static NewCargoType SawnWoodProposal() => new(
        "44",
        new Dictionary<string, string?> { ["en"] = "Sawn woods", ["de"] = "Schnitthölzer", ["da"] = "Savet træ", ["sv"] = "Sågat virke och plank", ["nb"] = "Skåret trelast", ["nl"] = "Gezaagd hout", ["pl"] = "Tarcica", ["fr"] = "Bois sciés", ["it"] = "Legname segato" });

    private static NewCargoType ToysProposal(string sv = "Leksaker", string de = "Spielzeug", string it = "Giocattoli") => new(
        "9503",
        new Dictionary<string, string?> { ["en"] = "Toys", ["de"] = de, ["da"] = "Legetøj", ["sv"] = sv, ["nb"] = "Leker", ["nl"] = "Speelgoed", ["pl"] = "Zabawki", ["fr"] = "Jouets", ["it"] = it });
}