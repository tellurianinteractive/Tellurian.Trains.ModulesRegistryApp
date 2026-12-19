using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ModulesRegistry.Services.Diagnostics;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// Adds cargo types that users propose, such as through the MCP server, after checks that keep the list free of duplicates and of
/// names too long for the waybills.
/// </summary>
/// <remarks>
/// Decided 2026-12-02: any signed-in user may add a cargo type (changing and deleting stay with global administrators in the app).
/// A cargo type is refused when
/// <list type="bullet">
/// <item>a name in any of the nine languages is missing, or longer than its limit (<see cref="MaxLengths"/>);</item>
/// <item>an existing cargo type has the same name in a language (case and accents ignored), so that the two couldn't be told apart;</item>
/// <item>an existing cargo type has similar names in every language where both have a name (decided 2026-12-18: a similar name in
/// one language only, such as 'Sylt' and 'Salt', is a coincidence rather than the same goods);</item>
/// <item>the NHM code is missing or not in the NHM classification.</item>
/// </list>
/// Both added and refused cargo types are logged (<see cref="CargoLog"/>); the save is also in the change log.
/// </remarks>
public sealed partial class CargoTypeAdditionService(IDbContextFactory<ModulesDbContext> factory, IMemoryCache cache, ILogger<CargoTypeAdditionService> logger)
{
    private readonly IDbContextFactory<ModulesDbContext> Factory = factory;
    private readonly IMemoryCache Cache = cache;
    private readonly ILogger Logger = logger;
    private const int MaxSimilar = 10;

    /// <summary>
    /// The longest name per language: the longest name of the cargo types on 2026-12-02 plus 30 % (en 27, de 24, da 29, sv 30, nb 27,
    /// nl 30, pl 29, fr 30, it 29 characters then), so names fit on waybills. Fixed numbers, so that each added name doesn't raise them.
    /// </summary>
    public static IReadOnlyList<CargoNameLimit> MaxLengths { get; } =
    [
        new("en", 35), new("de", 31), new("da", 37), new("sv", 39), new("nb", 35), new("nl", 39), new("pl", 37), new("fr", 39), new("it", 37),
    ];

