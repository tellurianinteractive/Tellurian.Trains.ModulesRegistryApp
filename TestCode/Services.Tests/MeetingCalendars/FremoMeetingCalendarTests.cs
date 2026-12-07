using ModulesRegistry.Services.MeetingCalendars;
using System.Net;

namespace ModulesRegistry.Services.Tests.MeetingCalendars;

/// <summary>
/// FREMO's calendar (<see cref="FremoMeetingCalendar"/>): the calendar file gives the meetings, and the meeting pages their country and
/// link, by FREMO's meeting id or, when a page links by a name, by the title. The markup is copied from FREMO's pages.
/// </summary>
[TestClass]
public sealed class FremoMeetingCalendarTests
{
    private static readonly DateOnly Today = new(2026, 12, 7);

    private const string Calendar = """
        BEGIN:VCALENDAR
        BEGIN:VEVENT
        UID:FREMONET-MEETING-0000001645
        SUMMARY:Oliebollen XL\, heavy metal (3)
        DESCRIPTION:Industrie modules <b>zijn</b> welkom.
        LOCATION:Andijk: Drenth Fijnmetaal, Andijk
        STATUS:CONFIRMED
        DTSTART;VALUE=DATE:20261228
        DTEND;VALUE=DATE:20261230
        END:VEVENT
        BEGIN:VEVENT
        UID:FREMONET-MEETING-0000001652
        SUMMARY:Givskud: DIE BUNDESBAHNZEIT - 1981
        LOCATION:Givskud: Givskud hallen
        STATUS:CONFIRMED
        DTSTART;VALUE=DATE:20271104
        DTEND;VALUE=DATE:20271108
        END:VEVENT
        BEGIN:VEVENT
        UID:FREMONET-MEETING-0000001587
        SUMMARY:Vintertræf Givskud
        LOCATION:Givskud: Givskud hallen
        STATUS:CANCELLED
        DTSTART;VALUE=DATE:20270211
        DTEND;VALUE=DATE:20270215
        END:VEVENT
        BEGIN:VEVENT
        UID:FREMONET-MEETING-0000001999
        SUMMARY:Not listed
        LOCATION:Somewhere
        STATUS:TENTATIVE
        DTSTART;VALUE=DATE:20270301
        DTEND;VALUE=DATE:20270302
        END:VEVENT
        BEGIN:VEVENT
        UID:FREMONET-MEETING-0000001400
        SUMMARY:Ended
        LOCATION:Andijk: Drenth Fijnmetaal
        STATUS:CONFIRMED
        DTSTART;VALUE=DATE:20250103
        DTEND;VALUE=DATE:20250105
        END:VEVENT
        END:VCALENDAR
        """;

    private const string StartPage = """
        <div class="tx-fremomeetings-teaser">
            <div class="tx-fremomeetings-teaser-dateandlocation">
                28.12.&ndash;29.12.2026

                    in
                    Andijk
                    (NL)


            </div>
            <div class="tx-fremomeetings-teaser-meetingtitle">
                <a class="acknowledgedMeetingLinkClass" href="/treffen/treffen-anzeigen?tx_fremomeetings_pi0%5Baction%5D=showHeader&amp;tx_fremomeetings_pi0%5Bcontroller%5D=Meeting&amp;tx_fremomeetings_pi0%5Bmeeting%5D=1645&amp;cHash=e45eea0ccff71b9677efeb31167d12b0">Oliebollen XL, heavy metal (3)</a>
            </div>
        </div>
        """;

    private const string YearPage2027 = """
        <tr class="odd futureMeeting">
            <td>
                    11.02.&ndash;14.02.
            </td>
            <td>
                    <span title="Danmark / Denmark">Givskud (DK)</span>
            </td>
            <td>H0</td>
            <td>
                <a class="acknowledgedMeetingLinkClass" href="/treffen/treffen-anzeigen?tx_fremomeetings_pi0%5Baction%5D=showHeader&amp;tx_fremomeetings_pi0%5Bcontroller%5D=Meeting&amp;tx_fremomeetings_pi0%5Bmeeting%5D=1587&amp;cHash=cde0abf9460bd725e9aaa73e59ea44a2">Vintertræf Givskud</a>
            </td>
        </tr>
        <tr class="even futureMeeting">
            <td>
                    04.11.&ndash;07.11.
            </td>
            <td>
                    <span title="Danmark / Denmark">Givskud (DK)</span>
            </td>
            <td>H0</td>
            <td>
                <a class="acknowledgedMeetingLinkClass" href="/treffen/2027/givskud-die-bundesbahnzeit">Givskud: DIE BUNDESBAHNZEIT - 1981</a>
            </td>
        </tr>
        """;

