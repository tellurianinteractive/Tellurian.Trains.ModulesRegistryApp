namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// Modules as plain summaries for other systems, such as the MCP server.
/// </summary>
/// <remarks>
/// Every module is included, as any signed-in user sees them in the app's list of modules in a country, whatever their visibility
/// (as for stations, <see cref="StationSummaryService"/>). A module's countries are those of its owners, as in that list. Never the
/// owners or other persons, nor what is derived from them (FREMO names), nor the free-text note.
/// </remarks>
public sealed class ModuleSummaryService(IDbContextFactory<ModulesDbContext> factory)
{
    private readonly IDbContextFactory<ModulesDbContext> Factory = factory;

    /// <summary>
    /// The modules whose name, configuration or station name or signature contains <paramref name="query"/>, with an owner in
    /// <paramref name="country"/> (a two-letter code), in <paramref name="scale"/>, in a standard whose short name contains
    /// <paramref name="standard"/>, with or without a station (<paramref name="hasStation"/>), with
    /// <paramref name="throughTracks"/> through tracks, and representing <paramref name="year"/>, when given. Ordered by scale and name;
    /// at most <paramref name="limit"/>, with the total number found.
    /// </summary>
    public async Task<ModuleSearchResult> SearchModulesAsync(
        string? query = null, string? country = null, string? scale = null, string? standard = null, bool? hasStation = null,
        int? throughTracks = null, int? year = null, int limit = 50)
    {
        using var dbContext = Factory.CreateDbContext();
        var modules = await dbContext.Modules.AsNoTracking()
            .Select(m => new
            {
                m.Id,
                m.FullName,
                m.ConfigurationLabel,
                Scale = m.Scale.ShortName,
                Denominator = m.Scale.Denominator,
                Standard = m.Standard.ShortName,
                Countries = m.ModuleOwnerships
                    .Select(mo => mo.Group != null ? mo.Group.Country.IsoCode : mo.Person != null ? mo.Person.Country.IsoCode : null)
                    .ToList(),
                m.PrimaryThemeId,
                m.RepresentsFromYear,
                m.RepresentsUptoYear,
                m.Length,
                m.ModuleDrawingId,
                m.Straight,
                m.Radius,
                m.Angle,
                m.Width,
                m.NumberOfSections,
                m.NumberOfThroughTracks,
                m.SpeedLimit,
                m.Is2R,
                m.Is3R,
                m.IsDuckunder,
                m.IsEndOfLine,
                m.IsEndProfileSwitcher,
                m.IsSignalModule,
                m.IsTurntable,
                m.IsUnavailable,
                Station = m.Station == null ? null : new { m.Station.Id, m.Station.FullName, m.Station.Signature, IsPrimary = m.Station.PrimaryModuleId == m.Id },
                Exits = m.ModuleExits.Select(e => new { e.Label, e.EndProfile.Designation }).ToList(),
            })
            .ToListAsync().ConfigureAwait(false);
        var found = modules
            .Where(m => query.IsEmpty || Contains(m.FullName, query) || Contains(m.ConfigurationLabel, query) || Contains(m.Station?.FullName, query) || Contains(m.Station?.Signature, query))
            .Where(m => country.IsEmpty || m.Countries.Any(c => country.Trim().Equals(c, StringComparison.OrdinalIgnoreCase)))
            .Where(m => scale.IsEmpty || scale.Trim().Equals(m.Scale, StringComparison.OrdinalIgnoreCase))
            .Where(m => standard.IsEmpty || Contains(m.Standard, standard))
            .Where(m => hasStation is null || m.Station is not null == hasStation)
            .Where(m => throughTracks is null || m.NumberOfThroughTracks == throughTracks)
            .Where(m => year is null || (m.RepresentsFromYear is null || m.RepresentsFromYear <= year) && (m.RepresentsUptoYear is null || m.RepresentsUptoYear >= year))
            .OrderBy(m => m.Denominator).ThenBy(m => m.FullName, StringComparer.CurrentCultureIgnoreCase).ThenBy(m => m.ConfigurationLabel, StringComparer.CurrentCultureIgnoreCase)
            .Select(m => new ModuleSummary(
                m.Id, m.FullName, m.ConfigurationLabel.OrNullIfEmpty, m.Scale, m.Standard,
                [.. m.Countries.Where(c => c.HasValue).Select(c => c!.ToUpperInvariant()).Distinct().Order(StringComparer.Ordinal)],
                ((Theme)m.PrimaryThemeId).ToString(), m.RepresentsFromYear, m.RepresentsUptoYear,
                TotalLength(m.Straight, m.Radius, m.Angle, m.ModuleDrawingId.HasValue ? m.Length : 0.0), IsInDrawing(m.ModuleDrawingId, m.Straight, m.Radius, m.Angle), m.Straight, m.Radius, m.Angle, m.Width, m.NumberOfSections, m.NumberOfThroughTracks, m.SpeedLimit,
                m.Is2R, m.Is3R, m.IsDuckunder, m.IsEndOfLine, m.IsEndProfileSwitcher, m.IsSignalModule, m.IsTurntable, m.IsUnavailable,
                m.Station is null ? null : new ModuleStationReference(m.Station.Id, m.Station.FullName, m.Station.Signature, m.Station.IsPrimary),
                [.. m.Exits.Select(e => new ModuleExitSummary(e.Label, e.Designation))]))
            .ToList();
        return new(found.Count, [.. found.Take(Math.Max(0, limit))]);
    }

