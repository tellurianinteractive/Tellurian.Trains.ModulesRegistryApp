using System.Text.RegularExpressions;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// Alternative words for a theme, separated by commas ("Nebenbahn, sidobana, Epoche III"), looked for in the meetings' texts.
/// </summary>
/// <remarks>
/// A word is also found within another ("bahn" in "Kleinbahnen"), except that one of at most three characters, such as DR or N, must
/// stand alone, and that one ending with a number isn't found in a higher one ("Epoche I" in "Epoche III", "Ep. 1" in "Ep. 12"). Case
/// and spaces within a word don't matter ("Ep.III" and "Ep. III").
/// </remarks>
public sealed partial class ThemeWords
{
    public const int MaxExcerpts = 3;
    private const int LongestWordStandingAlone = 3;
    private const int ExcerptMargin = 100;

    private readonly IReadOnlyList<(string Word, Regex Pattern)> _words;

    private ThemeWords(IReadOnlyList<(string, Regex)> words) => _words = words;

    /// <summary>The words of the text; null when it has none.</summary>
    public static ThemeWords? From(string? text)
    {
        var words = (text ?? string.Empty)
            .Split([',', ';', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Any(char.IsLetterOrDigit))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(w => (w, Pattern(w)))
            .ToList();
        return words.Count == 0 ? null : new(words);
    }

    /// <summary>The words found in any of the texts, with short excerpts that show them; null when none is found.</summary>
    public ThemeMatch? Match(IEnumerable<string?> texts)
    {
        var searched = texts.Where(t => t.HasValue).Select(t => WhiteSpacePattern().Replace(t!, " ").Trim()).ToList();
        List<string> found = [];
        List<string> excerpts = [];
        foreach (var (word, pattern) in _words)
        {
            var match = searched.Select(t => (Text: t, Match: pattern.Match(t))).FirstOrDefault(m => m.Match.Success);
            if (match.Text is null) continue;
            found.Add(word);
            if (excerpts.Count < MaxExcerpts && !excerpts.Any(e => pattern.IsMatch(e))) excerpts.Add(Excerpt(match.Text, match.Match));
        }
        return found.Count == 0 ? null : new(found, excerpts);
    }

    private static Regex Pattern(string word)
    {
        var pattern = string.Join(@"\s*", WhiteSpacePattern().Split(word).Select(Regex.Escape));
        if (word.Length <= LongestWordStandingAlone) pattern = $@"(?<![\p{{L}}\d]){pattern}(?![\p{{L}}\d])";
        else if (char.IsAsciiDigit(word[^1])) pattern = $@"{pattern}(?!\d)";
        else if (RomanNumberPattern().IsMatch(word)) pattern = $@"{pattern}(?![IVX]|\p{{L}}{{2}})"; // IIIb, but not "Epoche ist" for I.
        return new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    // Whole words around the match.
    private static string Excerpt(string text, Match match)
    {
        var start = Math.Max(0, match.Index - ExcerptMargin);
        if (start > 0 && text.IndexOf(' ', start, match.Index - start) is >= 0 and var next) start = next + 1;
        var end = Math.Min(text.Length, match.Index + match.Length + ExcerptMargin);
        if (end < text.Length && text.LastIndexOf(' ', end, end - match.Index - match.Length) is >= 0 and var previous) end = previous;
        return $"{(start > 0 ? "…" : string.Empty)}{text[start..end]}{(end < text.Length ? "…" : string.Empty)}";
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpacePattern();

    [GeneratedRegex(@"[\s.][IVX]+$", RegexOptions.IgnoreCase)]
    private static partial Regex RomanNumberPattern();
}

/// <summary>The words for a theme that a meeting's texts have, and short excerpts of the texts with them.</summary>
public sealed record ThemeMatch(IReadOnlyList<string> Words, IReadOnlyList<string> Excerpts);