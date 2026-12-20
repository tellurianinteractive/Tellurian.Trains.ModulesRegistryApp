using System.Text.RegularExpressions;

namespace ModulesRegistry.Services.MeetingPages;

/// <summary>
/// A post in the forum of Modulsyd (phpBB, <c>viewtopic.php</c>): the post the link leads to (<c>?p=56100</c>), or the first one on the
/// page. The author, the other posts, quotes and attachments are left out.
/// </summary>
public sealed partial class ModulsydForumReader : IMeetingPageReader
{
    private const string Domain = "modulsyd.se";

    public bool CanRead(Uri address) =>
        (address.Host.EqualsCaseInsensitive(Domain) || address.Host.EqualsCaseInsensitive($"www.{Domain}")) &&
        address.AbsolutePath.EndsWith("/viewtopic.php", StringComparison.OrdinalIgnoreCase);

    public string? Read(string html, Uri address)
    {
        var id = PostIdPattern().Match(address.Query) is { Success: true } match ? match.Groups[1].Value : null;
        var post = html.IndexOf(id is null ? "id=\"post_content" : $"id=\"post_content{id}\"", StringComparison.Ordinal);
        if (post < 0) return null;
        var content = html.IndexOf("<div class=\"content\"", post, StringComparison.Ordinal);
        if (content < 0) return null;
        return HtmlMarkdown.Convert(HtmlMarkdown.WithoutElements(HtmlMarkdown.ElementContent(html, content), LeftOutPattern())).OrNullIfEmpty;
    }

    [GeneratedRegex(@"[?&]p=(\d+)")]
    private static partial Regex PostIdPattern();

    [GeneratedRegex("""<blockquote[ >]|<div class="inline-attachment">""")]
    private static partial Regex LeftOutPattern();
}