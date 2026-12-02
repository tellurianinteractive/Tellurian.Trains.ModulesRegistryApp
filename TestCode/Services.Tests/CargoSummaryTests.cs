using Microsoft.Extensions.Caching.Memory;
using ModulesRegistry.Data;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// The cargo types and NHM groups for other systems (the MCP server): groups with their number of cargo types, names without
/// chapter prefixes and capitals, and search by name in any language, by NHM group name, by NHM code and by year.
/// </summary>
[TestClass]
public sealed class CargoSummaryTests
{
    private SqliteDbContextFactory _factory = null!;
    private MemoryCache _cache = null!;

    private CargoSummaryService Service => new(_factory, _cache);

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        _cache = new MemoryCache(new MemoryCacheOptions());
        await _factory.SeedAsync(
            Nhm(1000000, 2, "LIVE ANIMALS", "KAPITEL 1  LEVANDE DJUR", "LEBENDE TIERE"),
            Nhm(27000000, 2, "MINERAL FUELS, MINERAL OILS", "KAPITEL 27  MINERALISKA BRÄNSLEN, MINERALOLJOR", "MINERALISCHE BRENNSTOFFE"),
            Nhm(27010000, 4, "Coal; briquettes and similar solid fuels", "Stenkol; briketter och liknande fasta bränslen", "Steinkohle; Briketts"),
            Nhm(27011000, 5, "Anthracite", "Antracit", "Anthrazit"),
            Nhm(27100000, 4, "Petroleum oils", "Petroleumoljor", "Erdöl"),
            Nhm(44000000, 2, "WOOD AND ARTICLES OF WOOD; WOOD CHARCOAL", "KAPITEL 44  TRÄ OCH VAROR AV TRÄ; TRÄKOL", "HOLZ UND WAREN DARAUS; HOLZKOHLE"),
            Nhm(44030000, 4, "Wood in the rough", "Virke, obearbetat", "Rohholz"),
            Nhm(44070000, 4, "Wood sawn lengthwise", "Virke, sågat i längdriktningen", "Holz, in der Längsrichtung gesägt"),
            Nhm(72000000, 2, "IRON AND STEEL", "KAPITEL 72  JÄRN OCH STÅL", "EISEN UND STAHL"));
        await _factory.SeedAsync(
            new Cargo { Id = 1, NhmCode = 27010000, EN = "Coal", SV = "Kol", DE = "Kohle", DefaultClasses = "E, F,O" },
            new Cargo { Id = 2, NhmCode = 27040000, EN = "Coke", SV = "Koks", DE = "Koks" },
            new Cargo { Id = 3, NhmCode = 27100000, EN = "Fuel oil", SV = "Eldningsolja", DE = "Heizöl", FromYear = 1950 },
            new Cargo { Id = 4, NhmCode = 44030000, EN = "Timber", SV = "Timmer", DE = "Rundholz", UptoYear = 1990 },
            new Cargo { Id = 5, NhmCode = 44070000, EN = "Sawn wood", SV = "Sågat virke", DE = "Schnittholz" },
            new Cargo { Id = 6, NhmCode = 72080000, EN = "Steel coils", SV = "Stålband", DE = "Stahlband", IsCoolingRequired = false },
            new Cargo { Id = 7, NhmCode = 0, EN = "Express goods", SV = "Expressgods", DE = "Expressgut", IsExpress = true });
    }

    [TestCleanup]
    public void Cleanup()
    {
        _cache.Dispose();
        _factory.Dispose();
    }

    [TestMethod]
    public async Task GroupsAreTheChaptersWithCargoTypes()
    {
        var actual = await Service.GroupsAsync();

        CollectionAssert.AreEqual((string[])["27", "44", "72"], actual.Select(g => g.Code).ToArray());
        CollectionAssert.AreEqual((int[])[3, 2, 1], actual.Select(g => g.CargoTypes).ToArray());
    }

    [TestMethod]
    public async Task EmptyGroupsCanBeIncluded()
    {
        var actual = await Service.GroupsAsync(includeEmpty: true);

        CollectionAssert.AreEqual((string[])["01", "27", "44", "72"], actual.Select(g => g.Code).ToArray());
        Assert.AreEqual(0, actual[0].CargoTypes);
    }

    [TestMethod]
    [DataRow("en", "Wood and articles of wood; wood charcoal")]
    [DataRow("sv", "Trä och varor av trä; träkol")]
    [DataRow("de", "HOLZ UND WAREN DARAUS; HOLZKOHLE")]
    public async Task ChapterNameHasNoPrefixOrCapitals(string language, string expected)
    {
        var actual = await Service.GroupsAsync(language: language);

        Assert.AreEqual(expected, actual.Single(g => g.Code == "44").Name);
    }

    [TestMethod]
    public async Task ChapterHasItsHeadingsWithoutSubheadings()
    {
        var actual = await Service.GroupsAsync(chapter: "27");

        CollectionAssert.AreEqual((string[])["2701", "2710"], actual.Select(g => g.Code).ToArray());
        Assert.AreEqual("Coal; briquettes and similar solid fuels", actual[0].Name);
        Assert.AreEqual(1, actual[0].CargoTypes);
    }

    [TestMethod]
    [DataRow("2")]
    [DataRow("2701")]
    [DataRow("coal")]
    public async Task ChapterMustBeTwoDigits(string chapter)
    {
        Assert.IsEmpty(await Service.GroupsAsync(chapter: chapter));
    }

    [TestMethod]
    public async Task WithoutFiltersAllCargoTypesAreOrderedByCodeAndThoseWithoutCodeLast()
    {
        var actual = await Service.CargoTypesAsync();

        Assert.AreEqual(7, actual.Total);
        CollectionAssert.AreEqual((string[])["Coal", "Coke", "Fuel oil", "Timber", "Sawn wood", "Steel coils", "Express goods"], actual.CargoTypes.Select(c => c.Name).ToArray());
    }

    [TestMethod]
    public async Task CargoTypeHasItsCodeGroupsAndWagonClasses()
    {
        var actual = (await Service.CargoTypesAsync(language: "sv")).CargoTypes.Single(c => c.Id == 1);

        Assert.AreEqual("Kol", actual.Name);
        Assert.AreEqual("2701 0000", actual.NhmCode);
        Assert.AreEqual(new NhmGroupName("27", "Mineraliska bränslen, mineraloljor"), actual.NhmChapter);
        Assert.AreEqual(new NhmGroupName("2701", "Stenkol; briketter och liknande fasta bränslen"), actual.NhmHeading);
        Assert.AreEqual("E, F, O", actual.DefaultWagonClasses);
    }

    [TestMethod]
    public async Task CargoTypeWithoutCodeHasNoGroups()
    {
        var actual = (await Service.CargoTypesAsync()).CargoTypes.Single(c => c.Id == 7);

        Assert.IsNull(actual.NhmCode);
        Assert.IsNull(actual.NhmChapter);
        Assert.IsNull(actual.NhmHeading);
        Assert.IsTrue(actual.IsExpress);
    }

    [TestMethod]
    public async Task WordInOwnNameComesBeforeWordInGroupName()
    {
        // "coal" is in the heading 2701 and in the name of chapter 44 (wood charcoal).
        var actual = await Service.CargoTypesAsync("coal");

        CollectionAssert.AreEqual((string[])["Coal", "Sawn wood", "Timber"], actual.CargoTypes.Select(c => c.Name).ToArray());
    }

    [TestMethod]
    public async Task WordsAreSearchedInTheLanguageOfTheNames()
    {
        var actual = await Service.CargoTypesAsync("virke", language: "sv");

        CollectionAssert.AreEqual((string[])["Sågat virke", "Timmer"], actual.CargoTypes.Select(c => c.Name).ToArray());
    }

    [TestMethod]
    public async Task WordInAnotherLanguageIsFound()
    {
        var actual = await Service.CargoTypesAsync("schnittholz", language: "en");

        CollectionAssert.AreEqual((string[])["Sawn wood"], actual.CargoTypes.Select(c => c.Name).ToArray());
    }

    [TestMethod]
    public async Task AllWordsMustMatch()
    {
        var actual = await Service.CargoTypesAsync("sawn wood");

        CollectionAssert.AreEqual((string[])["Sawn wood"], actual.CargoTypes.Select(c => c.Name).ToArray());
    }

    [TestMethod]
    public async Task OnlyTheFirstTenWordsAreSearched()
    {
        // Ten different words that are all in "Sawn wood", then one that is in nothing.
        var query = "sa saw sawn aw awn wo woo wood oo od bananas";

        var actual = await Service.CargoTypesAsync(query);

        CollectionAssert.AreEqual((string[])["Sawn wood"], actual.CargoTypes.Select(c => c.Name).ToArray(), "The eleventh word, which matches nothing, isn't searched.");
    }

    [TestMethod]
    [DataRow("72, 2701", (string[])["Coal", "Steel coils"])]
    [DataRow("4407 0000", (string[])["Sawn wood"])]
    [DataRow("27;x", (string[])["Coal", "Coke", "Fuel oil"])]
    public async Task NhmCodesLimitTheCargoTypes(string nhmCodes, string[] expected)
    {
        var actual = await Service.CargoTypesAsync(nhmCodes: nhmCodes);

        CollectionAssert.AreEqual(expected, actual.CargoTypes.Select(c => c.Name).ToArray());
    }

    [TestMethod]
    [DataRow(1940, 6)]
    [DataRow(1990, 7)]
    [DataRow(1995, 6)]
    public async Task YearLeavesOutCargoTypesThatDidNotExist(int year, int expected)
    {
        var actual = await Service.CargoTypesAsync(year: year);

        Assert.AreEqual(expected, actual.Total);
    }

    [TestMethod]
    public async Task LimitKeepsTheTotal()
    {
        var actual = await Service.CargoTypesAsync(limit: 2);

        Assert.AreEqual(7, actual.Total);
        Assert.HasCount(2, actual.CargoTypes);
    }

    private static NHM Nhm(int id, byte levelDigits, string english, string swedish, string german) => new()
    {
        Id = id,
        Code = $"{id:00000000}",
        LevelDigits = levelDigits,
        EN = english,
        SV = swedish,
        DE = german,
        DA = english,
        NL = english,
        PL = english,
    };
}