using System.Globalization;

namespace ModulesRegistry.Data.Tests;

/// <summary>A meeting's venue as lists show it: from the registered venue when one is chosen, else as written for the meeting.</summary>
[TestClass]
public sealed class MeetingVenueExtensionsTests
{
    [TestMethod]
    public void FromTheRegisteredVenue()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        var meeting = new Meeting
        {
            CityName = "Fagerås nära Kil", VenueName = "Hallen",
            VenueLocality = new Locality { Name = "Folkets hus", PostalName = "Fagerås", NearCityName = "Kil", Latitude = 59.5m, Longitude = 13.3m },
        };

        Assert.AreEqual("Folkets hus", meeting.DisplayedVenueName);
        Assert.AreEqual("Fagerås bei Kil", meeting.DisplayedCityName, "In the current language.");
        Assert.AreEqual(new GeoCoordinates(59.5m, 13.3m), meeting.VenueCoordinates);
    }

    [TestMethod]
    public void AsWrittenWithoutARegisteredVenue()
    {
        var meeting = new Meeting { CityName = "Karlstad", VenueName = "Hallen" };

        Assert.AreEqual("Hallen", meeting.DisplayedVenueName);
        Assert.AreEqual("Karlstad", meeting.DisplayedCityName);
        Assert.IsNull(meeting.VenueCoordinates);
    }

    [TestMethod]
    public void WithTheNearbyCityWithoutARegisteredVenue()
    {
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        var meeting = new Meeting { CityName = "Schilksee", NearCityName = "Kiel" };

        Assert.AreEqual("Schilksee bei Kiel", meeting.DisplayedCityName);
    }

    [TestMethod]
    public void NoPositionWhenTheVenueHasNone() =>
        Assert.IsNull(new Meeting { VenueLocality = new Locality { Name = "Hallen", PostalName = "Karlstad" } }.VenueCoordinates);
}