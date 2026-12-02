namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// The module standards and end profiles as plain summaries for other systems, such as the MCP server. They are reference data
/// for everyone, with no persons in them, so they are not limited by the user.
/// </summary>
public sealed class ModuleStandardSummaryService(IDbContextFactory<ModulesDbContext> factory, TimeProvider timeProvider)
{
    private readonly IDbContextFactory<ModulesDbContext> Factory = factory;
    private readonly TimeProvider Time = timeProvider;

    /// <summary>
    /// The module standards, limited to a <paramref name="scale"/> (a scale's short name such as <c>H0</c>) and to those that apply in
    /// <paramref name="country"/> (a two-letter code: the international standards and that country's national ones) when given.
    /// A value the standard doesn't have itself comes from the standard it extends. Texts are in <paramref name="language"/>, English
    /// for a language that isn't fully supported.
    /// </summary>
    public async Task<IReadOnlyList<ModuleStandardSummary>> StandardsAsync(string? scale = null, string? country = null, string? language = null)
    {
        var languageCode = language.FullySupportedOrDefaultCulture().TwoLetterISOLanguageName;
        using var dbContext = Factory.CreateDbContext();
        var standards = await dbContext.ModuleStandards.AsNoTracking()
            .Include(ms => ms.Scale)
            .Include(ms => ms.OnlyValidInCountry)
            .Include(ms => ms.Features).ThenInclude(f => f.Feature)
            .ToListAsync().ConfigureAwait(false);
        var links = await dbContext.ExternalLinks.AsNoTracking()
            .Where(l => l.OwnerType == ExternalLinkOwners.ModuleStandard && l.Purpose == ExternalLinkPurpose.StandardDocument)
            .ToListAsync().ConfigureAwait(false);
        var endProfiles = await dbContext.ModuleEndProfiles.AsNoTracking()
            .Where(p => p.ModuleStandardId != null)
            .Select(p => new { StandardId = p.ModuleStandardId!.Value, p.Designation })
            .ToListAsync().ConfigureAwait(false);

        var standardsById = standards.ToDictionary(ms => ms.Id);
        var now = Time.GetUtcNow();
        var documents = links.GroupBy(l => l.OwnerId).ToDictionary(g => g.Key, g => g.Shown(languageCode, now).FirstOrDefault()?.Href);
        var endProfilesByStandard = endProfiles.GroupBy(p => p.StandardId).ToDictionary(g => g.Key, g => (IReadOnlyList<string>)[.. g.Select(p => p.Designation).Order()]);
        return [.. standards
            .Where(ms => scale.IsEmpty || ms.Scale.ShortName.Equals(scale.Trim(), StringComparison.OrdinalIgnoreCase))
            .Where(ms => country.IsEmpty || ms.OnlyValidInCountry is null || ms.OnlyValidInCountry.IsoCode.Equals(country.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(ms => ms.Scale.Denominator).ThenBy(ms => ms.ShortName)
            .Select(ms => new ModuleStandardSummary(
                ms.Id,
                ms.ShortName,
                ms.Scale.ShortName,
                ms.Scale.Denominator,
                ms.InheritedValue(standardsById, s => s.TrackSystem).Value,
                ms.InheritedValue(standardsById, s => FeaturesText(s, FeatureCategories.Wheels, languageCode)).Value,
                ms.InheritedValue(standardsById, s => FeaturesText(s, FeatureCategories.Couplings, languageCode)).Value,
                ((Theme)ms.MainThemeId).ToString().GetLocalizedString(languageCode),
                ms.ExtendsStandardId is int extendedId ? standardsById.GetValueOrDefault(extendedId)?.ShortName : null,
                ms.OnlyValidInCountry?.IsoCode.ToUpperInvariant(),
                documents.GetValueOrDefault(ms.Id),
                endProfilesByStandard.GetValueOrDefault(ms.Id) ?? []))];
    }

    /// <summary>
    /// The end profiles, limited to a <paramref name="scale"/> (a scale's short name such as <c>H0</c>), to those defined by the
    /// standard with the short name <paramref name="standard"/>, and to those with or without a drawing, when given.
    /// </summary>
    public async Task<IReadOnlyList<EndProfileSummary>> EndProfilesAsync(string? scale = null, string? standard = null, bool? hasDrawing = null)
    {
        using var dbContext = Factory.CreateDbContext();
        var endProfiles = await dbContext.ModuleEndProfiles.AsNoTracking()
            .Include(p => p.Scale)
            .Include(p => p.ModuleStandard)
            .ToListAsync().ConfigureAwait(false);
        return [.. endProfiles
            .Where(p => scale.IsEmpty || p.Scale.ShortName.Equals(scale.Trim(), StringComparison.OrdinalIgnoreCase))
            .Where(p => standard.IsEmpty || (p.ModuleStandard?.ShortName.Equals(standard.Trim(), StringComparison.OrdinalIgnoreCase) ?? false))
            .Where(p => hasDrawing is null || p.DrawingId.HasValue == hasDrawing)
            .OrderBy(p => p.Scale.Denominator).ThenBy(p => p.Designation)
            .Select(p => new EndProfileSummary(p.Id, p.Designation, p.Scale.ShortName, p.WidthMillimeter, p.ModuleStandard?.ShortName, p.DrawingId.HasValue, p.PdfDocumentId.HasValue))];
    }

    // The accepted features of the category, or none, so an extension without any has those of the standard it extends.
    private static string? FeaturesText(ModuleStandard standard, string category, string language) =>
        string.Join(", ", standard.Features
            .Where(f => f.Feature?.Category == category)
            .Select(f => f.Feature.IsResourceCode ? f.Feature.Description.GetLocalizedString(language) : f.Feature.Description)
            .Order()).OrNullIfEmpty;
}

/// <summary>
/// A module standard: its scale, track system, accepted wheelsets and couplings, main theme, the standard it extends, the country it
/// only applies in (none for an international standard), a link to its document, and the designations of the end profiles it defines.
/// </summary>
public sealed record ModuleStandardSummary(
    int Id,
    string ShortName,
    string Scale,
    int ScaleDenominator,
    string? TrackSystem,
    string? Wheelsets,
    string? Couplings,
    string MainTheme,
    string? ExtendsStandard,
    string? OnlyValidInCountry,
    string? DocumentUrl,
    IReadOnlyList<string> EndProfiles);

/// <summary>An end profile: its scale, width, the standard that defines it, and whether it has a drawing (from Module Draw) and a PDF.</summary>
public sealed record EndProfileSummary(int Id, string Designation, string Scale, int? WidthMillimeter, string? Standard, bool HasDrawing, bool HasPdf);