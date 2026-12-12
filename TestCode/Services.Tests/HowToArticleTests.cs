using System.Globalization;
using System.Text.RegularExpressions;
using ModulesRegistry.Resources;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// The article "How do I...?" names menu choices, buttons and fields in bold. They must be the app's own texts in the same
/// language, so a changed label is also changed in the article, and every language must have the same tasks and steps.
/// </summary>
[TestClass]
public sealed partial class HowToArticleTests
{
    [GeneratedRegex(@"\*\*(?<label>[^*]+)\*\*")]
    private static partial Regex BoldRegex();

    [TestMethod]
    [DataRow("en")]
    [DataRow("de")]
    [DataRow("da")]
    [DataRow("sv")]
    [DataRow("nb")]
    public void BoldNamesAreTheTextsOfTheApp(string language)
    {
        var texts = Texts(language).Select(t => t.Value).ToHashSet(StringComparer.Ordinal);

        var unknown = Labels(language).Where(label => !texts.Contains(label)).Distinct().ToList();

        Assert.IsEmpty(unknown, $"Not texts in the app: {string.Join(", ", unknown)}");
    }

    [TestMethod]
    [DataRow("de")]
    [DataRow("da")]
    [DataRow("sv")]
    [DataRow("nb")]
    public void TranslationHasTheSameTasksAndSteps(string language)
    {
        Assert.AreEqual(Structure("en"), Structure(language));
        Assert.HasCount(Labels("en").Count, Labels(language));
    }

    // The kind of each line: a heading, a step or other text.
    private static string Structure(string language) =>
        string.Join('\n', Article(language).Split('\n').Select(line => line.StartsWith('#') ? "heading" : line.Length > 0 && char.IsAsciiDigit(line[0]) ? line[..2] : line.Trim().Length > 0 ? "text" : ""));

    // The labels after the introduction, which shows how names are written.
    private static List<string> Labels(string language)
    {
        var article = Article(language);
        return [.. BoldRegex().Matches(article[article.IndexOf("###", StringComparison.Ordinal)..]).Select(m => m.Groups["label"].Value)];
    }

    private static string Article(string language) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Content", "Markdown", "Articles", language == "en" ? "HowTo.md" : $"HowTo.{language}.md")).ReplaceLineEndings("\n");

    private static IEnumerable<(string Key, string Value)> Texts(string language)
    {
        var culture = language == "en" ? CultureInfo.InvariantCulture : new CultureInfo(language);
        foreach (System.Collections.DictionaryEntry entry in Strings.ResourceManager.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!)
            if (entry.Value is string value) yield return ((string)entry.Key, value);
    }
}
