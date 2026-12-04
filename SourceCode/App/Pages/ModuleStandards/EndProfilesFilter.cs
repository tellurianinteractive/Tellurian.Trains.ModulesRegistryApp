using ModulesRegistry.Data;

namespace ModulesRegistry.Pages.ModuleStandards;

/// <summary>
/// The filter of the module end profiles list, from the query string: <c>scale</c>, <c>standard</c> and <c>designation</c>.
/// Each matches part of the text the list shows, ignoring case, so the scale matches both its name and its ratio (for example "87").
/// </summary>
public sealed class EndProfilesFilter
{
    public const string ScaleName = "scale";
    public const string StandardName = "standard";
    public const string DesignationName = "designation";

    public string? Scale { get; init; }
    public string? Standard { get; init; }
    public string? Designation { get; init; }

    public bool HasFilter => Scale.HasValue || Standard.HasValue || Designation.HasValue;

    public IEnumerable<ModuleEndProfile> Apply(IEnumerable<ModuleEndProfile> endProfiles) =>
        endProfiles.Where(p =>
            Matches(p.Scale.Display(), Scale) &&
            Matches(p.ModuleStandard?.ShortName, Standard) &&
            Matches(p.Designation, Designation));

    // An end profile without the value doesn't match a filter on it.
    private static bool Matches(string? value, string? filter) =>
        filter.IsEmpty || value?.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase) == true;
}