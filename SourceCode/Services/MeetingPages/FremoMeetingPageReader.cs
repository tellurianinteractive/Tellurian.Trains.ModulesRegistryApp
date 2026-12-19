using System.Text.RegularExpressions;

namespace ModulesRegistry.Services.MeetingPages;

/// <summary>
/// A meeting's page on FREMO's site: the title, the introduction, and the sections about the layouts and the theme. The other sections
/// (setup, travel, meeting phone, food, accommodation, registration and contact) are left out.
/// </summary>
public sealed partial class FremoMeetingPageReader : IMeetingPageReader
{
    private const string Host = "www.fremo-net.eu";
    private const string ThemeHeading = "Thema";
    private const string LayoutsHeading = "Layouts Teilnehmende Gruppen";

    public bool CanRead(Uri address) =>
        address.Host.EqualsCaseInsensitive(Host) && address.AbsolutePath.StartsWith("/treffen/", StringComparison.OrdinalIgnoreCase);

    public string? Read(string html, Uri address)
    {
        if (MeetingPattern().Match(html) is not { Success: true } start) return null;
        var meeting = HtmlMarkdown.ElementContent(html, start.Index);
        var headings = HeadingPattern().Matches(meeting).Select(h => (h.Index, End: h.Index + h.Length, Title: HtmlMarkdown.PlainText(h.Groups[1].Value))).ToList();
        // Without the theme the page isn't built as expected, and then nothing tells what else is on it.
        if (!headings.Any(h => h.Title == ThemeHeading)) return null;

        // An organiser may have headings in the introduction, so it ends at the first of the page's own.
        var introductionEnd = headings.First(h => h.Title is ThemeHeading or LayoutsHeading).Index;
        List<string> parts = [Introduction(meeting[..introductionEnd])];
        for (var i = 0; i < headings.Count; i++)
        {
            if (headings[i].Title is not (ThemeHeading or LayoutsHeading)) continue;
            var content = HtmlMarkdown.Convert(meeting[headings[i].End..(i + 1 < headings.Count ? headings[i + 1].Index : meeting.Length)]);
            if (content.HasValue) parts.Add($"## {headings[i].Title}\n\n{content}");
        }
        return string.Join("\n\n", parts.Where(p => p.HasValue));
    }

    // The title and the text, without the dates, place, closing date and status between them, which the Registry has.
    private static string Introduction(string html)
    {
        var title = TitlePattern().Match(html) is { Success: true } match ? $"# {HtmlMarkdown.PlainText(match.Groups[1].Value)}" : string.Empty;
        var text = html.IndexOf("""<p class="bodytext">""", StringComparison.OrdinalIgnoreCase) is >= 0 and var start ? HtmlMarkdown.Convert(html[start..]) : string.Empty;
        return $"{title}\n\n{text}".Trim();
    }

    [GeneratedRegex("""<div class="tx-fremomeetings-pi1">""")]
    private static partial Regex MeetingPattern();

    [GeneratedRegex("<h2[^>]*>(.*?)</h2>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex HeadingPattern();

    [GeneratedRegex("<h1[^>]*>(.*?)</h1>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex TitlePattern();
}