    private static readonly Dictionary<string, (Func<Cargo, string?> Get, Action<Cargo, string?> Set)> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["en"] = (c => c.EN, (c, v) => c.EN = v),
        ["de"] = (c => c.DE, (c, v) => c.DE = v),
        ["da"] = (c => c.DA, (c, v) => c.DA = v),
        ["sv"] = (c => c.SV, (c, v) => c.SV = v),
        ["nb"] = (c => c.NB, (c, v) => c.NB = v),
        ["nl"] = (c => c.NL, (c, v) => c.NL = v),
        ["pl"] = (c => c.PL, (c, v) => c.PL = v),
        ["fr"] = (c => c.FR, (c, v) => c.FR = v),
        ["it"] = (c => c.IT, (c, v) => c.IT = v),
    };

    /// <summary>
    /// Checks a proposed name in one language before the translations are made: whether it is too long or the same as an existing
    /// cargo type's name in that language, and the existing cargo types with a similar name, which may be the same goods: whether they
    /// are is decided by the names in all languages when the cargo type is added. Changes nothing and logs nothing.
    /// </summary>
    public async Task<CargoNameCheck> CheckNameAsync(string? name, string? language)
    {
        var code = language?.Trim().ToLowerInvariant() ?? string.Empty;
        var problems = new List<CargoTypeProblem>();
        if (!Names.ContainsKey(code))
        {
            problems.Add(new("UnknownLanguage", code, $"The language '{language}' is not one of {string.Join(", ", Names.Keys)}."));
            return new(false, [], problems, MaxLengths);
        }
        var corrected = new Cargo();
        Names[code].Set(corrected, name);
        corrected.CorrectInput();
        var correctedName = Names[code].Get(corrected);
        CheckName(code, correctedName, problems);
        var cargos = await CargosAsync().ConfigureAwait(false);
        var similar = correctedName.HasValue ? Similar(cargos, code, correctedName) : [];
        var same = correctedName.HasValue ? SameNamed(cargos, code, correctedName) : [];
        if (same.Count > 0) problems.Add(SameNameProblem(code, correctedName!, same));
        return new(problems.Count == 0, similar, problems, MaxLengths);
    }

    /// <summary>
    /// Adds a cargo type for <paramref name="principal"/>, a signed-in user, when it passes every check; otherwise tells why not.
    /// Both outcomes are logged.
    /// </summary>
    public async Task<CargoTypeAdditionResult> AddAsync(ClaimsPrincipal? principal, NewCargoType proposal)
    {
        int? userId = principal.IsAuthenticated() && principal.UserId() is > 0 and var id ? id : null;
        var loggedName = LoggedName(proposal);
        var loggedCode = proposal.NhmCode?.Trim().Truncated(20) ?? string.Empty;
        if (userId is null) return new(false, null, [new("NotSignedIn", null, "Only signed-in users may add cargo types.")], []);

        var cargo = new Cargo { NhmCode = 0, DefaultClasses = proposal.DefaultClasses, IsExpress = proposal.IsExpress, IsCoolingRequired = proposal.IsCoolingRequired };
        foreach (var (language, value) in proposal.Names)
            if (Names.TryGetValue(language, out var name)) name.Set(cargo, value);
        cargo.CorrectInput();

        var problems = new List<CargoTypeProblem>();
        foreach (var language in proposal.Names.Keys.Where(l => !Names.ContainsKey(l)))
            problems.Add(new("UnknownLanguage", language, $"The language '{language}' is not one of {string.Join(", ", Names.Keys)}."));
        foreach (var (language, name) in Names) CheckName(language, name.Get(cargo), problems);
        if (cargo.DefaultClasses?.Length > 10)
            problems.Add(new("DefaultClassesTooLong", null, "The default wagon classes may have at most 10 characters."));

        using var dbContext = Factory.CreateDbContext();
        var nhm = await FindNhmAsync(dbContext, proposal.NhmCode, problems).ConfigureAwait(false);
        if (nhm is not null) cargo.NhmCode = nhm.Id;

        var cargos = await dbContext.Cargos.AsNoTracking().ToListAsync().ConfigureAwait(false);
        var similar = cargos.Where(c => IsSimilarInEveryLanguage(cargo, c)).ToList();
        if (similar.Count > 0)
            problems.Add(new("SimilarCargoTypeExists", null, $"The names are the same as or similar to those of existing cargo types in every language: {string.Join(", ", similar.Take(MaxSimilar).Select(c => $"'{c.EN}' (id {c.Id})"))}. Use one of them instead."));
        foreach (var (language, name) in Names)
        {
            var value = name.Get(cargo);
            if (value.IsEmpty) continue;
            var same = SameNamed(cargos.Except(similar), language, value);
            if (same.Count > 0) problems.Add(SameNameProblem(language, value, same));
        }

        if (problems.Count > 0)
        {
            Logger.CargoTypeRefused(loggedName, loggedCode, userId.Value, string.Join(", ", problems.Select(p => p.Language is null ? p.Code : $"{p.Code}({p.Language})").Distinct()));
            return new(false, null, problems, [.. similar.Take(MaxSimilar).Select(c => Match(c, "en"))]);
        }

        dbContext.Cargos.Add(cargo);
        await dbContext.SaveChangesAsync().ConfigureAwait(false);
        Cache.Remove(ReferenceDataCache.Cargos);
        Logger.CargoTypeAdded(cargo.Id, cargo.EN ?? loggedName, Code(cargo.NhmCode), userId.Value);
        return new(true, cargo.Id, [], []);
    }

    #region Checks

    private static void CheckName(string language, string? name, List<CargoTypeProblem> problems)
    {
        var max = MaxLengths.Single(m => m.Language == language).MaxLength;
        if (name.IsEmpty) problems.Add(new("NameMissing", language, $"The name in '{language}' is missing: every cargo type has a name in all nine languages."));
        else if (name.Length > max) problems.Add(new("NameTooLong", language, $"The name in '{language}' has {name.Length} characters; at most {max} are permitted, so that it fits on waybills."));
    }

    private static CargoTypeProblem SameNameProblem(string language, string name, IReadOnlyList<CargoTypeMatch> same) =>
        new("SameNameExists", language, $"The name '{name}' is already the name of {string.Join(", ", same.Select(s => $"'{s.Name}' (id {s.Id}, '{s.EnglishName}' in English)"))} in '{language}'. Use that cargo type if it is the same goods; otherwise choose another name.");

    private static async Task<NHM?> FindNhmAsync(ModulesDbContext dbContext, string? nhmCode, List<CargoTypeProblem> problems)
    {
        var digits = new string((nhmCode ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        if (digits.Length is < 2 or > 8)
        {
            problems.Add(new("NhmCodeMissing", null, "An NHM code that fits the cargo is needed: two to eight digits, such as 9503. A cargo type that no NHM code fits can't be added."));
            return null;
        }
        var id = int.Parse(digits.PadRight(8, '0'), CultureInfo.InvariantCulture);
        var nhm = await dbContext.NhmCodes.AsNoTracking().SingleOrDefaultAsync(n => n.Id == id).ConfigureAwait(false);
        if (nhm is null) problems.Add(new("NhmCodeUnknown", null, $"The NHM code {digits} is not in the NHM classification. Find a code with list_cargo_groups."));
        return nhm;
    }

    private static List<CargoTypeMatch> Similar(IEnumerable<Cargo> cargos, string language, string name)
    {
        var get = Names[language].Get;
        return [.. cargos
            .Where(c => get(c) is { Length: > 0 } existing && IsSimilar(name, existing))
            .OrderBy(c => get(c), StringComparer.OrdinalIgnoreCase)
            .Take(MaxSimilar)
            .Select(c => Match(c, language))];
    }

    private static List<CargoTypeMatch> SameNamed(IEnumerable<Cargo> cargos, string language, string name)
    {
        var get = Names[language].Get;
        var normalized = Normalized(name);
        return [.. cargos.Where(c => get(c) is { Length: > 0 } existing && Normalized(existing) == normalized).Take(MaxSimilar).Select(c => Match(c, language))];
    }

    private static CargoTypeMatch Match(Cargo cargo, string language) =>
        new(cargo.Id, Names[language].Get(cargo) ?? string.Empty, cargo.EN, cargo.NhmCode > 0 ? Code(cargo.NhmCode) : null);

    /// <summary>
    /// Whether a proposed cargo type is an existing one: their names are similar in every language where both have a name. A similar
    /// name in some languages only is a coincidence of spelling, not the same goods.
    /// </summary>
    internal static bool IsSimilarInEveryLanguage(Cargo proposed, Cargo existing)
    {
        var compared = 0;
        foreach (var (get, _) in Names.Values)
        {
            if (get(proposed) is not { Length: > 0 } a || get(existing) is not { Length: > 0 } b) continue;
            if (!IsSimilar(a, b)) return false;
            compared++;
        }
        return compared > 0;
    }

    /// <summary>
    /// Whether two names in the same language are the same or similar: equal when case and accents are ignored, nearly equal (a typing
    /// error or a plural ending, in names of at least five letters), or all the words of one are in the other ("Leksaker" and
    /// "Leksaker och spel"). Words of fewer than three letters and joining words are ignored; a word matches another that begins with
    /// it, when both have at least four letters. Short names differing in one letter are often different goods ("Sylt", "Salt", "Malt").
    /// </summary>
    internal static bool IsSimilar(string first, string second)
    {
        var a = Normalized(first);
        var b = Normalized(second);
        if (a == b) return true;
        var shorter = Math.Min(a.Length, b.Length);
        if (shorter >= 5 && Distance(a, b) <= Math.Max(1, shorter / 5)) return true;
        var aWords = Words(a);
        var bWords = Words(b);
        return aWords.Count > 0 && bWords.Count > 0 &&
            (aWords.All(w => bWords.Any(v => IsSameWord(w, v))) || bWords.All(w => aWords.Any(v => IsSameWord(w, v))));
    }

    private static bool IsSameWord(string a, string b) =>
        a == b ||
        Math.Min(a.Length, b.Length) >= 4 && (a.StartsWith(b, StringComparison.Ordinal) || b.StartsWith(a, StringComparison.Ordinal)) ||
        Math.Min(a.Length, b.Length) >= 5 && Distance(a, b) <= 1;

    private static readonly HashSet<string> JoiningWords = new(StringComparer.Ordinal)
    {
        "and", "for", "the", "with", "och", "med", "til", "till", "und", "mit", "der", "die", "das", "von", "fur", "zum", "zur",
        "eller", "oder", "van", "het", "een", "voor", "met", "dla", "lub", "des", "les", "pour", "avec", "per", "con", "del", "della",
    };

    private static List<string> Words(string normalized) =>
        [.. WordSeparator().Split(normalized).Where(w => w.Length >= 3 && !JoiningWords.Contains(w))];

    private static string Normalized(string text)
    {
        var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) builder.Append(c);
        return Whitespace().Replace(builder.ToString().Normalize(NormalizationForm.FormC), " ");
    }

    // The Levenshtein distance: the number of letters to add, remove or change to make one text the other.
    private static int Distance(string a, string b)
    {
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) previous[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            (previous, current) = (current, previous);
        }
        return previous[b.Length];
    }

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex WordSeparator();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    #endregion

    private Task<IReadOnlyList<Cargo>> CargosAsync() => Cache.GetReferenceDataAsync(ReferenceDataCache.Cargos, Factory, db => db.Cargos);

    private static string LoggedName(NewCargoType proposal) =>
        (proposal.Names.TryGetValue("en", out var english) && english.HasValue ? english : proposal.Names.Values.FirstOrDefault(v => v.HasValue))?.Trim().Truncated(60) ?? string.Empty;

    private static string Code(int nhmCode) => $"{nhmCode:00000000}";
}

