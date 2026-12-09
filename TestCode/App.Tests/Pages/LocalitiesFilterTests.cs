using ModulesRegistry.Data;
using ModulesRegistry.Pages.Localities;

namespace ModulesRegistry.AppTests.Pages;

/// <summary>The localities list's filter from the query string: name and place.</summary>
[TestClass]
public sealed class LocalitiesFilterTests
{
    private static readonly Locality ClubRoom = new() { Id = 1, Name = "Klubblokalen", PostalName = "Fagerås", NearCityName = "Kil" };
    private static readonly Locality SportsHall = new() { Id = 2, Name = "Sporthallen", PostalName = "Värnamo" };
    private static readonly (Locality Locality, bool MayEdit)[] All = [(ClubRoom, true), (SportsHall, false)];

    private static Locality[] Apply(LocalitiesFilter filter) => [.. filter.Apply(All).Select(l => l.Locality)];

    [TestMethod]
    public void NoFilterGivesAll()
    {
        var filter = new LocalitiesFilter { Name = " ", Place = null };

        Assert.IsFalse(filter.HasFilter);
        CollectionAssert.AreEqual(new[] { ClubRoom, SportsHall }, Apply(filter));
    }

    [TestMethod]
    public void EachFieldMatchesPartOfItsValueIgnoringCase()
    {
        CollectionAssert.AreEqual(new[] { SportsHall }, Apply(new LocalitiesFilter { Name = "SPORT" }));
        CollectionAssert.AreEqual(new[] { SportsHall }, Apply(new LocalitiesFilter { Place = "värn" }));
        CollectionAssert.AreEqual(new[] { ClubRoom }, Apply(new LocalitiesFilter { Place = "kil" }), "The city it is near is part of the place.");
        Assert.IsEmpty(Apply(new LocalitiesFilter { Name = "Sport", Place = "Fager" }));
    }
}