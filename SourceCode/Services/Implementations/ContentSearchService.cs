using System.Text;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// The public Markdown content (articles and help texts) for other systems, such as the MCP server: listing, reading and searching.
/// </summary>
/// <remarks>
/// Only <see cref="PublicRootPages"/> and the pages in <see cref="PublicFolders"/> are listed, read and searched; never mail
/// templates or texts written for one user's situation, so a new file in the root is not public until it is added here.
/// A page id is its name, with its folder and a slash for a page in a folder (<c>Articles/FAQ</c>); <see cref="ContentService"/>
/// names it with a hyphen (<c>Articles-FAQ</c>).
/// </remarks>
public sealed class ContentSearchService(ContentService contentService)
{
    public static readonly IReadOnlyList<string> PublicRootPages =
        ["About", "AttendToMeeting", "Contact", "ExternalStationNote", "LocoPreparationGuide", "NoWaybills", "ReasonsForNotAuthorised", "TermsOfUse", "ToolsInfo", "UICWagonNumbering"];
    public static readonly IReadOnlyList<string> PublicFolders = ["Articles", "Help"];

    private const int ExcerptLength = 300;
    private const int ExcerptLead = 100;
    private const int MaxTerms = 10;

    /// <summary>The ids of the public pages that exist: the root pages in their order, then each folder's pages by name.</summary>
    public IReadOnlyList<string> PageIds()
    {
        var root = PublicRootPages.Where(name => File.Exists(Path.Combine(contentService.MarkdownPath, name + ".md")));
        var folders = PublicFolders.SelectMany(folder => MasterNames(Path.Combine(contentService.MarkdownPath, folder)).Select(name => $"{folder}/{name}"));
        return [.. root.Concat(folders)];

        // The English (master) files: those without a language code between the name and .md.
        static IEnumerable<string> MasterNames(string directory) => Directory.Exists(directory)
            ? Directory.GetFiles(directory, "*.md").Select(Path.GetFileNameWithoutExtension).OfType<string>().Where(name => !name.Contains('.')).Order(StringComparer.Ordinal)
            : [];
    }

    /// <summary>The public pages with their titles in <paramref name="language"/> (English for a language that isn't fully supported).</summary>
    public async Task<IReadOnlyList<ContentPageInfo>> PagesAsync(string? language)
    {
        var result = new List<ContentPageInfo>();
        foreach (var id in PageIds())
            if (await FindPageAsync(id, language).ConfigureAwait(false) is { } page) result.Add(new(page.Id, page.Title));
        return result;
    }