    [TestMethod]
    public void ReadsTheListedMeetingsOfBothKindsOfPages()
    {
        var start = FremoListedMeeting.Read(StartPage, FremoMeetingCalendar.BaseAddress).Single();
        Assert.AreEqual(1645, start.Id);
        Assert.AreEqual("NL", start.CountryCode);
        Assert.AreEqual("Oliebollen XL, heavy metal (3)", start.Title);
        Assert.AreEqual("https://www.fremo-net.eu/treffen/treffen-anzeigen?tx_fremomeetings_pi0%5Baction%5D=showHeader&tx_fremomeetings_pi0%5Bcontroller%5D=Meeting&tx_fremomeetings_pi0%5Bmeeting%5D=1645&cHash=e45eea0ccff71b9677efeb31167d12b0", start.Link);

        var year = FremoListedMeeting.Read(YearPage2027, FremoMeetingCalendar.BaseAddress);
        Assert.HasCount(2, year);
        Assert.AreEqual(1587, year[0].Id);
        Assert.AreEqual("DK", year[0].CountryCode);
        CollectionAssert.AreEqual(new[] { "H0" }, year[0].Scales.ToArray());
        Assert.IsEmpty(start.Scales, "The start page has no scales.");
        Assert.IsNull(year[1].Id, "Linked by a name.");
        Assert.AreEqual("https://www.fremo-net.eu/treffen/2027/givskud-die-bundesbahnzeit", year[1].Link);
    }

    [TestMethod]
    public async Task GivesTheUpcomingMeetingsWithCountryAndLink()
    {
        var meetings = await NewCalendar().GetMeetingsAsync(Today);
        CollectionAssert.AreEquivalent(new[] { "FREMONET-MEETING-0000001645", "FREMONET-MEETING-0000001652", "FREMONET-MEETING-0000001587", "FREMONET-MEETING-0000001999" },
            meetings.Select(m => m.Uid).ToArray(), "The meeting that has ended is left out.");

        var andijk = meetings.Single(m => m.Uid.EndsWith("1645"));
        Assert.AreEqual("NL", andijk.CountryCode);
        Assert.AreEqual("Oliebollen XL, heavy metal (3)", andijk.Name);
        Assert.AreEqual("Andijk", andijk.CityName);
        Assert.AreEqual("Drenth Fijnmetaal, Andijk", andijk.VenueName);
        Assert.AreEqual(new DateOnly(2026, 12, 29), andijk.EndDate);
        Assert.Contains("meeting%5D=1645", andijk.Link!);
        Assert.AreEqual("Industrie modules zijn welkom.", andijk.Details, "No markup from another site.");
        Assert.IsTrue(andijk.IsApproved, "Confirmed in the calendar.");

        var bundesbahnzeit = meetings.Single(m => m.Uid.EndsWith("1652"));
        Assert.AreEqual("DK", bundesbahnzeit.CountryCode, "Found by the title.");
        CollectionAssert.AreEqual(new[] { "H0" }, bundesbahnzeit.Scales.ToArray());
        Assert.AreEqual("https://www.fremo-net.eu/treffen/2027/givskud-die-bundesbahnzeit", bundesbahnzeit.Link);

        Assert.IsTrue(meetings.Single(m => m.Uid.EndsWith("1587")).IsCancelled);
        Assert.IsNull(meetings.Single(m => m.Uid.EndsWith("1999")).CountryCode, "Not on any page.");
        Assert.IsFalse(meetings.Single(m => m.Uid.EndsWith("1999")).IsApproved, "Tentative in the calendar.");
    }

    [TestMethod]
    public async Task AMissingYearPageLeavesItsMeetingsWithoutCountry()
    {
        var meetings = await NewCalendar(withYearPages: false).GetMeetingsAsync(Today);
        Assert.AreEqual("NL", meetings.Single(m => m.Uid.EndsWith("1645")).CountryCode, "On the start page.");
        Assert.IsNull(meetings.Single(m => m.Uid.EndsWith("1652")).CountryCode);
    }

    [TestMethod]
    public void TheMeetingIdIsTheNumberOfTheUid()
    {
        Assert.AreEqual(1645, FremoMeetingCalendar.MeetingId("FREMONET-MEETING-0000001645"));
        Assert.IsNull(FremoMeetingCalendar.MeetingId("some-other-uid"));
    }

    private static FremoMeetingCalendar NewCalendar(bool withYearPages = true)
    {
        Dictionary<string, string> pages = new()
        {
            [$"{FremoMeetingCalendar.BaseAddress}{FremoMeetingCalendar.CalendarPath}"] = Calendar,
            [$"{FremoMeetingCalendar.BaseAddress}{FremoMeetingCalendar.StartPagePath}"] = StartPage,
        };
        if (withYearPages) pages[$"{FremoMeetingCalendar.BaseAddress}{FremoMeetingCalendar.YearPagePath(2027)}"] = YearPage2027;
        return new(new PageHttpClientFactory(pages));
    }

    /// <summary>Answers with the given pages, and 404 for any other address.</summary>
    private sealed class PageHttpClientFactory(IReadOnlyDictionary<string, string> pages) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new PageHandler(pages));

        private sealed class PageHandler(IReadOnlyDictionary<string, string> pages) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                Task.FromResult(pages.TryGetValue(request.RequestUri!.AbsoluteUri, out var page) ?
                    new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(page) } :
                    new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
