using ModulesRegistry.Services.MeetingPages;

namespace ModulesRegistry.Services.Tests.MeetingPages;

/// <summary>
/// The readers of FREMO's meeting pages and Modulsyd's forum: which addresses they read, and that only what says something about the
/// theme is kept. The markup is as on the sites, the texts and persons are made up.
/// </summary>
[TestClass]
public sealed class MeetingPageReaderTests
{
    public const string FremoPage = """
        <html><head><title>Treffen anzeigen</title></head><body><ul><li><a href="/treffen/2026">Navigation</a></li></ul>
        <div id="c14686" class="frame">
        <div class="tx-fremomeetings-pi1">
            <!-- uid=1, age=-50 -->
            <h1>
                Musterstadt:<br />
                3. Nebenbahntreffen
            </h1>
            <div class="csc-default"><strong>05.02.&ndash;08.02.2027</strong><br /><br />Musterstadt (DE - Germany)<br></div>
            <div class="csc-default"><table><tr><td>Anmeldeschluss:</td><td>18.12.2026</td></tr></table></div>
            <div class="csc-default">
                <p class="bodytext">
                    <p></p><h2><b>Einladung zur <u>Kleinbahnzeit</u></b></h2><p>Die Aula steht bereit.</p>
                </p>
            </div>
            <div class="csc-default"><h2>Layouts Teilnehmende Gruppen</h2><ul><li>
                Layout H0e (H0e
                / 1:87)</li></ul></div>
            <div class="csc-default"><h2>Thema</h2><p class="bodytext"><p>Schmalspur in <strong>Epoche III</strong>.</p></p></div>
            <h2><img src="hammer.gif" alt="Aufbau" /> Aufbau</h2><p class="bodytext"><p>Ab 10 Uhr.</p></p>
            <h2>Treffentelefon</h2><p class="bodytext"><p>+49 (0)170 0000000</p></p>
            <h2>Übernachtung</h2><p class="bodytext"><p>Hotel Muster.</p></p>
            <h2>Kontakt für Anmeldungen</h2><p>Max Mustermann</p>
        </div></div><div id="footer">Impressum</div></body></html>
        """;

    private const string ForumPage = """
        <div id="p10" class="post"><dl class="postprofile"><dt><a class="username">Skribent</a></dt></dl>
        <div class="postbody"><div id="post_content10"><h3 class="first"><a href="./viewtopic.php?p=10">Vinterträff</a></h3>
        <p class="author">av <strong>Skribent</strong></p>
        <div class="content"><strong class="text-strong">Vi kör sidobana på 1950-talet.</strong><br>
        <div class="inline-attachment"><dl class="file"><dt><img src="./file.php?id=1" alt="Bild1.jpg"></dt><dd>Bild1.jpg (92 KiB)</dd></dl></div>
        <span style="text-decoration:underline">Plats:</span> Hallen</div></div></div></div>
        <div id="p11" class="post"><div class="postbody"><div id="post_content11"><h3><a>Re: Vinterträff</a></h3>
        <div class="content"><blockquote><div><cite>Skribent skrev:</cite>Vi kör sidobana</div></blockquote>Nu även med ånglok.</div></div></div></div>
        """;

    private static readonly Uri FremoAddress = new("https://www.fremo-net.eu/treffen/2027/nebenbahntreffen");

    [TestMethod]
    public void FremoPageHasTitleIntroductionLayoutsAndTheme() =>
        Assert.AreEqual("""
            # Musterstadt: 3. Nebenbahntreffen

            ## Einladung zur Kleinbahnzeit

            Die Aula steht bereit.

            ## Layouts Teilnehmende Gruppen

            - Layout H0e (H0e / 1:87)

            ## Thema

            Schmalspur in **Epoche III**.
            """.ReplaceLineEndings("\n"), new FremoMeetingPageReader().Read(FremoPage, FremoAddress));

    [TestMethod]
    public void AFremoPageWithoutThemeSectionIsNotRead()
    {
        Assert.IsNull(new FremoMeetingPageReader().Read(FremoPage.Replace("<h2>Thema</h2>", "<h2>Motto</h2>"), FremoAddress));
        Assert.IsNull(new FremoMeetingPageReader().Read("<html><body><h1>Wartung</h1></body></html>", FremoAddress));
    }

    [TestMethod]
    public void ForumPageHasTheFirstPostWithoutAuthorAndAttachments() =>
        Assert.AreEqual("**Vi kör sidobana på 1950-talet.**  \nPlats: Hallen", new ModulsydForumReader().Read(ForumPage, new("https://www.modulsyd.se/forum_3.3/viewtopic.php?t=5")));

    [TestMethod]
    public void ForumPageHasThePostTheLinkLeadsToWithoutQuotes()
    {
        Assert.AreEqual("Nu även med ånglok.", new ModulsydForumReader().Read(ForumPage, new("https://www.modulsyd.se/forum_3.3/viewtopic.php?p=11#p11")));
        Assert.IsNull(new ModulsydForumReader().Read(ForumPage, new("https://www.modulsyd.se/forum_3.3/viewtopic.php?p=12")), "A post that isn't there.");
    }

    [TestMethod]
    [DataRow("https://www.fremo-net.eu/treffen/2027/nebenbahntreffen", true, false)]
    [DataRow("https://www.fremo-net.eu/treffen/treffen-anzeigen?meeting=1", true, false)]
    [DataRow("https://www.fremo-net.eu/treffen-1", false, false)]
    [DataRow("https://www.modulsyd.se/forum_3.3/viewtopic.php?t=1", false, true)]
    [DataRow("https://www.modulsyd.se/forum_3.3/memberlist.php", false, false)]
    [DataRow("https://www.fremo-net.eu.example.com/treffen/2027/x", false, false)]
    [DataRow("https://notmodulsyd.se/viewtopic.php?t=1", false, false)]
    [DataRow("https://localhost/treffen/x", false, false)]
    public void OnlyTheSitesOwnMeetingPagesAreRead(string address, bool isFremo, bool isModulsyd)
    {
        Assert.AreEqual(isFremo, new FremoMeetingPageReader().CanRead(new(address)));
        Assert.AreEqual(isModulsyd, new ModulsydForumReader().CanRead(new(address)));
    }
}