namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// Words that say nothing about what a question is about, per language, left out of a content search
/// (<see cref="ContentSearchService"/>): "How do I register a module?" searches for "register" and "module".
/// </summary>
internal static class ContentSearchStopWords
{
    private static readonly HashSet<string> English = Words(
        "a about am an and any are as at be been by can could did do does for from get had has have how i if in into is it its may me must my " +
        "need of on or our shall should so some that the their them then there these they this to us want was we were what when where which who why will with would you your");

    private static readonly Dictionary<string, HashSet<string>> ByLanguage = new(StringComparer.OrdinalIgnoreCase)
    {
        ["en"] = English,
        ["de"] = Words(
            "ab als am an auf aus bei bin bitte brauche da damit darf das dass dein deine dem den der des dich die dir du ein eine einem einen einer eines er es " +
            "für gibt habe haben hat ich ihr im in ist kann kannst man mein meine meinem meinen meiner mich mir mit möchte muss nach oder sich sie sind so soll " +
            "über um und uns unser von vom vor wann warum was welche welcher welches wenn wer werden wie wieso will wir wird wo zu zum zur"),
        ["da"] = Words(
            "af at blive bliver da de dem den der deres det dig din dine dit du efter eller en er et for fra få får gør gøre han har have hun hvad hvem hvilke hvilken hvilket hvis hvor hvordan hvorfor hvornår " +
            "i ind jeg kan man med men mig min mine mit må mod ned når og også om op os på sig skal som så til ud vi vil være"),
        ["sv"] = Words(
            "alla att av blir bli de dem den deras det dig din dina ditt du där efter eller en ens er ett från få får för gör göra ha han har hon hur hör i in inte jag kan man med men mig min mina mitt måste " +
            "ni någon något några när och också om oss på sig ska skall som så till upp ut vad var varför vara vem vi vilka vilken vilket vill är"),
        ["nb"] = Words(
            "alle at av bli blir da de dem den der deres det deg din dine ditt du eller en er et etter for fra få får gjør gjøre ha han har hun hva hvem hvilke hvilken hvilket hvis hvor hvordan hvorfor " +
            "i inn jeg kan man med meg men min mine mitt må når og også om opp oss på seg skal som så til ut være vi vil"),
    };

    /// <summary>True for a filler word in the language with the two-letter code <paramref name="language"/>, or in English.</summary>
    public static bool Contains(string word, string language) =>
        English.Contains(word) || (ByLanguage.TryGetValue(language, out var words) && words.Contains(word));

    private static HashSet<string> Words(string words) => new(words.Split(' '), StringComparer.OrdinalIgnoreCase);
}
