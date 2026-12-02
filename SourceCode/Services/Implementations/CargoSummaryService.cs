using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// The cargo types and the NHM goods classification as plain summaries for other systems, such as the MCP server. They are reference
/// data for everyone, with no persons in them, so they are not limited by the user.
/// </summary>
/// <remarks>
/// NHM (Nomenclature Harmonisée Marchandises) groups goods in chapters (two digits, such as 44 for wood) and headings (four digits,
/// such as 4401 for fuel wood); a cargo type's eight-digit NHM code starts with its chapter and heading. A general kind of goods,
/// such as coal, metal or wood, is found through those names. Both tables are small and kept in memory
/// (<see cref="ReferenceDataCache"/>), so they are filtered here instead of in the database.
/// </remarks>
public sealed partial class CargoSummaryService(IDbContextFactory<ModulesDbContext> factory, IMemoryCache cache)
{
    private readonly IDbContextFactory<ModulesDbContext> Factory = factory;
    private readonly IMemoryCache Cache = cache;

    /// <summary>
    /// The NHM chapters, or with <paramref name="chapter"/> (two digits) its headings, with the number of cargo types in each;
    /// only those with cargo types unless <paramref name="includeEmpty"/>. Names are in <paramref name="language"/>.
    /// </summary>
    public async Task<IReadOnlyList<NhmGroupSummary>> GroupsAsync(string? chapter = null, string? language = null, bool includeEmpty = false)
    {
        var culture = language.FullySupportedOrDefaultCulture();
        var groups = await NhmGroupsAsync().ConfigureAwait(false);
        var cargoCodes = (await CargosAsync().ConfigureAwait(false)).Where(c => c.NhmCode > 0).Select(c => Code(c.NhmCode)).ToList();
        var chapterCode = Digits(chapter);
        if (!string.IsNullOrWhiteSpace(chapter) && chapterCode.Length != 2) return [];
        return [.. groups
            .Where(g => chapterCode.IsEmpty ? g.LevelDigits == 2 : g.LevelDigits == 4 && g.Code!.StartsWith(chapterCode, StringComparison.Ordinal))
            .Select(g => new NhmGroupSummary(GroupCode(g), GroupName(g, culture), cargoCodes.Count(code => code.StartsWith(GroupCode(g), StringComparison.Ordinal))))
            .Where(g => includeEmpty || g.CargoTypes > 0)
            .OrderBy(g => g.Code, StringComparer.Ordinal)];
    }

    /// <summary>
    /// The cargo types that have all words in <paramref name="query"/> in a name in any language or in the name of their NHM chapter or
    /// heading, whose NHM code starts with one of <paramref name="nhmCodes"/> (comma separated, such as <c>72,73</c>), and that existed
    /// in <paramref name="year"/>, when given. Those with the words in their own names come first. At most <paramref name="limit"/>,
    /// with the total number found. Names are in <paramref name="language"/>.
    /// </summary>
    public async Task<CargoTypeSearchResult> CargoTypesAsync(string? query = null, string? nhmCodes = null, int? year = null, string? language = null, int limit = 50)
    {
        var culture = language.FullySupportedOrDefaultCulture();
        var groups = (await NhmGroupsAsync().ConfigureAwait(false)).ToDictionary(g => g.Id);
        var terms = Terms(query);
        var prefixes = (nhmCodes ?? string.Empty).Split([',', ';'], StringSplitOptions.RemoveEmptyEntries).Select(Digits).Where(p => p.HasValue).ToList();
        var found = (await CargosAsync().ConfigureAwait(false))
            .Where(c => prefixes.Count == 0 || c.NhmCode > 0 && prefixes.Any(p => Code(c.NhmCode).StartsWith(p, StringComparison.Ordinal)))
            .Where(c => year is null || (c.FromYear is null || c.FromYear <= year) && (c.UptoYear is null || c.UptoYear >= year))
            .Select(c => new
            {
                Cargo = c,
                Chapter = groups.GetValueOrDefault(c.NhmCode / 1_000_000 * 1_000_000),
                Heading = groups.GetValueOrDefault(c.NhmCode / 10_000 * 10_000),
                Names = c.LocalizedNames().Select(n => n.Value).ToList(),
            })
            .Select(c => new
            {
                c.Cargo,
                c.Chapter,
                c.Heading,
                InName = terms.Count(t => c.Names.Any(n => n.Contains(t, StringComparison.OrdinalIgnoreCase))),
                InAny = terms.Count(t => c.Names.Concat(GroupNames(c.Chapter)).Concat(GroupNames(c.Heading)).Any(n => n.Contains(t, StringComparison.OrdinalIgnoreCase))),
            })
            .Where(c => c.InAny == terms.Count)
            .ToList();
        var ordered = terms.Count > 0
            ? found.OrderByDescending(c => c.InName).ThenBy(c => c.Cargo.LocalizedName(culture).Value, StringComparer.Create(culture, true))
            : found.OrderBy(c => c.Cargo.NhmCode == 0).ThenBy(c => c.Cargo.NhmCode).ThenBy(c => c.Cargo.LocalizedName(culture).Value, StringComparer.Create(culture, true));
        return new(found.Count, [.. ordered.Take(Math.Max(0, limit)).Select(c => Summary(c.Cargo, c.Chapter, c.Heading, culture))]);
    }

