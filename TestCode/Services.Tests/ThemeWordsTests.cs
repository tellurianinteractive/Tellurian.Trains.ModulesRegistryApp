using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Services.Tests;

/// <summary>Finding alternative words for a theme in texts (<see cref="ThemeWords"/>), with excerpts that show them.</summary>
[TestClass]
public sealed class ThemeWordsTests
{
    [TestMethod]
    [DataRow("nebenbahn", "Eine kleine Nebenbahnstrecke", true, DisplayName = "Within a word, case ignored")]
    [DataRow("Epoche III", "In Epoche IIIb", true)]
    [DataRow("Epoche I", "In Epoche III", false, DisplayName = "Not in a higher Roman number")]
    [DataRow("Epoche I", "In Epoche I und II", true)]
    [DataRow("Epoche I", "Die Epoche ist offen", false, DisplayName = "Not the start of another word")]
    [DataRow("Ep. III", "H0-RE, Ep.III", true, DisplayName = "Spaces don't matter")]
    [DataRow("Epoche 1", "Epoche 12", false)]
    [DataRow("DR", "Die DR im Jahr 1970", true)]
    [DataRow("DR", "Drei Züge", false, DisplayName = "A short word stands alone")]
    [DataRow("C++ (x", "Text", false, DisplayName = "Not a pattern")]
    public void FindsAWord(string word, string text, bool isFound) => Assert.AreEqual(isFound, ThemeWords.From(word)!.Match([text]) is not null);

    [TestMethod]
    public void GivesTheWordsFoundInAnyOfTheTexts()
    {
        var match = ThemeWords.From("sidobana, Nebenbahn; Güterverkehr,nebenbahn,")!.Match([null, "Güterverkehr", "En sidobana i Småland"]);
        CollectionAssert.AreEqual(new[] { "sidobana", "Güterverkehr" }, match!.Words.ToArray());
        CollectionAssert.AreEqual(new[] { "En sidobana i Småland", "Güterverkehr" }, match.Excerpts.ToArray());
    }

    [TestMethod]
    public void AnExcerptHasWholeWordsAroundTheWordAndShowsSeveralWordsOnce()
    {
        var filler = string.Join(' ', Enumerable.Repeat("wort", 60));
        var match = ThemeWords.From("Nebenbahn, Epoche III")!.Match([$"{filler}\n\nNebenbahn in **Epoche III** {filler}"]);
        var excerpt = match!.Excerpts.Single();
        Assert.StartsWith("…wort ", excerpt);
        Assert.EndsWith(" wort…", excerpt);
        Assert.Contains("Nebenbahn in **Epoche III**", excerpt);
        Assert.IsLessThan(230, excerpt.Length);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(" , ;")]
    public void NoWords(string? text) => Assert.IsNull(ThemeWords.From(text));
}