    /// <summary>
    /// A public page in <paramref name="language"/>, in English when it has no translation; null for an id that isn't a public page.
    /// The id is case-insensitive.
    /// </summary>
    public async Task<ContentPage?> FindPageAsync(string? id, string? language)
    {
        var pageId = PageIds().FirstOrDefault(p => p.Equals(id?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (pageId is null) return null;
        var content = await contentService.GetTextContent(pageId.Replace('/', '-'), Language(language)).ConfigureAwait(false);
        if (content.Text is not { Length: > 0 } text) return null;
        return new(pageId, Title(pageId, text), text);
    }

    /// <summary>
    /// The sections (text under a heading) of the public pages in <paramref name="language"/> that contain any of the words in
    /// <paramref name="query"/>, ignoring case: those with the most of the words first, then those where they occur most, a word in the
    /// heading counting three times. At most <paramref name="limit"/>.
    /// </summary>
    public async Task<IReadOnlyList<ContentSearchHit>> SearchAsync(string? query, string? language, int limit = 10)
    {
        var terms = Terms(query);
        if (terms.Count == 0 || limit < 1) return [];
        var hits = new List<(ContentSearchHit Hit, int Matched, int Score)>();
        foreach (var id in PageIds())
        {
            if (await FindPageAsync(id, language).ConfigureAwait(false) is not { } page) continue;
            foreach (var (heading, body) in Sections(page.Markdown))
            {
                var matched = terms.Count(t => heading.Contains(t, StringComparison.OrdinalIgnoreCase) || body.Contains(t, StringComparison.OrdinalIgnoreCase));
                if (matched == 0) continue;
                var score = terms.Sum(t => 3 * Occurrences(heading, t) + Occurrences(body, t));
                hits.Add((new(page.Id, page.Title, heading.OrNullIfEmpty, Excerpt(body, terms)), matched, score));
            }
        }
        return [.. hits.OrderByDescending(h => h.Matched).ThenByDescending(h => h.Score).Take(limit).Select(h => h.Hit)];
    }

    private static string Language(string? language) => language.FullySupportedOrDefaultCulture().TwoLetterISOLanguageName;

    // The words to search for: at least two letters long, each once, at most MaxTerms.
    private static List<string> Terms(string? query) =>
        [.. (query ?? string.Empty)
            .Split((char[])[' ', '\t', '\r', '\n', ',', '.', ';', ':', '!', '?', '"', '\'', '(', ')'], StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 2)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxTerms)];

    // The page's first heading when it comes before any other text, else the page name with spaces between its words.
    private static string Title(string pageId, string markdown)
    {
        var firstLine = markdown.Split('\n').Select(l => l.Trim().Trim('﻿')).FirstOrDefault(l => l.Length > 0);
        if (firstLine is not null && firstLine.StartsWith('#') && firstLine.TrimStart('#').Trim() is { Length: > 0 } heading) return heading;
        var name = pageId[(pageId.LastIndexOf('/') + 1)..];
        return string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) && char.IsLower(name[i - 1]) ? $" {c}" : $"{c}"));
    }

    // Splits the text at each heading line; text before the first heading is a section without heading.
    private static IEnumerable<(string Heading, string Body)> Sections(string markdown)
    {
        var heading = string.Empty;
        var body = new StringBuilder();
        foreach (var line in markdown.Split('\n'))
        {
            var trimmed = line.Trim().Trim('﻿');
            if (trimmed.StartsWith('#'))
            {
                if (heading.Length > 0 || body.ToString().Trim().Length > 0) yield return (heading, body.ToString().Trim());
                heading = trimmed.TrimStart('#').Trim();
                body.Clear();
            }
            else body.AppendLine(trimmed);
        }
        if (heading.Length > 0 || body.ToString().Trim().Length > 0) yield return (heading, body.ToString().Trim());
    }

    private static int Occurrences(string text, string term)
    {
        var count = 0;
        for (var index = text.IndexOf(term, StringComparison.OrdinalIgnoreCase); index >= 0; index = text.IndexOf(term, index + term.Length, StringComparison.OrdinalIgnoreCase)) count++;
        return count;
    }

    // About ExcerptLength characters of the text, from a little before the first word found, on one line.
    private static string Excerpt(string body, IReadOnlyList<string> terms)
    {
        var text = string.Join(' ', body.Split((char[])[' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries));
        var first = terms.Select(t => text.IndexOf(t, StringComparison.OrdinalIgnoreCase)).Where(i => i >= 0).DefaultIfEmpty(0).Min();
        var start = Math.Max(0, first - ExcerptLead);
        var length = Math.Min(ExcerptLength, text.Length - start);
        return $"{(start > 0 ? "…" : string.Empty)}{text.Substring(start, length)}{(start + length < text.Length ? "…" : string.Empty)}";
    }
}

/// <summary>A public content page: its id (such as <c>Articles/FAQ</c>) and title.</summary>
public sealed record ContentPageInfo(string Id, string Title);

/// <summary>A public content page with its Markdown text.</summary>
public sealed record ContentPage(string Id, string Title, string Markdown);

/// <summary>A section of a public content page that matched a search: the page, the section's heading (none for text before the first heading) and an excerpt.</summary>
public sealed record ContentSearchHit(string PageId, string PageTitle, string? Section, string Excerpt);