    // As ModuleExtensions.HasDimensionsInDrawing.
    private static bool IsInDrawing(int? drawingId, double? straight, double? radius, double? angle) =>
        drawingId.HasValue && !straight.HasValue && !(radius.HasValue && angle.HasValue);

    // As ModuleExtensions.TotalLength: the length of the curve, rounded to millimetres, and the straight part, or else the drawing's.
    private static double TotalLength(double? straight, double? radius, double? angle, double drawnLength) =>
        !straight.HasValue && !(radius.HasValue && angle.HasValue) ? drawnLength :
        (angle.HasValue && radius.HasValue ? Math.Round(Math.PI * angle.Value * radius.Value / 180.0, 0) : 0.0) + (straight ?? 0.0);

    private static bool Contains(string? text, string value) => text?.Contains(value.Trim(), StringComparison.OrdinalIgnoreCase) == true;
}

/// <summary>The station a module belongs to, and whether the module is the station's primary module.</summary>
public sealed record ModuleStationReference(int Id, string Name, string? Signature, bool IsPrimaryModule);

/// <summary>A module exit: its label and the designation of its end profile.</summary>
public sealed record ModuleExitSummary(string Label, string? EndProfile);

/// <summary>
/// A module: its name and configuration, scale and standard, the countries of its owners, its theme, the years it represents (none for
/// no limit), its length, whether its other dimensions are only in its drawing, since a straight and a curve can't describe it, its straight part, radius and width in millimetres and angle in degrees, its number of sections and through
/// tracks, its speed limit in km/h, its features, its station and its exits.
/// </summary>
public sealed record ModuleSummary(
    int Id, string Name, string? Configuration, string? Scale, string? Standard, IReadOnlyList<string> Countries, string Theme,
    short? RepresentsFromYear, short? RepresentsUptoYear, double Length, bool HasDimensionsOnlyInDrawing, double? Straight, double? Radius, double? Angle, double? Width,
    short? NumberOfSections, short NumberOfThroughTracks, short? SpeedLimit,
    bool Is2R, bool Is3R, bool IsDuckunder, bool IsEndOfLine, bool IsEndProfileSwitcher, bool IsSignalModule, bool IsTurntable, bool IsUnavailable,
    ModuleStationReference? Station, IReadOnlyList<ModuleExitSummary> Exits);

/// <summary>The modules found, at most as many as asked for, and how many were found in all.</summary>
public sealed record ModuleSearchResult(int Total, IReadOnlyList<ModuleSummary> Modules);