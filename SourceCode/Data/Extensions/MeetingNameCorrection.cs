using System.Text.RegularExpressions;

namespace ModulesRegistry.Data.Extensions;

/// <summary>
/// A meeting's name without what the meeting says elsewhere: its city and venue (with a preposition before them, "in Bad
/// Wilsnack"), dates and months, the meeting's year with the years before and after ("2027", "-27"), and scales ("(H0 und N)",
/// "HO Scale", "Spur 1 + 1e"), which are given back for <see cref="Meeting.Scales"/>. Years further away are kept, since they are a
/// period of railway history ("Die Bundesbahnzeit - 1981"), and so are scales in a module standard or a word ("H0-RE", "H0fine").
/// The rest keeps its letters as typed, with an initial capital. When too little would remain ("Lichtenvoorde XXL 2028"), the places
/// and scales are kept; when only a date would remain, the name is left as it is.
/// </summary>
public static partial class MeetingNameCorrection
{
    private const char Removed = '\u0001';
    private const int FewestRemainingLetters = 5;
    private const int ShortestPlace = 3;
    private const string ScaleSeparator = ", ";

    private static readonly string[] MonthNames =
    [
        // English, German, Dutch, Danish, Norwegian, Swedish, French, Italian, Polish, Czech, Hungarian.
        "january", "february", "march", "april", "may", "june", "july", "august", "september", "october", "november", "december",
        "januar", "jänner", "februar", "märz", "mai", "juni", "juli", "oktober", "dezember",
        "januari", "februari", "maart", "mei", "augustus",
        "marts", "maj", "mars", "desember", "augusti",
        "janvier", "février", "avril", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre",
        "gennaio", "febbraio", "marzo", "aprile", "maggio", "giugno", "luglio", "agosto", "settembre", "ottobre", "dicembre",
        "styczeń", "stycznia", "luty", "lutego", "marzec", "marca", "kwiecień", "kwietnia", "maja", "czerwiec", "czerwca", "lipiec", "lipca",
        "sierpień", "sierpnia", "wrzesień", "września", "październik", "października", "listopad", "listopada", "grudzień", "grudnia",
        "leden", "únor", "březen", "duben", "květen", "červen", "červenec", "srpen", "září", "říjen", "prosinec",
        "január", "február", "március", "április", "május", "június", "július", "augusztus", "szeptember", "október",
    ];

    // Words that only tie a place, a date or a scale to the name: "in Kolding", "am 3. März".
    private static readonly string[] Prepositions =
        ["in", "im", "i", "bei", "near", "nahe", "nær", "nära", "ved", "vid", "på", "op", "te", "à", "a", "en", "w", "we", "am", "vom", "von", "den", "the", "on", "at"];

    // 22.4.2027, 25.4.27, 28.12., 2027-04-22.
    private const string DatePart = @"(?:\d{1,2}\.\s?\d{1,2}\.(?:\s?\d{4}|\d{2}(?!\d))?|\d{4}-\d{2}-\d{2})";

    private static readonly string MonthPart = $@"(?:\d{{1,2}}\.?\s*)?(?:{string.Join('|', MonthNames.Select(Regex.Escape))})\.?(?:\s*\d{{4}})?";