    private Task<IReadOnlyList<Cargo>> CargosAsync() => Cache.GetReferenceDataAsync(ReferenceDataCache.Cargos, Factory, db => db.Cargos);

    private Task<IReadOnlyList<NHM>> NhmGroupsAsync() =>
        Cache.GetReferenceDataAsync(ReferenceDataCache.NhmGroups, Factory, db => db.NhmCodes.Where(c => c.LevelDigits == 2 || c.LevelDigits == 4));

    private static CargoTypeSummary Summary(Cargo cargo, NHM? chapter, NHM? heading, CultureInfo culture) => new(
        cargo.Id,
        cargo.LocalizedName(culture).Value,
        cargo.NhmCode == 0 ? null : cargo.NhmCodeOrEmpty(),
        chapter is null ? null : new(GroupCode(chapter), GroupName(chapter, culture)),
        heading is null ? null : new(GroupCode(heading), GroupName(heading, culture)),
        WagonClasses(cargo.DefaultClasses),
        cargo.IsExpress,
        cargo.IsCoolingRequired,
        cargo.FromYear,
        cargo.UptoYear);

    // The NHM code with eight digits, as the NHM table has it.
    private static string Code(int nhmCode) => $"{nhmCode:00000000}";

    private static string GroupCode(NHM group) => group.Code![..group.LevelDigits];

    private static IEnumerable<string> GroupNames(NHM? group) => group is null ? [] : group.LocalizedNames().Select(n => n.Value);

    /// <summary>
    /// The group's name in the language, without the chapter number that some languages have first (<c>KAPITEL 44</c>), and a chapter
    /// name in capitals with only its first letter capital, except in German, where nouns are capitalised.
    /// </summary>
    private static string GroupName(NHM group, CultureInfo culture)
    {
        var name = ChapterPrefix().Replace(group.LocalizedName(culture).Value, string.Empty).Trim();
        if (name.Any(char.IsLower) || culture.TwoLetterISOLanguageName == "de") return name;
        return name.ToLower(culture).WithInitialCapital;
    }

    // "G, H,K" as "G, H, K".
    private static string? WagonClasses(string? classes) =>
        string.Join(", ", (classes ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).OrNullIfEmpty;

    // The digits of an NHM code as written, such as "4401 0000"; none for a text with anything else.
    private static string Digits(string? code)
    {
        var digits = (code ?? string.Empty).Replace(" ", string.Empty).Trim();
        return digits.Length <= 8 && digits.All(char.IsAsciiDigit) ? digits : string.Empty;
    }

    // The words to search for: at least two letters long, each once, at most MaxTerms.
    private static List<string> Terms(string? query) =>
        [.. (query ?? string.Empty).Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries).Where(t => t.Length >= 2).Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxTerms)];

    private const int MaxTerms = 10;

    [GeneratedRegex(@"^\s*(KAPITEL|HOOFDSTUK|DZIAL|DZIAŁ|CHAPTER)\s+\d+\s*", RegexOptions.IgnoreCase)]
    private static partial Regex ChapterPrefix();
}

/// <summary>An NHM chapter (two digits) or heading (four digits) with its name and the number of cargo types in it.</summary>
public sealed record NhmGroupSummary(string Code, string Name, int CargoTypes);

/// <summary>An NHM chapter or heading of a cargo type.</summary>
public sealed record NhmGroupName(string Code, string Name);

/// <summary>
/// A cargo type: its name, NHM code (none for a cargo type without one, such as express goods), its NHM chapter and heading, the wagon
/// classes it is usually loaded in, whether it is express goods or needs cooling, and the years it existed (none for no limit).
/// </summary>
public sealed record CargoTypeSummary(
    int Id,
    string Name,
    string? NhmCode,
    NhmGroupName? NhmChapter,
    NhmGroupName? NhmHeading,
    string? DefaultWagonClasses,
    bool IsExpress,
    bool IsCoolingRequired,
    short? FromYear,
    short? UptoYear);

/// <summary>The cargo types found, at most as many as asked for, and how many were found in all.</summary>
public sealed record CargoTypeSearchResult(int Total, IReadOnlyList<CargoTypeSummary> CargoTypes);