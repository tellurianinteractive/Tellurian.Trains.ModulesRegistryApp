using System.Text;
using System.Text.RegularExpressions;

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
public sealed partial class ContentSearchService(ContentService contentService)
{
    public static readonly IReadOnlyList<string> PublicRootPages =
        ["About", "AttendToMeeting", "Contact", "ExternalStationNote", "LocoPreparationGuide", "NoWaybills", "PasswordReset", "ReasonsForNotAuthorised", "TermsOfUse", "ToolsInfo", "UICWagonNumbering", "UserSettingsEdit", "UserSettingsGroups", "UserSettingsRights"];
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
    /// The sections (text under a heading) of the public pages in <paramref name="language"/> that best match the words in
    /// <paramref name="query"/>, best first. At most <paramref name="limit"/>.
    /// </summary>
    /// <remarks>
    /// Filler words are left out, so a question can be asked as it is. A word that few sections have counts more than a common one,
    /// a word in the heading or the page's title more than in the text, and a long text doesn't win by its length (as BM25 ranks).
    /// Other forms of a word and compounds with it match too, but count less (<see cref="MatchOf"/>).
    /// </remarks>
    public async Task<IReadOnlyList<ContentSearchHit>> SearchAsync(string? query, string? language, int limit = 10)
    {
        var terms = Terms(query, Language(language));
        if (terms.Count == 0 || limit < 1) return [];
        var sections = new List<Section>();
        foreach (var id in PageIds())
        {
            if (await FindPageAsync(id, language).ConfigureAwait(false) is not { } page) continue;
            var titleWords = Words(page.Title);
            foreach (var (heading, body) in Sections(page.Markdown))
            {
                var headingWords = Words(heading);
                var bodyWords = Words(body);
                sections.Add(new(page, heading, body, bodyWords.Count,
                    [.. terms.Select(t => new TermFrequency(Frequency(headingWords, t), Frequency(titleWords, t), Frequency(bodyWords, t)))]));
            }
        }
        if (sections.Count == 0) return [];

        var averageLength = Math.Max(1, sections.Average(s => s.Length));
        var weights = terms.Select((_, i) => Weight(sections.Count(s => s.Frequencies[i].IsFound), sections.Count)).ToArray();
        return [.. sections
            .Where(s => s.Frequencies.Any(f => f.IsFound))
            .OrderByDescending(Score)
            .Take(limit)
            .Select(s => new ContentSearchHit(s.Page.Id, s.Page.Title, s.Heading.OrNullIfEmpty, Excerpt(s.Body, RarestFound(s))))];

        double Score(Section section)
        {
            var lengthFactor = 1 - LengthInfluence + LengthInfluence * section.Length / averageLength;
            double score = 0, found = 0;
            for (var i = 0; i < terms.Count; i++)
            {
                var frequency = section.Frequencies[i];
                if (!frequency.IsFound) continue;
                var total = HeadingWeight * frequency.Heading + TitleWeight * frequency.Title + frequency.Body / lengthFactor;
                score += weights[i] * total / (total + Saturation);
                found += weights[i];
            }
            return score * found / weights.Sum(); // A section with more of the words comes before one with few of them.
        }

        // The excerpt shows the word that is the least common of those in the text.
        string? RarestFound(Section section) =>
            Enumerable.Range(0, terms.Count).Where(i => section.Frequencies[i].Body > 0).OrderByDescending(i => weights[i]).Select(i => terms[i]).FirstOrDefault();
    }

    private const double HeadingWeight = 3;
    private const double TitleWeight = 1.5;
    private const double LengthInfluence = 0.6;
    private const double Saturation = 1.2;

    // A word in few sections weighs more than one in many (inverse document frequency); always above zero.
    private static double Weight(int found, int count) => Math.Log(1 + (count - found + 0.5) / (found + 0.5));

    private static double Frequency(IEnumerable<string> words, string term) => words.Sum(word => MatchOf(word, term));

    /// <summary>
    /// How well a word in a text matches a searched word, 0 to 1: the same word, one that begins with it (<c>waybill</c>, <c>waybills</c>),
    /// another form of it (<c>moduler</c>, <c>modulen</c>), or a compound with it (<c>Treffen</c>, <c>Modultreffen</c>).
    /// </summary>
    private static double MatchOf(string word, string term)
    {
        if (word.Equals(term, StringComparison.OrdinalIgnoreCase)) return 1;
        if (term.Length < 3) return 0;
        if (term.Length == 3) return word.StartsWith(term, StringComparison.OrdinalIgnoreCase) ? 0.4 : 0; // "log" in "login", but also "add" in "address".
        if (word.StartsWith(term, StringComparison.OrdinalIgnoreCase)) return 0.9;
        var common = CommonPrefixLength(word, term);
        if (common >= 4 && term.Length - common <= term.Length / 3 && word.Length - common <= 5) return 0.7;
        return word.Contains(term, StringComparison.OrdinalIgnoreCase) ? 0.4 : 0;
    }

    private static int CommonPrefixLength(string a, string b)
    {
        var length = 0;
        while (length < a.Length && length < b.Length && char.ToUpperInvariant(a[length]) == char.ToUpperInvariant(b[length])) length++;
        return length;
    }

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordRegex();

    private static List<string> Words(string text) => [.. WordRegex().Matches(text).Select(m => m.Value)];

    private static string Language(string? language) => language.FullySupportedOrDefaultCulture().TwoLetterISOLanguageName;

    // The words to search for: at least two letters long, each once, at most MaxTerms; filler words only when there are no others.
    private static List<string> Terms(string? query, string language)
    {
        var words = Words(query ?? string.Empty).Where(w => w.Length >= 2).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var meaningful = words.Where(w => !ContentSearchStopWords.Contains(w, language)).ToList();
        return [.. (meaningful.Count > 0 ? meaningful : words).Take(MaxTerms)];
    }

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

    // About ExcerptLength characters of the text, from a little before the first word that matches the term, on one line.
    private static string Excerpt(string body, string? term)
    {
        var text = string.Join(' ', body.Split((char[])[' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries));
        var first = term is null ? 0 : WordRegex().Matches(text).FirstOrDefault(m => MatchOf(m.Value, term) > 0)?.Index ?? 0;
        var start = Math.Max(0, first - ExcerptLead);
        var length = Math.Min(ExcerptLength, text.Length - start);
        return $"{(start > 0 ? "…" : string.Empty)}{text.Substring(start, length)}{(start + length < text.Length ? "…" : string.Empty)}";
    }

    /// <summary>A section with how often each searched word is in it, and its length in words.</summary>
    private sealed record Section(ContentPage Page, string Heading, string Body, int Length, IReadOnlyList<TermFrequency> Frequencies);

    /// <summary>How often a searched word is in a section's heading, its page's title and its text; a weaker match counts less than one.</summary>
    private readonly record struct TermFrequency(double Heading, double Title, double Body)
    {
        public bool IsFound => Heading + Title + Body > 0;
    }
}

/// <summary>A public content page: its id (such as <c>Articles/FAQ</c>) and title.</summary>
public sealed record ContentPageInfo(string Id, string Title);

/// <summary>A public content page with its Markdown text.</summary>
public sealed record ContentPage(string Id, string Title, string Markdown);

/// <summary>A section of a public content page that matched a search: the page, the section's heading (none for text before the first heading) and an excerpt.</summary>
public sealed record ContentSearchHit(string PageId, string PageTitle, string? Section, string Excerpt);