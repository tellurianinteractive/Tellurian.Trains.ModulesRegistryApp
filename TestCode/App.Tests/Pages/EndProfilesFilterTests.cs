using ModulesRegistry.Data;
using ModulesRegistry.Pages.ModuleStandards;

namespace ModulesRegistry.AppTests.Pages;

/// <summary>The module end profiles list's filter from the query string.</summary>
[TestClass]
public sealed class EndProfilesFilterTests
{
    private static readonly Scale H0 = new() { Id = 1, ShortName = "H0", Denominator = 87 };
    private static readonly Scale N = new() { Id = 2, ShortName = "N", Denominator = 160 };
    private static readonly ModuleStandard Fremo = new() { Id = 1, ShortName = "FREMO H0" };
    private static readonly ModuleEndProfile H0Re = new() { Id = 1, Scale = H0, ModuleStandard = Fremo, Designation = "H0-RE" };
    private static readonly ModuleEndProfile H0Fine = new() { Id = 2, Scale = H0, ModuleStandard = Fremo, Designation = "H0 Fine" };
    private static readonly ModuleEndProfile NWithoutStandard = new() { Id = 3, Scale = N, ModuleStandard = null!, Designation = "N-RE" };
    private static readonly ModuleEndProfile[] All = [H0Re, H0Fine, NWithoutStandard];

    [TestMethod]
    public void NoFilterGivesAll()
    {
        var filter = new EndProfilesFilter { Scale = " ", Standard = null, Designation = "" };

        Assert.IsFalse(filter.HasFilter);
        CollectionAssert.AreEqual(All, filter.Apply(All).ToArray());
    }

    [TestMethod]
    public void ScaleMatchesNameOrRatio()
    {
        CollectionAssert.AreEqual(new[] { H0Re, H0Fine }, new EndProfilesFilter { Scale = "h0" }.Apply(All).ToArray());
        CollectionAssert.AreEqual(new[] { NWithoutStandard }, new EndProfilesFilter { Scale = "160" }.Apply(All).ToArray());
    }

    [TestMethod]
    public void DesignationMatchesAnyPartIgnoringCase()
    {
        CollectionAssert.AreEqual(new[] { H0Re, NWithoutStandard }, new EndProfilesFilter { Designation = " -re " }.Apply(All).ToArray());
    }

    [TestMethod]
    public void EndProfileWithoutStandardDoesNotMatchAStandardFilter()
    {
        CollectionAssert.AreEqual(new[] { H0Re, H0Fine }, new EndProfilesFilter { Standard = "fremo" }.Apply(All).ToArray());
    }

    [TestMethod]
    public void AllFieldsMustMatch()
    {
        CollectionAssert.AreEqual(new[] { H0Re }, new EndProfilesFilter { Scale = "H0", Designation = "RE" }.Apply(All).ToArray());
        Assert.IsEmpty(new EndProfilesFilter { Scale = "N", Standard = "FREMO" }.Apply(All));
    }
}