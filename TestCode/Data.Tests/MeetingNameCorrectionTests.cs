namespace ModulesRegistry.Data.Extensions.Tests;

/// <summary>
/// A meeting's name without its city, venue, dates and year (<see cref="MeetingNameCorrection"/>). The names are from FREMO's
/// calendar, 2026-12-07.
/// </summary>
[TestClass]
public sealed class MeetingNameCorrectionTests
{
    [TestMethod]
    [DataRow("Vintertræf Givskud", "Givskud", "Givskud hallen", "Vintertræf")]
    [DataRow("Givskud: DIE BUNDESBAHNZEIT - 1981", "Givskud", "Givskud hallen", "DIE BUNDESBAHNZEIT - 1981")]
    [DataRow("22. FREMOdern Kolding", "Kolding", "PULZION (KFUM-Hallen)", "22. FREMOdern")]
    [DataRow("22. FREMOdern Kolding.", "Kolding", "PULZION (KFUM-Hallen)", "22. FREMOdern")]
    [DataRow("Fremo Regionaltreffen Mammendorf", "Mammendorf", "Mehrzweckhalle", "Fremo Regionaltreffen")]
    [DataRow("Frühjahrstreffen Spur 1 + 1e in Bad Wilsnack", "Bad Wilsnack", "Bad Wilsnack", "Frühjahrstreffen")]
    [DataRow("Frühjahrstreffen N-Re in Nidderau-Windecken", "Nidderau-Windecken", "Willi-Salzmann-Halle", "Frühjahrstreffen N-Re")]
    [DataRow("AmericaN in Fagerhult", "Fagerhult (Habo)", "Fagerhus", "AmericaN")]
    [DataRow("Nohfelden-Wolfersweiler: 20 Jahre SOUTHWEST DIVISION", "Nohfelden-Wolfersweiler", "Wolfersweiler-Mehrzweckhalle", "20 Jahre SOUTHWEST DIVISION")]
    [DataRow("Milevsko 2027 - Osteuropäisches FREMO-Treffen H0 und H0e", "Milevsko", "Sporthalle", "Osteuropäisches FREMO-Treffen")]
    [DataRow("Regionaltreffen LIPNO near LESZNO H0-RE", "64-111 Lipno", "Gminny Osrodek Kultury w Lipnie", "Regionaltreffen near LESZNO H0-RE")]
    [DataRow("0 Basteltreffen im Bahnhof Hattorf am Harz", "Hattorf am Harz", "Bahnhof Hattorf am Harz", "Basteltreffen")]
    public void TheCityAndVenueAreRemoved(string name, string city, string venue, string expected) =>
        Assert.AreEqual(expected, name.AsCorrectedMeetingName(Start, End, city, venue).Name);

    [TestMethod]
    [DataRow("FREMO:87 Niederlande Treffen Lichtenvoorde 2027", "Lichtenvoorde", "FREMO:87 Niederlande Treffen")]
    [DataRow("H0ellenfahrt 2027 Haag", "Haag", "H0ellenfahrt")]
    [DataRow("Laagendalbanen -27", "Lierskogen", "Laagendalbanen")]
    [DataRow("Nordic Fremo Convention 2027", "Ängelholm", "Nordic Fremo Convention")]
    [DataRow("12. Pfälzisches PuKo Modultreffen Pfingsten 2027", "Otterbach", "12. Pfälzisches PuKo Modultreffen Pfingsten")]
    [DataRow("Nedenestreffet 2027 / Arendals meeting", "Nedenes", "Nedenestreffet / Arendals meeting")]
    [DataRow("11.  Localbahn Treffen Österreich 22.4.2027 bis 25.4.27", "Schönau", "11. Localbahn Treffen Österreich")]
    [DataRow("18. Basteltreffen am 16. Januar", "Amersfoort", "18. Basteltreffen")]
    [DataRow("Knutseltreffen 16 januari 2027", "Amersfoort", "Knutseltreffen")]
    [DataRow("Vintermøde marts", "Kolding", "Vintermøde")]
    [DataRow("Oliebollen XL 2026 goes Heavy Metal!", "Andijk", "Oliebollen XL goes Heavy Metal!")]
    [DataRow("Lichtenvoorde XXL 2028", "Haag", "Lichtenvoorde XXL")]
    public void DatesMonthsAndTheMeetingsYearAreRemoved(string name, string city, string expected) =>
        Assert.AreEqual(expected, name.AsCorrectedMeetingName(Start, End, city).Name);

    [TestMethod]
    [DataRow("Zwischen den Meeren im Jahr 1967", "Zwischen den Meeren im Jahr 1967")]
    [DataRow("140 Jahre Reinheim-Reichelsheimer Eisenbahn", "140 Jahre Reinheim-Reichelsheimer Eisenbahn")]
    [DataRow("internationales Treffen Epoche 3/4", "Internationales Treffen Epoche 3/4")]
    [DataRow("6. Kieler Modultreffen: Modern-Modern", "6. Kieler Modultreffen: Modern-Modern")]
    [DataRow("Grimslövsträffen", "Grimslövsträffen")]
    [DataRow("Regionaltreffen Rhein-Main", "Regionaltreffen Rhein-Main")]
    public void OtherYearsNumbersAndWordsContainingThePlaceAreKept(string name, string expected) =>
        Assert.AreEqual(expected, name.AsCorrectedMeetingName(Start, End, "Kiel", "Grimslöv", "Reichelsheim", "Mainz").Name);