    private static readonly Regex DatePattern = new(
        $@"(?<!\p{{L}}|\d)(?:{DatePart}|{MonthPart})(?:\s*(?:-|–|bis|till|til|to|tot|t/m|au|al)\s*(?:{DatePart}|{MonthPart}))?(?!\p{{L}}|\d)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    extension(string? name)
    {
        /// <summary>The name without <paramref name="places"/>, dates, months, the meeting's year and scales, with an initial capital.</summary>
        /// <param name="places">The meeting's city, venue and the city its venue is near; a postal code before a city is ignored.</param>
        public CorrectedMeetingName AsCorrectedMeetingName(DateTime startDate, DateTime endDate, params IEnumerable<string?> places)
        {
            var original = (name ?? string.Empty).Trim();
            var withoutDates = WithoutDates(original, [.. Enumerable.Range(startDate.Year - 1, endDate.Year - startDate.Year + 3)]);
            List<string> scales = [];
            var withoutScales = WithoutScales(withoutDates, scales);
            var withoutPlaces = Tidied(WithoutPlaces(withoutScales, places));
            var corrected =
                LetterCount(withoutPlaces) >= FewestRemainingLetters ? withoutPlaces :
                LetterCount(Tidied(withoutScales)) >= FewestRemainingLetters ? Tidied(withoutScales) :
                LetterCount(Tidied(withoutDates)) > 0 ? Tidied(withoutDates) :
                original;
            // An initial capital only on a letter: "10th" stays.
            return new(corrected.Length > 0 && char.IsLetter(corrected[0]) ? corrected.Corrected(TextCase.InitialCapital) ?? corrected : corrected, [.. scales.Distinct()]);
        }
    }

    extension(Meeting meeting)
    {
        /// <summary>Adds <paramref name="scales"/> to <see cref="Meeting.Scales"/>, each once, as "H0, N".</summary>
        public void AddScales(IEnumerable<string> scales)
        {
            var all = (meeting.Scales ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Concat(scales.Select(s => s.Trim()))
                .Where(s => s.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase);
            meeting.Scales = string.Join(ScaleSeparator, all).Truncated(Meeting.ScalesMaxLength).OrNullIfEmpty;
        }
    }

    private static string WithoutDates(string text, IEnumerable<int> years)
    {
        text = DatePattern.Replace(text, Removed.ToString());
        foreach (var year in years)
        {
            text = Regex.Replace(text, $@"(?<!\p{{L}}|\d){year}(?!\p{{L}}|\d)", Removed.ToString());
            text = Regex.Replace(text, $@"(?<=^|\s)['’´-]\s?{year % 100:00}(?!\p{{L}}|\d)", Removed.ToString());
        }
        return text;
    }

    private static string WithoutScales(string text, List<string> scales)
    {
        foreach (var pattern in (Regex[])[PrefixedScale(), SuffixedScale(), PlainScale()])
        {
            text = pattern.Replace(text, match =>
            {
                scales.Add(Scale(match.Groups["scale"].Value, match.Groups["variant"].Value));
                return Removed.ToString();
            });
        }
        // "H0 und N", "Spur 1 + 1e": the words between removed scales go too.
        string joined;
        while ((joined = ScaleJoiner().Replace(text, Removed.ToString())) != text) text = joined;
        return text;
    }

    // HO is a common spelling of H0; "Spur 1" is the scale I.
    private static string Scale(string scale, string variant) =>
        scale switch
        {
            "HO" => $"H0{variant}",
            "1" when variant.Length == 0 => "I",
            _ => $"{scale}{variant}",
        };

    private static string WithoutPlaces(string text, IEnumerable<string?> places)
    {
        foreach (var place in PlaceVariants(places).OrderByDescending(p => p.Length))
            text = Regex.Replace(text, $@"(?<!\p{{L}}){Regex.Escape(place)}(?!\p{{L}})", Removed.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return text;
    }

    // "Fagerhult (Habo)" is also "Fagerhult" and "Habo", "64-111 Lipno" is "Lipno", "Drenth Fijnmetaal, Andijk" also each part.
    private static IEnumerable<string> PlaceVariants(IEnumerable<string?> places) =>
        places
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .SelectMany(p => (IEnumerable<string>)[p!, .. p!.Split([',', '(', ')'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)])
            .Select(p => PostalCode().Replace(p.Trim(), string.Empty).Trim())
            .Where(p => LetterCount(p) >= ShortestPlace)
            .Distinct(StringComparer.OrdinalIgnoreCase);

    // Removes the prepositions before what was removed, empty parentheses and the separators left over.
    private static string Tidied(string text)
    {
        var prepositions = string.Join('|', Prepositions.Select(Regex.Escape));
        text = Regex.Replace(text, $@"(?<!\p{{L}})(?:{prepositions})\s+{Removed}", Removed.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        text = text.Replace(Removed, ' ');
        text = EmptyParentheses().Replace(text, " ");
        text = RepeatedSeparators().Replace(text, " $1 ");
        text = WhiteSpace().Replace(text, " ").Replace("( ", "(").Replace(" )", ")");
        text = LoneFullStop().Replace(text, string.Empty); // "22. FREMOdern Kolding." without Kolding.
        return text.Trim(' ', '-', '–', ':', ',', ';', '/', '|', '+', '&');
    }

    private static int LetterCount(string text) => text.Count(char.IsLetter);

    // A scale stands alone: not in a word or a module standard ("H0fine", "H0-RE", "Spur-0-Treffen", "H0 RE").
    private const string Before = @"(?<![\p{L}\p{N}\-])";
    private const string After = @"(?![\p{L}\p{N}\-])(?!\s?R[EP]\b)";

    [GeneratedRegex($@"{Before}(?:[Ss]pur|[Ss]cale|[Ss]kala|[ÉéEe]chelle|[Ss]cala|Ma(?:ß|ss)stab)\s+(?<scale>H0|HO|TT|00|N|0|1|I)(?<variant>[em]?){After}")]
    private static partial Regex PrefixedScale();

    [GeneratedRegex($@"{Before}(?<scale>H0|HO|TT|00|N|0|1|I)(?<variant>[em]?)[\s-]+(?:[Ss]cale|[Ss]kala|[Ss]pur){After}")]
    private static partial Regex SuffixedScale();

    // A lone 1 or I is a number, so only with a narrow gauge's letter (1e).
    [GeneratedRegex($@"{Before}(?:(?<scale>H0|HO|TT|00|N|0)(?<variant>[em]?)|(?<scale>1|I)(?<variant>[em])){After}")]
    private static partial Regex PlainScale();

    [GeneratedRegex("\u0001\\s*(?:und|and|och|og|et|e|\\+|,|&|/)\\s*\u0001", RegexOptions.IgnoreCase)]
    private static partial Regex ScaleJoiner();

    [GeneratedRegex(@"^[\d\s-]+(?=\p{L})")]
    private static partial Regex PostalCode();

    [GeneratedRegex(@"\(\s*\)")]
    private static partial Regex EmptyParentheses();

    [GeneratedRegex(@"\s*([-–:,/|])\s*(?:[-–:,/|]\s*)+")]
    private static partial Regex RepeatedSeparators();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();

    [GeneratedRegex(@"\s+\.(?=\s|$)")]
    private static partial Regex LoneFullStop();
}

/// <summary>A meeting's name as corrected by <see cref="MeetingNameCorrection"/>, and the scales taken out of it.</summary>
public sealed record CorrectedMeetingName(string Name, IReadOnlyList<string> Scales);
