using ModulesRegistry.Resources;

namespace ModulesRegistry.Data;

/// <summary>
/// A person's food restrictions, stored as flags in <see cref="Person.FoodRestrictions"/> so they are remembered between meetings
/// and can be read in any language. The allergies are the 14 allergens that EU food law requires to be declared (tree nuts
/// and peanuts apart, and lactose apart from milk protein); then diets, and diabetes. Never change a value: it is stored.
/// The names are resource keys.
/// </summary>
[Flags]
public enum FoodRestrictions
{
    None = 0,
    GlutenFree = 1 << 0,
    LactoseFree = 1 << 1,
    MilkProteinFree = 1 << 2,
    EggFree = 1 << 3,
    TreeNutFree = 1 << 4,
    PeanutFree = 1 << 5,
    FishFree = 1 << 6,
    ShellfishFree = 1 << 7,
    MolluscFree = 1 << 8,
    SoyFree = 1 << 9,
    SesameFree = 1 << 10,
    CeleryFree = 1 << 11,
    MustardFree = 1 << 12,
    LupinFree = 1 << 13,
    SulphiteFree = 1 << 14,
    Vegetarian = 1 << 16,
    Vegan = 1 << 17,
    Pescetarian = 1 << 18,
    NoPork = 1 << 19,
    Halal = 1 << 20,
    Kosher = 1 << 21,
    Diabetic = 1 << 24,
}

public static class FoodRestrictionsExtensions
{
    extension(int value)
    {
        /// <summary>The food restrictions in a stored value, in the order of the enum; bits that are no restriction are ignored.</summary>
        public FoodRestrictions[] ToFoodRestrictions() =>
            [.. Enum.GetValues<FoodRestrictions>().Where(restriction => restriction != FoodRestrictions.None && (value & (int)restriction) == (int)restriction)];

        /// <summary>The food restrictions in a stored value, translated to the current UI language and separated by commas.</summary>
        public string ToFoodRestrictionsText() =>
            value.ToFoodRestrictions().ToLocalizedText();
    }

    extension(IEnumerable<string?> postedValues)
    {
        /// <summary>
        /// The value to store from the posted values of the checked checkboxes, each the number of one restriction; other values
        /// are ignored.
        /// </summary>
        public int ToFoodRestrictionsValue() =>
            postedValues
                .Select(value => int.TryParse(value, out var number) ? number : 0)
                .Where(number => number != 0 && Enum.IsDefined((FoodRestrictions)number))
                .Aggregate(0, (flags, number) => flags | number);
    }

    extension(IEnumerable<FoodRestrictions> restrictions)
    {
        /// <summary>The food restrictions translated to the current UI language and separated by commas.</summary>
        public string ToLocalizedText() =>
            string.Join(", ", restrictions.Select(restriction => AppTexts.Find(restriction.ToString()) ?? restriction.ToString()));
    }
}