    [TestMethod]
    [DataRow("9. FREMO-USA-Wintertreffen Süd (H0 und N) mit H0fine", "9. FREMO-USA-Wintertreffen Süd mit H0fine", "H0,N")]
    [DataRow("North American Meeting, HO Scale", "North American Meeting", "H0")]
    [DataRow("10th international N-scale convention Prague", "10th international convention Prague", "N")]
    [DataRow("TT NHK-Treffen Epoche 2", "NHK-Treffen Epoche 2", "TT")]
    [DataRow("Sommertreffen Spur 1 + 1e", "Sommertreffen", "I,1e")]
    [DataRow("Sommertreffen Steiermark (H0 und H0e)", "Sommertreffen Steiermark", "H0,H0e")]
    [DataRow("0 Basteltreffen", "Basteltreffen", "0")]
    [DataRow("Vintermodulträff (H0 2R)", "Vintermodulträff (2R)", "H0")]
    [DataRow("Treffen in H0", "Treffen", "H0")]
    public void ScalesMoveOutOfTheName(string name, string expectedName, string expectedScales)
    {
        var corrected = name.AsCorrectedMeetingName(Start, End, "Kolding");
        Assert.AreEqual(expectedName, corrected.Name);
        CollectionAssert.AreEqual(expectedScales.Split(','), corrected.Scales.ToArray());
    }

    [TestMethod]
    [DataRow("Regionaltreffen H0-RE")]
    [DataRow("Pfingstfahren Rodgau H0 RE Epoche III")]
    [DataRow("Norddeutsches H0fine-Treffen")]
    [DataRow("Bassumer Spur-0-Treffen")]
    [DataRow("2. Epoche-I-Treffen")]
    [DataRow("Frühjahrstreffen N-Re")]
    [DataRow("Treffen Epoche I und II")]
    [DataRow("Teil 1 der Serie")]
    public void ScalesInAModuleStandardOrAWordAndLoneNumbersStay(string name)
    {
        var corrected = name.AsCorrectedMeetingName(Start, End, "Kolding");
        Assert.AreEqual(name, corrected.Name);
        Assert.IsEmpty(corrected.Scales);
    }

    [TestMethod]
    public void AScaleAloneStays() =>
        Assert.AreEqual("H0", "H0 2027".AsCorrectedMeetingName(Start, End, "Kolding").Name);

    [TestMethod]
    public void CorrectInputMovesTheScalesToTheirField()
    {
        var meeting = new Meeting { Name = "Treffen (H0 und N)", CityName = "Kolding", Scales = "N, TT", StartDate = Start, EndDate = End };
        meeting.CorrectInput();
        Assert.AreEqual("Treffen", meeting.Name);
        Assert.AreEqual("N, TT, H0", meeting.Scales, "Each scale once, the earlier first.");
    }

    [TestMethod]
    public void TheLayoutsScalesAreShownInsteadOfTheText()
    {
        var meeting = new Meeting { Scales = "N" };
        Assert.AreEqual("N", meeting.DisplayedScales);
        meeting.Layouts.Add(new Layout { PrimaryModuleStandard = new ModuleStandard { Scale = new Scale { ShortName = "H0" } } });
        Assert.AreEqual("H0", meeting.DisplayedScales);
    }

    [TestMethod]
    public void ThePlaceIsKeptWhenTooLittleWouldRemain()
    {
        Assert.AreEqual("Lichtenvoorde XXL", "Lichtenvoorde XXL 2027".AsCorrectedMeetingName(Start, End, "Lichtenvoorde").Name);
        Assert.AreEqual("Kolding", "Kolding".AsCorrectedMeetingName(Start, End, "Kolding").Name);
    }

    [TestMethod]
    public void ANameThatIsOnlyADateIsLeftAsItIs() =>
        Assert.AreEqual("2027", "2027".AsCorrectedMeetingName(Start, End, "Kolding").Name);

    [TestMethod]
    public void TheVenuesNearCityIsRemovedToo() =>
        Assert.AreEqual("6. Modultreffen", "6. Modultreffen in Kiel".AsCorrectedMeetingName(Start, End, "Schilksee", "Vaasahalle", "Kiel").Name);

    [TestMethod]
    public void TheFirstLetterBecomesACapital() =>
        Assert.AreEqual("Oliebollen XL, heavy metal", "Andijk: oliebollen XL, heavy metal".AsCorrectedMeetingName(Start, End, "Andijk").Name);

    [TestMethod]
    public void CorrectInputCleansTheName()
    {
        var meeting = new Meeting { Name = "Vintertræf Givskud 2027", CityName = "givskud", StartDate = Start, EndDate = End };
        meeting.CorrectInput();
        Assert.AreEqual("Vintertræf", meeting.Name);
        Assert.AreEqual("Givskud", meeting.CityName);
    }

    private static readonly DateTime Start = new(2027, 4, 22);
    private static readonly DateTime End = new(2027, 4, 25);
}
