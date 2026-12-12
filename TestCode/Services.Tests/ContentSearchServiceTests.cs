using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// The public content for other systems (the MCP server): only the allowed pages are listed, read and searched, in the asked
/// language with English as fallback, and search ranks the sections with the most of the words first.
/// </summary>
[TestClass]
public sealed class ContentSearchServiceTests
{
    private DirectoryInfo TempDirectory = null!;

    [TestInitialize]
    public void CreateContent()
    {
        TempDirectory = Directory.CreateTempSubdirectory("ContentSearchServiceTests");
        CreateFile("About.md", "#### Purpose\nThis application is for planning module meetings.");
        CreateFile("About.sv.md", "#### Syfte\nApplikationen är till för att planera modulträffar.");
        CreateFile("ExternalStationNote.md", "External stations must represent a real station.");
        CreateFile("Invitation.md", "# Invitation\nYou are invited to the module meeting by {0}.");
        CreateFile("HomeUser.md", "# Welcome\nYour modules and meetings.");
        CreateFile("Articles/FAQ.md", "# Frequently asked questions\n## Can anyone use it?\nAll module model railwayers can use it.\n## Waybills\nWaybills for freight customers are printed per station.");
        CreateFile("Articles/FAQ.sv.md", "# Vanliga frågor\n## Kan alla använda det?\nAlla modulbyggare kan använda det.");
        CreateFile("Help/Station.md", "## Station help\nA station has tracks and freight customers. Freight customers send and receive cargo.");
    }

    [TestCleanup]
    public void DeleteContent() => TempDirectory.Delete(recursive: true);

    [TestMethod]
    public void OnlyPublicPagesAreListed()
    {
        var actual = Target().PageIds();

        CollectionAssert.AreEqual((string[])["About", "ExternalStationNote", "Articles/FAQ", "Help/Station"], actual.ToArray());
    }

    [TestMethod]
    [DataRow("Invitation")]
    [DataRow("HomeUser")]
    [DataRow("Articles-FAQ")]
    [DataRow("Help/../Invitation")]
    [DataRow("")]
    [DataRow(null)]
    public async Task PageThatIsNotPublicIsNotFound(string? id)
    {
        Assert.IsNull(await Target().FindPageAsync(id, "en"));
    }

    [TestMethod]
    public async Task PageIdIsCaseInsensitiveAndPageIsInTheLanguage()
    {
        var actual = await Target().FindPageAsync("articles/faq", "sv");

        Assert.IsNotNull(actual);
        Assert.AreEqual("Articles/FAQ", actual.Id);
        Assert.AreEqual("Vanliga frågor", actual.Title);
        Assert.Contains("modulbyggare", actual.Markdown);
    }

    [TestMethod]
    [DataRow("sv")]
    [DataRow("fr")]
    [DataRow(null)]
    public async Task PageWithoutTranslationIsInEnglish(string? language)
    {
        var actual = await Target().FindPageAsync("Help/Station", language);

        Assert.IsNotNull(actual);
        Assert.AreEqual("Station help", actual.Title);
    }

    [TestMethod]
    public async Task PageWithoutHeadingHasItsNameAsTitle()
    {
        var actual = await Target().FindPageAsync("ExternalStationNote", "en");

        Assert.AreEqual("External Station Note", actual?.Title);
    }

    [TestMethod]
    public async Task PagesHaveTitlesInTheLanguage()
    {
        var actual = await Target().PagesAsync("sv");

        CollectionAssert.AreEqual((string[])["Syfte", "External Station Note", "Vanliga frågor", "Station help"], actual.Select(p => p.Title).ToArray());
    }

    [TestMethod]
    public async Task SectionsWithMostOfTheWordsComeFirst()
    {
        var actual = await Target().SearchAsync("freight waybills", "en");

        Assert.HasCount(2, actual);
        Assert.AreEqual("Articles/FAQ", actual[0].PageId);
        Assert.AreEqual("Waybills", actual[0].Section);
        Assert.AreEqual("Frequently asked questions", actual[0].PageTitle);
        Assert.AreEqual("Help/Station", actual[1].PageId);
    }

    [TestMethod]
    public async Task SearchIgnoresCaseAndOnlySearchesPublicPages()
    {
        var actual = await Target().SearchAsync("MEETINGS", "en");

        Assert.HasCount(1, actual);
        Assert.AreEqual("About", actual[0].PageId);
        Assert.AreEqual("Purpose", actual[0].Section);
    }

    [TestMethod]
    public async Task SearchIsInTheLanguage()
    {
        var actual = await Target().SearchAsync("modulträffar", "sv");

        Assert.HasCount(1, actual);
        Assert.AreEqual("Syfte", actual[0].Section);
    }

    [TestMethod]
    public async Task SearchIsLimited()
    {
        var actual = await Target().SearchAsync("freight customers", "en", limit: 1);

        Assert.HasCount(1, actual);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("a")]
    [DataRow(null)]
    public async Task SearchWithoutWordsFindsNothing(string? query)
    {
        Assert.IsEmpty(await Target().SearchAsync(query, "en"));
    }

    [TestMethod]
    public async Task FillerWordsAreNotSearchedFor()
    {
        CreateFile("Help/Filler.md", "# Filler\nHow do I do it? How can I do it? I can do it.");

        var actual = await Target().SearchAsync("How do I print waybills?", "en");

        Assert.AreEqual("Waybills", actual[0].Section);
        Assert.DoesNotContain("Help/Filler", actual.Select(h => h.PageId));
    }

    [TestMethod]
    [DataRow("tracks", "en", "Help/Station")]
    [DataRow("track", "en", "Help/Station")]
    [DataRow("modulbyggaren", "sv", "Articles/FAQ")]
    [DataRow("träffar", "sv", "About")]
    public async Task OtherFormsAndCompoundsAreFound(string query, string language, string pageId)
    {
        var actual = await Target().SearchAsync(query, language);

        Assert.Contains(pageId, actual.Select(h => h.PageId));
    }

    [TestMethod]
    public async Task LongSectionDoesNotWinByItsLength()
    {
        CreateFile("Help/Long.md", "# Long\n" + string.Join(' ', Enumerable.Repeat("Some filler text about a turntable and other things in general.", 5)) + string.Join(' ', Enumerable.Repeat("filler", 500)));
        CreateFile("Help/Turntable.md", "# Turntable\nHow the turntable is used.");

        var actual = await Target().SearchAsync("turntable", "en");

        Assert.AreEqual("Help/Turntable", actual[0].PageId);
    }

    [TestMethod]
    public async Task LongSectionIsShortenedAroundTheWord()
    {
        CreateFile("Help/Long.md", "# Long\n" + string.Join(' ', Enumerable.Repeat("filler", 100)) + " turntable " + string.Join(' ', Enumerable.Repeat("filler", 100)));

        var actual = await Target().SearchAsync("turntable", "en");

        var excerpt = actual.Single().Excerpt;
        Assert.StartsWith("…", excerpt);
        Assert.EndsWith("…", excerpt);
        Assert.Contains("turntable", excerpt);
        Assert.IsLessThanOrEqualTo(302, excerpt.Length);
    }

    private ContentSearchService Target() => new(new ContentService(new NoHttpClientFactory(), TempDirectory.FullName));

    private void CreateFile(string name, string text)
    {
        var path = Path.Combine(TempDirectory.FullName, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private sealed class NoHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => throw new NotSupportedException();
    }
}