/// <summary>A proposed cargo type: its NHM code, its names keyed by two-letter language code, and its default wagon classes.</summary>
public sealed record NewCargoType(string? NhmCode, IReadOnlyDictionary<string, string?> Names, string? DefaultClasses = null, bool IsExpress = false, bool IsCoolingRequired = false);

/// <summary>The longest name permitted in a language.</summary>
public sealed record CargoNameLimit(string Language, int MaxLength);

/// <summary>An existing cargo type with a name like the proposed one: its name in the compared language, its English name and NHM code.</summary>
public sealed record CargoTypeMatch(int Id, string Name, string? EnglishName, string? NhmCode);

/// <summary>Why a cargo type can't be added: a code, the language it concerns, and an explanation to tell the user.</summary>
public sealed record CargoTypeProblem(string Code, string? Language, string Message);

/// <summary>Whether a proposed name may be used, the similar cargo types, the problems, and the longest name permitted per language.</summary>
public sealed record CargoNameCheck(bool MayBeAdded, IReadOnlyList<CargoTypeMatch> SimilarCargoTypes, IReadOnlyList<CargoTypeProblem> Problems, IReadOnlyList<CargoNameLimit> MaxLengths);

/// <summary>Whether the cargo type was added and its id; otherwise the problems and the similar cargo types.</summary>
public sealed record CargoTypeAdditionResult(bool IsAdded, int? CargoTypeId, IReadOnlyList<CargoTypeProblem> Problems, IReadOnlyList<CargoTypeMatch> SimilarCargoTypes);