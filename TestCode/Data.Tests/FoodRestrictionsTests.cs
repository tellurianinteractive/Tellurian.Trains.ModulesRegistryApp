using ModulesRegistry.Resources;
using System.Globalization;

namespace ModulesRegistry.Data.Tests;

/// <summary>
/// A person's food restrictions are stored as an integer of flags and shown as a comma separated list in the reader's language.
/// </summary>
[TestClass]
public sealed class FoodRestrictionsTests
{
    private const int GlutenFreeVeganDiabetic = (int)(FoodRestrictions.GlutenFree | FoodRestrictions.Vegan | FoodRestrictions.Diabetic);

    [TestMethod]
    public void NoRestrictionsGiveAnEmptyArrayAndText()
    {
        Assert.IsEmpty(0.ToFoodRestrictions());
        Assert.AreEqual(string.Empty, 0.ToFoodRestrictionsText());
    }

    [TestMethod]
    public void AStoredValueGivesItsRestrictionsInTheOrderOfTheEnum()
    {
        CollectionAssert.AreEqual(
            new[] { FoodRestrictions.GlutenFree, FoodRestrictions.Vegan, FoodRestrictions.Diabetic },
            GlutenFreeVeganDiabetic.ToFoodRestrictions());
    }

    [TestMethod]
    public void BitsThatAreNoRestrictionAreIgnored()
    {
        CollectionAssert.AreEqual(new[] { FoodRestrictions.EggFree }, ((int)FoodRestrictions.EggFree | 1 << 15 | 1 << 30).ToFoodRestrictions());
    }

    [TestMethod]
    public void ThePostedValuesAreCombined() =>
        Assert.AreEqual(
            (int)(FoodRestrictions.EggFree | FoodRestrictions.Kosher),
            new[] { $"{(int)FoodRestrictions.EggFree}", $"{(int)FoodRestrictions.Kosher}", $"{(int)FoodRestrictions.Kosher}" }.ToFoodRestrictionsValue());

    [TestMethod]
    public void PostedValuesThatAreNoRestrictionAreIgnored()
    {
        Assert.AreEqual((int)FoodRestrictions.Vegan, new[] { "x", null, "0", "3", $"{1 << 15}", "-1", $"{(int)FoodRestrictions.Vegan}" }.ToFoodRestrictionsValue());
        Assert.AreEqual(0, Array.Empty<string?>().ToFoodRestrictionsValue(), "No checked box gives no restrictions.");
    }

    [TestMethod]
    [DataRow("en-GB", "Gluten-free, Vegan, Diabetic")]
    [DataRow("sv-SE", "Glutenfri, Vegansk, Diabetiker")]
    [DataRow("de-DE", "Glutenfrei, Vegan, Diabetiker")]
    public void TheRestrictionsAreShownInTheReadersLanguage(string culture, string expected)
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo(culture);
        Assert.AreEqual(expected, GlutenFreeVeganDiabetic.ToFoodRestrictionsText());
    }

    [TestMethod]
    [DataRow("en")]
    [DataRow("de")]
    [DataRow("da")]
    [DataRow("sv")]
    [DataRow("nb")]
    public void EveryRestrictionIsTranslated(string language)
    {
        var culture = new CultureInfo(language);
        var english = new CultureInfo("en");
        foreach (var restriction in Enum.GetValues<FoodRestrictions>().Where(restriction => restriction != FoodRestrictions.None))
        {
            var text = AppTexts.Find(restriction.ToString(), culture);
            Assert.IsFalse(string.IsNullOrWhiteSpace(text), $"{restriction} has no text.");
            if (language != "en" && restriction is not (FoodRestrictions.Vegan or FoodRestrictions.Halal or FoodRestrictions.Kosher or FoodRestrictions.Pescetarian))
                Assert.AreNotEqual(AppTexts.Find(restriction.ToString(), english), text, $"{restriction} is not translated to {language}.");
        }
    }
}