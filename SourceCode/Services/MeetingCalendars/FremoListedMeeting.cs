using System.Net;
using System.Text.RegularExpressions;

namespace ModulesRegistry.Services.MeetingCalendars;

/// <summary>
/// A meeting as listed on FREMO's meeting pages (<c>/treffen-1</c> and <c>/treffen/yyyy</c>), for what the calendar file lacks: the
/// country, the address of the meeting's page and, on a year's page, the scales.
/// </summary>
/// <param name="Id">FREMO's meeting id, the number in the calendar's UID; null when the page links to the meeting by a name.</param>
/// <param name="Scales">The scales from the year's page; empty on the start page.</param>
public sealed partial record FremoListedMeeting(int? Id, string Title, string CountryCode, string Link, IReadOnlyList<string> Scales)
{
    /// <summary>
    /// The meetings listed on a page: the place with the country in parentheses, <c>Givskud (DK)</c>, followed by the link to the
    /// meeting, both in the table of a year's page and in the teasers of the start page.
    /// </summary>
    public static IReadOnlyList<FremoListedMeeting> Read(string html, string baseAddress) =>
        [.. ListedMeetingPattern().Matches(html).Select(match =>
        {
            var href = WebUtility.HtmlDecode(match.Groups["href"].Value);
            int? id = MeetingIdPattern().Match(href) is { Success: true } idMatch ? int.Parse(idMatch.Groups[1].Value, CultureInfo.InvariantCulture) : null;
            var link = href.StartsWith('/') ? $"{baseAddress}{href}" : href;
            return new FremoListedMeeting(id, WebUtility.HtmlDecode(match.Groups["title"].Value).Trim(), match.Groups["country"].Value, link, ScaleList(match.Groups["scales"].Value));
        })];

    // "H0,N,0 (USA)"; "---" or nothing when not given (the start page has no scales).
    private static IReadOnlyList<string> ScaleList(string text) =>
        [.. WebUtility.HtmlDecode(text).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Where(s => s.Any(char.IsLetterOrDigit))];

    /// <summary>A title compared letters and digits only, case ignored, so the page's and the calendar's spelling of a title match.</summary>
    public static string ComparableTitle(string title) =>
        new([.. title.ToLowerInvariant().Where(char.IsLetterOrDigit)]);

    [GeneratedRegex("""\((?<country>[A-Z]{2})\)\s*(?:</span>\s*</td>\s*<td>(?<scales>[^<]*)</td>\s*<td>|</div>\s*<div class="tx-fremomeetings-teaser-meetingtitle">)\s*<a[^>]*href="(?<href>[^"]*)"[^>]*>(?<title>[^<]*)</a>""")]
    private static partial Regex ListedMeetingPattern();

    [GeneratedRegex("""meeting(?:%5D|\])=(\d+)""")]
    private static partial Regex MeetingIdPattern();
}
