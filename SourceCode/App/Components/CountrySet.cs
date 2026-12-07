namespace ModulesRegistry.Components;

/// <summary>
/// A named set of countries to filter on with one choice in <see cref="CountriesFilter"/>, such as Scandinavia. Add a set to
/// <see cref="All"/>, with its name as a key in Strings.resx.
/// </summary>
/// <param name="Name">The resource key of the set's name.</param>
/// <param name="IsoCodes">The countries' two-letter ISO codes.</param>
public sealed record CountrySet(string Name, string[] IsoCodes)
{
    public static readonly CountrySet Scandinavia = new(nameof(Scandinavia), ["DK", "NO", "SE"]);
    public static readonly CountrySet EasternEurope = new(nameof(EasternEurope), ["AT", "CZ", "HU", "PL", "SK"]);

    public static IReadOnlyList<CountrySet> All { get; } = [Scandinavia, EasternEurope];

    /// <summary>The ISO codes given, such as in the query string, trimmed and in capitals, without empty and duplicate ones.</summary>
    public static IReadOnlySet<string> Codes(IEnumerable<string?>? isoCodes) =>
        (isoCodes ?? []).Where(c => c.HasValue).Select(c => c!.Trim().ToUpperInvariant()).ToHashSet();

    /// <summary>Whether the codes are exactly the set's countries.</summary>
    public bool IsSameAs(IReadOnlySet<string> isoCodes) => isoCodes.SetEquals(IsoCodes);
}