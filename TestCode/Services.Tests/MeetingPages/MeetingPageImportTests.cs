using ModulesRegistry.Data;
using ModulesRegistry.Services.Implementations;
using ModulesRegistry.Services.MeetingPages;
using System.Net;

namespace ModulesRegistry.Services.Tests.MeetingPages;

/// <summary>
/// Reading the meetings' external pages (<see cref="MeetingPageImportService"/>): only upcoming, public meetings with a link to a known
/// site, the earlier text is kept when a page can't be read, and the text never has contact details.
/// </summary>
[TestClass]
public sealed class MeetingPageImportTests
{
    private const int Upcoming = 1;
    private const string Link = "https://www.fremo-net.eu/treffen/2027/nebenbahntreffen";
    private const string OtherLink = "https://www.fremo-net.eu/treffen/2027/anderes";
    private SqliteDbContextFactory _factory = null!;
    private TestSite _site = null!;

    private MeetingPageImportService Importer => new(_factory, _site, [new FremoMeetingPageReader(), new ModulsydForumReader()], _factory.Time) { Pause = TimeSpan.Zero };

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        _site = new TestSite { Pages = { [Link] = MeetingPageReaderTests.FremoPage } };
        await _factory.SeedAsync(new Country { Id = 1, EnglishName = "Germany", IsoCode = "DE", DomainSuffix = "de", Languages = "de" });
        await _factory.SeedAsync(new Group { Id = 1, CountryId = 1, FullName = "FREMO", ShortName = "FREMO", Category = "Club" });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public async Task KeepsWhatThePageSaysAboutTheTheme()
    {
        _site.Pages[Link] = MeetingPageReaderTests.FremoPage.Replace("Schmalspur in", "Fragen an max@example.com. Schmalspur in");
        await _factory.SeedAsync(NewMeeting(Upcoming, Link));

        var result = await Importer.ImportAsync();

        Assert.AreEqual("1 pages read, 0 failed", result.ToString());
        var page = await PageAsync();
        Assert.AreEqual(Link, page!.Address);
        Assert.AreEqual(_factory.Time.GetUtcNow(), page.FetchedAt);
        Assert.Contains($"Fragen an {ContactDetails.Removed}. Schmalspur in **Epoche III**.", page.Text);
        Assert.DoesNotContain("example.com", page.Text);
        Assert.DoesNotContain("Mustermann", page.Text);
    }

    [TestMethod]
    public async Task OnlyUpcomingPublicMeetingsWithALinkToAKnownSiteAreRead()
    {
        await _factory.SeedAsync(
            NewMeeting(2, Link, end: new(2026, 11, 14)),
            NewMeeting(3, Link, isInternal: true),
            NewMeeting(4, Link, status: MeetingStatus.Canceled),
            NewMeeting(5, "https://example.com/treffen/x"),
            NewMeeting(6, "http://localhost/viewtopic.php?t=1"),
            NewMeeting(7, "https:vmjf.org"),
            NewMeeting(8, null));

        var result = await Importer.ImportAsync();

        Assert.AreEqual(0, result.Read + result.Failed);
        Assert.IsEmpty(_site.Requested);
    }

    [TestMethod]
    public async Task ALinkIsAlwaysReadOverHttpsOnItsStandardPort()
    {
        await _factory.SeedAsync(NewMeeting(Upcoming, "http://user:secret@www.fremo-net.eu:8080/treffen/2027/nebenbahntreffen"));
        await Importer.ImportAsync();
        CollectionAssert.AreEqual(new[] { Link }, _site.Requested);
    }

