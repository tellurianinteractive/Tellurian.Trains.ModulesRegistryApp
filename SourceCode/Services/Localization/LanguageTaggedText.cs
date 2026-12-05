using System.Globalization;
using System.Text.RegularExpressions;

namespace ModulesRegistry.Services.Localization;

/// <summary>
/// A text field in several languages: each language's text follows its tag, the two-letter code of one of <see cref="AppLanguages"/>
/// in brackets (<c>Entrance from the yard. [en] By the station [sv] Vid stationen</c>). Text before the first tag is shown in every
/// language; a bracketed code that isn't one of the app's languages is ordinary text.
/// </summary>
public static partial class LanguageTaggedText
{
    extension(string? text)
    {
        /// <summary>
        /// The text in the language of <paramref name="culture"/>: the text before the first tag, followed by the language's section, or
        /// else the English one, or else the first one. The whole text when it has no tags; null when that is empty.
        /// </summary>
        public string? InLanguage(CultureInfo culture)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var tags = LanguageTag().Matches(text).Where(m => IsLanguage(m.Groups[1].Value)).ToList();
            if (tags.Count == 0) return text.Trim();
            var common = text[..tags[0].Index].Trim();
            var sections = tags.Select((tag, i) => (
                Code: Code(tag.Groups[1].Value),
                Text: text[(tag.Index + tag.Length)..(i + 1 < tags.Count ? tags[i + 1].Index : text.Length)].Trim())).ToList();
            var section =
                sections.FirstOrDefault(s => s.Code == Code(culture.TwoLetterISOLanguageName)).Text ??
                sections.FirstOrDefault(s => s.Code == "en").Text ??
                sections[0].Text;
            return string.Join(" ", new[] { common, section }.Where(t => t.Length > 0)).OrNullIfEmpty;
        }

        /// <summary>The text in the current request's language (<see cref="InLanguage"/>).</summary>
        public string? InCurrentLanguage => text.InLanguage(CultureInfo.CurrentUICulture);
    }

    // Norwegian may be tagged with the language's code or with Bokmål's or Nynorsk's; the app's Norwegian is Bokmål.
    private static string Code(string code) => code.ToLowerInvariant() is "no" or "nn" ? "nb" : code.ToLowerInvariant();

    private static bool IsLanguage(string code) => AppLanguages.All.Any(l => l.TwoLetterCode == Code(code));

    [GeneratedRegex(@"\[([a-zA-Z]{2})\]")]
    private static partial Regex LanguageTag();
}