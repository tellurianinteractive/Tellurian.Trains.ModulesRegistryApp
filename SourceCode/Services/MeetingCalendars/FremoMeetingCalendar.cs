using System.Text.RegularExpressions;

namespace ModulesRegistry.Services.MeetingCalendars;

/// <summary>
/// FREMO's public meeting calendar (<c>https://www.fremo-net.eu/meetings.ical</c>). The calendar file has no country, so each meeting's
/// country and page are taken from the meeting pages (<see cref="FremoListedMeeting"/>): the start page and the page of each year
/// with meetings, by FREMO's meeting id, or by the title when a page links by a name. A meeting found on no page has no country.
/// </summary>
public sealed partial class FremoMeetingCalendar(IHttpClientFactory httpClientFactory) : IMeetingCalendar
{
    public const string BaseAddress = "https://www.fremo-net.eu";
    public const string CalendarPath = "/meetings.ical";
    public const string StartPagePath = "/treffen-1";

    public string Name => "FREMO";

    public static string YearPagePath(int year) => $"/treffen/{year}";

    public async Task<IReadOnlyList<ExternalMeeting>> GetMeetingsAsync(DateOnly fromDate, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient(IMeetingCalendar.HttpClientName);
        var calendar = await client.GetStringAsync($"{BaseAddress}{CalendarPath}", cancellationToken).ConfigureAwait(false);
        var events = ICalendarReader.Read(calendar).Where(e => e.EndDate >= fromDate).ToList();
        if (events.Count == 0) return [];
        List<FremoListedMeeting> listed = [];
        string[] pages = [StartPagePath, .. events.Select(e => e.StartDate.Year).Distinct().Order().Select(YearPagePath)];
        foreach (var page in pages)
        {
            using var response = await client.GetAsync($"{BaseAddress}{page}", cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) continue;
            listed.AddRange(FremoListedMeeting.Read(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false), BaseAddress));
        }
        return [.. events.Select(e => AsExternalMeeting(e, Listing(e, listed)))];
    }

    internal static ExternalMeeting AsExternalMeeting(CalendarEvent calendarEvent, FremoListedMeeting? listing)
    {
        // The location is "City: Venue".
        var location = calendarEvent.Location ?? string.Empty;
        var separator = location.IndexOf(':');
        var city = (separator < 0 ? location : location[..separator]).Trim();
        var venue = separator < 0 ? null : location[(separator + 1)..].Trim().OrNullIfEmpty;
        return new()
        {
            Uid = calendarEvent.Uid,
            Name = WhiteSpacePattern().Replace(calendarEvent.Summary, " ").Trim(),
            StartDate = calendarEvent.StartDate,
            EndDate = calendarEvent.EndDate,
            CityName = city.HasValue ? city : venue ?? calendarEvent.Summary,
            VenueName = venue,
            CountryCode = listing?.CountryCode,
            Scales = listing?.Scales ?? [],
            IsCancelled = calendarEvent.IsCancelled,
            IsApproved = calendarEvent.IsConfirmed,
            Link = listing?.Link ?? $"{BaseAddress}{StartPagePath}",
            IsLinkToMeeting = listing is not null,
            Details = PlainText(calendarEvent.Description),
        };
    }

    // FREMONET-MEETING-0000001645 is the meeting 1645.
    internal static int? MeetingId(string uid) =>
        int.TryParse(uid[(uid.LastIndexOf('-') + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;

    private static FremoListedMeeting? Listing(CalendarEvent calendarEvent, IReadOnlyList<FremoListedMeeting> listed)
    {
        var id = MeetingId(calendarEvent.Uid);
        var title = FremoListedMeeting.ComparableTitle(calendarEvent.Summary);
        // A meeting may be listed both on the start page and on its year's page, which also has the scales.
        return
            listed.Where(l => id.HasValue && l.Id == id).OrderByDescending(l => l.Scales.Count).FirstOrDefault() ??
            listed.Where(l => l.Id is null && FremoListedMeeting.ComparableTitle(l.Title) == title).OrderByDescending(l => l.Scales.Count).FirstOrDefault();
    }

    // The description is shown as Markdown, so no markup from another site is kept.
    private static string? PlainText(string? description) =>
        description is null ? null : MarkupPattern().Replace(description, string.Empty).Replace('<', '‹').Replace('>', '›').Trim().OrNullIfEmpty;

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpacePattern();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex MarkupPattern();
}
