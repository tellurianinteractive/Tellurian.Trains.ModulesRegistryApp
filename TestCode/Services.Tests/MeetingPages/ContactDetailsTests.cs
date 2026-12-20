using ModulesRegistry.Services.MeetingPages;

namespace ModulesRegistry.Services.Tests.MeetingPages;

/// <summary>Email addresses and phone numbers are removed from the texts of external pages (<see cref="ContactDetails"/>), dates and years are not.</summary>
[TestClass]
public sealed class ContactDetailsTests
{
    [TestMethod]
    [DataRow("anna.example@example.com")]
    [DataRow("anna(at)example.com")]
    [DataRow("anna [at] example [dot] com")]
    [DataRow("+49 (0)170 0000000")]
    [DataRow("0049 170 0000000")]
    [DataRow("0170/0000000")]
    [DataRow("070-000 00 00")]
    [DataRow("(0800) 00 00 00")]
    [DataRow("01700000000")]
    public void ContactDetailsAreRemoved(string contact) =>
        Assert.AreEqual($"Anmeldung: {ContactDetails.Removed}, danke.", $"Anmeldung: {contact}, danke.".WithoutContactDetails);

    [TestMethod]
    public void ANumberAfterAWordForTelephoneIsRemoved() =>
        Assert.AreEqual($"Tel: {ContactDetails.Removed}", "Tel: 75 00 00 00".WithoutContactDetails);

    [TestMethod]
    [DataRow("Die Zeit zwischen 1965 und 1970, 1965-1970, 1965/66")]
    [DataRow("05.02.–08.02.2027, 2027-03-04, 05-08 2027, 4/3 till 7/3 kl 15.00")]
    [DataRow("Baureihe 050 und 01 1066, Wagen 0800, 350 kr, Spur 0, 1:87, 14,8 und 14,9 mm")]
    [DataRow("https://example.com/viewtopic.php?t=0123456789")]
    public void DatesYearsAndOtherNumbersAreKept(string text) => Assert.AreEqual(text, text.WithoutContactDetails);
}