    [TestMethod]
    public async Task APageThatCantBeReadKeepsItsEarlierText()
    {
        await _factory.SeedAsync(NewMeeting(Upcoming, Link));
        await Importer.ImportAsync();
        var earlier = await PageAsync();
        _factory.Time.Advance(TimeSpan.FromDays(1));

        foreach (var page in new[] { null, "<html><body>Wartung</body></html>" })
        {
            if (page is null) _site.Pages.Remove(Link); else _site.Pages[Link] = page;
            Assert.AreEqual(1, (await Importer.ImportAsync()).Failed);
            var kept = await PageAsync();
            Assert.AreEqual(earlier!.Text, kept!.Text);
            Assert.AreEqual(earlier.FetchedAt, kept.FetchedAt);
        }
    }

    [TestMethod]
    public async Task AChangedPageReplacesTheTextWithoutTracesInTheChangeLog()
    {
        await _factory.SeedAsync(NewMeeting(Upcoming, Link));
        await Importer.ImportAsync();
        _site.Pages[Link] = MeetingPageReaderTests.FremoPage.Replace("Schmalspur", "Hauptbahn");
        _factory.Time.Advance(TimeSpan.FromDays(1));
        await Importer.ImportAsync();

        var page = await PageAsync();
        Assert.Contains("Hauptbahn in", page!.Text);
        Assert.AreEqual(_factory.Time.GetUtcNow(), page.FetchedAt);
        await using var dbContext = _factory.CreateDbContext();
        Assert.IsFalse(dbContext.ChangeLogs.Any(c => c.EntityType == nameof(MeetingPage)));
    }

    [TestMethod]
    public async Task TheTextOfAnEarlierLinkIsRemoved()
    {
        await _factory.SeedAsync(NewMeeting(Upcoming, Link));
        await Importer.ImportAsync();
        await using (var dbContext = _factory.CreateDbContext())
        {
            dbContext.Meetings.Single().ExternalLink = OtherLink;
            await dbContext.SaveChangesAsync();
        }
        await Importer.ImportAsync();
        Assert.IsNull(await PageAsync());
    }

    [TestMethod]
    public async Task ASiteThatDoesntAnswerIsLeftAfterAFewFailures()
    {
        _site.IsDown = true;
        await _factory.SeedAsync([.. Enumerable.Range(1, 10).Select(id => NewMeeting(id, Link))]);
        var result = await Importer.ImportAsync();
        Assert.AreEqual(10, result.Failed);
        Assert.HasCount(MeetingPageImportService.MaxFailuresInARow, _site.Requested);
    }

    [TestMethod]
    public async Task ThePageIsDeletedWithItsMeeting()
    {
        await _factory.SeedAsync(NewMeeting(Upcoming, Link));
        await Importer.ImportAsync();
        await using (var dbContext = _factory.CreateDbContext())
        {
            dbContext.Meetings.Remove(dbContext.Meetings.Single());
            await dbContext.SaveChangesAsync();
        }
        Assert.IsNull(await PageAsync());
    }

    private Task<MeetingPage?> PageAsync() => _factory.FindAsync<MeetingPage>(Upcoming);

    private static Meeting NewMeeting(int id, string? link, DateTime? end = null, bool isInternal = false, MeetingStatus status = MeetingStatus.Approved) => new()
    {
        Id = id,
        OrganiserGroupId = 1,
        Name = $"Meeting {id}",
        CityName = "Musterstadt",
        StartDate = new(2026, 11, 10),
        EndDate = end ?? new(2026, 11, 20),
        IsOrganiserInternal = isInternal,
        Status = (int)status,
        ExternalLink = link,
    };

    /// <summary>Answers with the given pages, 404 for any other address, or not at all when it is down.</summary>
    private sealed class TestSite : HttpMessageHandler, IHttpClientFactory
    {
        public Dictionary<string, string> Pages { get; } = [];
        public List<string> Requested { get; } = [];
        public bool IsDown { get; set; }

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var address = request.RequestUri!.AbsoluteUri;
            Requested.Add(address);
            if (IsDown) throw new HttpRequestException("No answer");
            return Task.FromResult(Pages.TryGetValue(address, out var page) ?
                new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(page) } :
                new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}