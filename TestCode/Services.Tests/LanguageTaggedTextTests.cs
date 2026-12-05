using ModulesRegistry.Data;
using ModulesRegistry.Services.Localization;
using System.Globalization;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// A text in several languages, each after its language tag (<see cref="LanguageTaggedText"/>): the reader's language, or else English,
/// or else the first one, with the text before the first tag in every language. Also a locality's place with the city it is near.
/// </summary>
[TestClass]
public sealed class LanguageTaggedTextTests
{
    private const string Text = "Parking at the entrance. [sv] Lastkaj på baksidan [en] Loading dock at the back [de] Laderampe hinten";

    [TestMethod]
    [DataRow("sv-SE", "Parking at the entrance. Lastkaj på baksidan")]
    [DataRow("de-DE", "Parking at the entrance. Laderampe hinten")]
    [DataRow("da-DK", "Parking at the entrance. Loading dock at the back", DisplayName = "English when the language has none")]
    public void TheTextInTheLanguage(string culture, string expected) =>
        Assert.AreEqual(expected, Text.InLanguage(new CultureInfo(culture)));

    [TestMethod]
    public void TheFirstWhenNeitherTheLanguageNorEnglish() =>
        Assert.AreEqual("Lastkaj på baksidan", "[sv] Lastkaj på baksidan [da] Læsserampe bagved".InLanguage(new CultureInfo("de-DE")));

    [TestMethod]
    [DataRow("nb-NO")]
    [DataRow("nn-NO")]
    public void NorwegianTaggedAsNoIsBokmål(string culture) =>
        Assert.AreEqual("Inngang bak", "[en] Entrance at the back [no] Inngang bak".InLanguage(new CultureInfo(culture)));

    [TestMethod]
    public void TagsAreCaseInsensitive() =>
        Assert.AreEqual("Ingång bak", "[EN] Entrance at the back [SV] Ingång bak".InLanguage(new CultureInfo("sv-SE")));

    [TestMethod]
    public void WithoutTagsTheWholeText() =>
        Assert.AreEqual("Lastkaj på baksidan", " Lastkaj på baksidan ".InLanguage(new CultureInfo("de-DE")));

    [TestMethod]
    public void AnUnknownCodeIsOrdinaryText() =>
        Assert.AreEqual("Hall [xx] 2", "[en] Hall [xx] 2 [sv] Hall 2".InLanguage(new CultureInfo("en-GB")));

    [TestMethod]
    [DataRow(null)]
    [DataRow(" ")]
    [DataRow("[sv] ")]
    public void NothingWhenEmpty(string? text) =>
        Assert.IsNull(text.InLanguage(new CultureInfo("sv-SE")));

    [TestMethod]
    public void ThePlaceWithTheCityItIsNear()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
        var locality = new Locality { StreetAddress = "Byvägen 1", PostalCode = "665 91", PostalName = "Fagerås", NearCityName = "Kil" };

        Assert.AreEqual("Fagerås nära Kil", locality.Place);
        Assert.AreEqual("Byvägen 1, 665 91 Fagerås, nära Kil", locality.FullAddressWithNearCity);
        Assert.AreEqual("Byvägen 1, 665 91 Fagerås", locality.FullAddress, "The postal address, without the city nearby.");
        Assert.AreEqual("Fagerås", new Locality { PostalName = "Fagerås" }.Place);
    }
}
