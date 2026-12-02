using ModulesRegistry.Data;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// The module standards and end profiles for other systems (the MCP server): inherited values, the filters, and texts in the language.
/// </summary>
[TestClass]
public sealed class ModuleStandardSummaryTests
{
    private const int Sweden = 1, Denmark = 2;
    private const int H0 = 1, N = 2;
    private const int Fremo = 1, Mmm = 2, MmmSummer = 3, FremoN = 4;
    private const int Nem310 = 1, Fl6511 = 2;
    private SqliteDbContextFactory _factory = null!;

    private ModuleStandardSummaryService Service => new(_factory, _factory.Time);

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(new Scale { Id = H0, ShortName = "H0", Denominator = 87 }, new Scale { Id = N, ShortName = "N", Denominator = 160 });
        await _factory.SeedAsync(
            new Country { Id = Sweden, EnglishName = "Sweden", IsoCode = "se", DomainSuffix = "se", Languages = "sv" },
            new Country { Id = Denmark, EnglishName = "Denmark", IsoCode = "dk", DomainSuffix = "dk", Languages = "da" });
        await _factory.SeedAsync(
            new Feature { Id = Nem310, Category = FeatureCategories.Wheels, Description = "NEM310" },
            new Feature { Id = Fl6511, Category = FeatureCategories.Couplings, Description = "FL6511" });
        await _factory.SeedAsync(
            new ModuleStandard { Id = Fremo, ShortName = "FREMO/H0-RE", ScaleId = H0, TrackSystem = "CODE 75-100", MainThemeId = (int)Theme.Europe },
            new ModuleStandard { Id = Mmm, ShortName = "MMM-2R", ScaleId = H0, TrackSystem = "CODE 70-83", MainThemeId = (int)Theme.Europe, OnlyValidInCountryId = Sweden },
            new ModuleStandard { Id = FremoN, ShortName = "FREMO/N-RE", ScaleId = N, MainThemeId = (int)Theme.Any });
        await _factory.SeedAsync(new ModuleStandard { Id = MmmSummer, ShortName = "MMM-2R/SSM", ScaleId = H0, MainThemeId = (int)Theme.Europe, ExtendsStandardId = Mmm, OnlyValidInCountryId = Sweden });
        await _factory.SeedAsync(
            new ModuleFeature { Id = 1, ModuleStandardId = Mmm, FeatureId = Nem310 },
            new ModuleFeature { Id = 2, ModuleStandardId = Mmm, FeatureId = Fl6511 });
        await _factory.SeedAsync(
            new ExternalLink { Id = 1, OwnerType = ExternalLinkOwners.ModuleStandard, OwnerId = Mmm, Purpose = ExternalLinkPurpose.StandardDocument, Href = "https://example.se/mmm.pdf", ContentType = ExternalLinkContentTypes.Pdf, Language = "sv", IsDefault = true },
            new ExternalLink { Id = 2, OwnerType = ExternalLinkOwners.ModuleStandard, OwnerId = Mmm, Purpose = ExternalLinkPurpose.Website, Href = "https://example.se", ContentType = ExternalLinkContentTypes.Html });
        await _factory.SeedAsync(
            new Document { Id = 1, FileExtension = "json", ContentType = "application/json", Content = [1] },
            new Document { Id = 2, FileExtension = "pdf", ContentType = "application/pdf", Content = [2] });
        await _factory.SeedAsync(
            new ModuleEndProfile { Id = 1, ScaleId = H0, Designation = "B96", ModuleStandardId = Fremo, DrawingId = 1, WidthMillimeter = 500 },
            new ModuleEndProfile { Id = 2, ScaleId = H0, Designation = "MMM480", ModuleStandardId = Mmm, PdfDocumentId = 2 },
            new ModuleEndProfile { Id = 3, ScaleId = H0, Designation = "X1" },
            new ModuleEndProfile { Id = 4, ScaleId = N, Designation = "F1", ModuleStandardId = FremoN });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task StandardsAreOrderedByScaleAndName()
    {
        var actual = await Service.StandardsAsync();

        CollectionAssert.AreEqual((string[])["FREMO/H0-RE", "MMM-2R", "MMM-2R/SSM", "FREMO/N-RE"], actual.Select(s => s.ShortName).ToArray());
    }

