using ModulesRegistry.Services.MeetingCalendars;

namespace ModulesRegistry.Services.Tests.MeetingCalendars;

/// <summary>Reading an iCalendar file (<see cref="ICalendarReader"/>), with the format of FREMO's calendar.</summary>
[TestClass]
public sealed class ICalendarReaderTests
{
    private const string Calendar = """
        BEGIN:VCALENDAR
        X-WR-CALNAME;VALUE=TEXT:FREMO Meeting Calendar
        VERSION:2.0
        BEGIN:VEVENT
        UID:FREMONET-MEETING-0000001556
        SUMMARY:9. FREMO-USA-Wintertreffen Süd (H0 und N) mit H0fine
        DESCRIPTION:Das FREMO-USA-Wintertreffen wird zum neunten Mal zu Gast im
          Berufskolleg Waldenburg sein\, wie 2024. \nZweite Zeile.
        LOCATION:Waldenburg: Waldenburg Berufskolleg
        STATUS:CONFIRMED
        DTSTART;VALUE=DATE:20270102
        DTEND;VALUE=DATE:20270107
        END:VEVENT
        BEGIN:VEVENT
        UID:FREMONET-MEETING-0000001643
        SUMMARY:18. Basteltreffen Amersfoort
        STATUS:CANCELLED
        DTSTART;VALUE=DATE:20270116
        DTEND;VALUE=DATE:20270117
        END:VEVENT
        BEGIN:VEVENT
        SUMMARY:Without a UID
        DTSTART;VALUE=DATE:20270116
        END:VEVENT
        END:VCALENDAR
        """;

    [TestMethod]
    public void ReadsTheEventsWithUidSummaryAndStart()
    {
        var events = ICalendarReader.Read(Calendar);
        CollectionAssert.AreEqual(new[] { "FREMONET-MEETING-0000001556", "FREMONET-MEETING-0000001643" }, events.Select(e => e.Uid).ToArray());
    }

    [TestMethod]
    public void TheEndOfAWholeDayEventIsTheDayBeforeDtEnd()
    {
        var events = ICalendarReader.Read(Calendar);
        Assert.AreEqual(new DateOnly(2027, 1, 2), events[0].StartDate);
        Assert.AreEqual(new DateOnly(2027, 1, 6), events[0].EndDate);
        Assert.AreEqual(new DateOnly(2027, 1, 16), events[1].EndDate, "A one day event ends on its start day.");
    }

    [TestMethod]
    public void JoinsFoldedLinesAndUnescapesTexts()
    {
        var waldenburg = ICalendarReader.Read(Calendar)[0];
        Assert.AreEqual("Das FREMO-USA-Wintertreffen wird zum neunten Mal zu Gast im Berufskolleg Waldenburg sein, wie 2024. \nZweite Zeile.", waldenburg.Description);
        Assert.AreEqual("Waldenburg: Waldenburg Berufskolleg", waldenburg.Location);
        Assert.AreEqual("9. FREMO-USA-Wintertreffen Süd (H0 und N) mit H0fine", waldenburg.Summary);
    }

    [TestMethod]
    public void ReadsTheStatus()
    {
        var events = ICalendarReader.Read(Calendar);
        Assert.IsFalse(events[0].IsCancelled);
        Assert.IsTrue(events[1].IsCancelled);
    }

    [TestMethod]
    public void ReadsWindowsLineEndings()
    {
        var events = ICalendarReader.Read(Calendar.ReplaceLineEndings("\r\n"));
        Assert.HasCount(2, events);
        Assert.StartsWith("Das FREMO-USA-Wintertreffen wird zum neunten Mal zu Gast im Berufskolleg", events[0].Description!);
    }
}
