using Microsoft.VisualStudio.TestTools.UnitTesting;
using static ModulesRegistry.Resources.Strings;

namespace ModulesRegistry.Data.Tests;

[TestClass]
public class ModuleDescriptionTests
{
    [TestMethod]
    public void ZeroAngleIsStraightWithoutAngle()
    {
        var module = new Module { Angle = 0, Straight = 900, NumberOfThroughTracks = 1 };
        var description = module.Description().Value;
        Assert.Contains(Straight, description);
        Assert.DoesNotContain(Curve, description);
        Assert.DoesNotContain("º", description);
        Assert.Contains("900mm", description);
    }

    [TestMethod]
    public void CurveHasAngle()
    {
        var module = new Module { Angle = 15, Radius = 2000, NumberOfThroughTracks = 1 };
        var description = module.Description().Value;
        Assert.Contains(Curve, description);
        Assert.Contains("15º", description);
    }
}