    [TestMethod]
    public async Task StandardHasItsValuesDocumentAndEndProfiles()
    {
        var actual = (await Service.StandardsAsync()).Single(s => s.Id == Mmm);

        Assert.AreEqual("H0", actual.Scale);
        Assert.AreEqual(87, actual.ScaleDenominator);
        Assert.AreEqual("CODE 70-83", actual.TrackSystem);
        Assert.AreEqual("NEM310", actual.Wheelsets);
        Assert.AreEqual("FL6511", actual.Couplings);
        Assert.AreEqual("SE", actual.OnlyValidInCountry);
        Assert.AreEqual("https://example.se/mmm.pdf", actual.DocumentUrl);
        CollectionAssert.AreEqual((string[])["MMM480"], actual.EndProfiles.ToArray());
        Assert.IsNull(actual.ExtendsStandard);
    }

    [TestMethod]
    public async Task ExtensionInheritsWhatItDoesNotHave()
    {
        var actual = (await Service.StandardsAsync()).Single(s => s.Id == MmmSummer);

        Assert.AreEqual("MMM-2R", actual.ExtendsStandard);
        Assert.AreEqual("CODE 70-83", actual.TrackSystem);
        Assert.AreEqual("NEM310", actual.Wheelsets);
        Assert.IsNull(actual.DocumentUrl);
        Assert.IsEmpty(actual.EndProfiles);
    }

    [TestMethod]
    [DataRow("dk", (string[])["FREMO/H0-RE", "FREMO/N-RE"])]
    [DataRow(" SE ", (string[])["FREMO/H0-RE", "MMM-2R", "MMM-2R/SSM", "FREMO/N-RE"])]
    public async Task CountryLeavesOutOtherCountriesNationalStandards(string country, string[] expected)
    {
        var actual = await Service.StandardsAsync(country: country);

        CollectionAssert.AreEqual(expected, actual.Select(s => s.ShortName).ToArray());
    }

    [TestMethod]
    public async Task ScaleLimitsTheStandards()
    {
        var actual = await Service.StandardsAsync(scale: "n");

        CollectionAssert.AreEqual((string[])["FREMO/N-RE"], actual.Select(s => s.ShortName).ToArray());
    }

    [TestMethod]
    public async Task ThemeIsInTheLanguage()
    {
        var actual = await Service.StandardsAsync(language: "sv");

        Assert.AreEqual("Europa", actual.Single(s => s.Id == Fremo).MainTheme);
        Assert.AreEqual("Valfritt", actual.Single(s => s.Id == FremoN).MainTheme);
    }

    [TestMethod]
    public async Task EndProfilesHaveTheirStandardAndDocuments()
    {
        var actual = await Service.EndProfilesAsync();

        CollectionAssert.AreEqual((string[])["B96", "MMM480", "X1", "F1"], actual.Select(p => p.Designation).ToArray());
        Assert.AreEqual(new EndProfileSummary(1, "B96", "H0", 500, "FREMO/H0-RE", true, false), actual[0]);
        Assert.AreEqual(new EndProfileSummary(2, "MMM480", "H0", null, "MMM-2R", false, true), actual[1]);
        Assert.IsNull(actual[2].Standard);
    }

    [TestMethod]
    [DataRow("N", null, null, (string[])["F1"])]
    [DataRow(null, "mmm-2r", null, (string[])["MMM480"])]
    [DataRow(null, null, true, (string[])["B96"])]
    [DataRow("H0", null, false, (string[])["MMM480", "X1"])]
    public async Task EndProfilesAreFiltered(string? scale, string? standard, bool? hasDrawing, string[] expected)
    {
        var actual = await Service.EndProfilesAsync(scale, standard, hasDrawing);

        CollectionAssert.AreEqual(expected, actual.Select(p => p.Designation).ToArray());
    }
}