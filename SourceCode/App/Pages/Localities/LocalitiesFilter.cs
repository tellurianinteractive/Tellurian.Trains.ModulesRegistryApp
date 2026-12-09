using ModulesRegistry.Data;

namespace ModulesRegistry.Pages.Localities;

/// <summary>
/// The localities list's filter, from the query string: <c>name</c> and <c>place</c>, each matching part of the locality's name or
/// place (<see cref="LocalityExtensions"/>, <c>Place</c>: the postal name and the city it is near), ignoring case.
/// </summary>
public class LocalitiesFilter
{
    public string? Name { get; set; }
    public string? Place { get; set; }

    public bool HasFilter => Name.HasValue || Place.HasValue;

    public IEnumerable<(Locality Locality, bool MayEdit)> Apply(IEnumerable<(Locality Locality, bool MayEdit)> localities) =>
        localities.Where(l => Matches(l.Locality.Name, Name) && Matches(l.Locality.Place, Place));

    static bool Matches(string? value, string? filter) =>
        filter.IsEmpty || value?.Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase) == true;
}