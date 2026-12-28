using System.Linq.Expressions;
using System.Text.Json;
using ModulesRegistry.Data.Api;
using Tellurian.Trains.Models.Drawings.Json;
using Layout = ModulesRegistry.Data.Layout;
using Module = ModulesRegistry.Data.Module;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// The layouts to plan in Module Draw, and all modules registered for one of them, with their drawings, through the public API
/// (decided 2026-12-12). For any signed-in user, as the modules of a layout are shown in the app; changing a drawing still needs the
/// right to edit the module.
/// </summary>
/// <remarks>
/// A layout is given from when its registration opens until the meeting has ended, since it is planned when registration has closed;
/// only with at least one registered module, and not when the meeting is cancelled. A meeting that is internal to the organising
/// group is given only to the group's members and the meeting's participants.
/// </remarks>
public sealed class LayoutForDrawingService(IDbContextFactory<ModulesDbContext> factory, ITimeProvider timeProvider)
{
    /// <summary>
    /// The layouts in <paramref name="scale"/> (a scale's short name) of meetings in <paramref name="country"/> (the two-letter code of
    /// the venue's or the organiser's country), when given, ordered by the meeting's start.
    /// </summary>
    public async Task<IReadOnlyList<LayoutForDrawing>> LayoutsAsync(ClaimsPrincipal? principal, string? country, string? scale, CancellationToken cancellationToken = default)
    {
        if (!principal.IsAuthenticated()) return [];
        using var dbContext = await factory.CreateDbContextAsync(cancellationToken);
        var layouts = Layouts(dbContext, principal);
        if (country?.Trim().ToLowerInvariant().OrNullIfEmpty is { } countryCode)
            layouts = layouts.Where(l => l.Meeting.OrganiserGroup.Country.IsoCode.ToLower() == countryCode || l.Meeting.VenueLocality.Country.IsoCode.ToLower() == countryCode);
        if (scale?.Trim().ToLowerInvariant().OrNullIfEmpty is { } scaleName)
            layouts = layouts.Where(l => l.PrimaryModuleStandard.Scale.ShortName.ToLower() == scaleName);
        return await ForDrawingAsync(dbContext, layouts, cancellationToken);
    }

    /// <summary>
    /// All modules registered for the layout <paramref name="layoutId"/>, also those without a drawing, ordered by name; null when there
    /// is no such layout among those <see cref="LayoutsAsync"/> gives.
    /// </summary>
    public async Task<LayoutModulesForDrawing?> ModulesAsync(ClaimsPrincipal? principal, int layoutId, CancellationToken cancellationToken = default)
    {
        if (!principal.IsAuthenticated()) return null;
        using var dbContext = await factory.CreateDbContextAsync(cancellationToken);
        var layout = (await ForDrawingAsync(dbContext, Layouts(dbContext, principal).Where(l => l.Id == layoutId), cancellationToken)).SingleOrDefault();
        if (layout is null) return null;

        var registered = await dbContext.LayoutModules.AsNoTracking()
            .Where(IsRegistered).Where(lm => lm.LayoutParticipant.LayoutId == layoutId)
            .OrderBy(lm => lm.Id)
            .Select(lm => new { lm.ModuleId, lm.LayoutStationId, lm.LayoutParticipant.Person })
            .ToListAsync(cancellationToken);
        var moduleIds = registered.Select(r => r.ModuleId).Distinct().ToList();
        var modules = await dbContext.Modules.AsNoTracking()
            .Where(m => moduleIds.Contains(m.Id))
            .IncludeForDrawing()
            .Include(m => m.Standard).ThenInclude(s => s.Scale)
            .Include(m => m.ModuleExits).ThenInclude(e => e.EndProfile)
            .OrderBy(m => m.FullName).ThenBy(m => m.ConfigurationLabel).ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);
        var drawingIds = modules.Where(m => m.ModuleDrawingId.HasValue).Select(m => m.ModuleDrawingId!.Value).ToList();
        var drawings = await dbContext.Documents.AsNoTracking()
            .Where(d => drawingIds.Contains(d.Id))
            .Select(d => new { d.Id, d.Content })
            .ToDictionaryAsync(d => d.Id, d => d.Content, cancellationToken);
        var layoutStations = await dbContext.LayoutStations.AsNoTracking()
            .Where(ls => ls.LayoutParticipant.LayoutId == layoutId && ls.LayoutParticipant.MeetingParticipant.CancellationTime == null)
            .Include(ls => ls.Station).ThenInclude(s => s.StationTracks)
            .Include(ls => ls.Station).ThenInclude(s => s.Region).ThenInclude(r => r.Country)
            .Include(ls => ls.OtherCountry)
            .Include(ls => ls.Regions).ThenInclude(r => r.Country)
            .OrderBy(ls => ls.Id)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        var layoutStationIds = registered.ToLookup(r => r.ModuleId, r => r.LayoutStationId);
        var stations = StationsByModule(modules, layoutStations, (module, station) => layoutStationIds[module.Id].Contains(station.Id));

        // Who brings it: the participant it is registered on. The first one, should it be registered on several.
        var persons = registered.DistinctBy(r => r.ModuleId).ToDictionary(r => r.ModuleId, r => r.Person);

        return new(layout, [.. modules.Select(m => ForDrawing(m, m.ModuleDrawingId is int id ? drawings.GetValueOrDefault(id) : null, stations.GetValueOrDefault(m.Id), persons[m.Id]))]);
    }

    /// <summary>
    /// The module that is each station in the layout, so a station is there once: its primary module when that is registered, or else
    /// the module it was registered with, such as a shorter configuration of the station.
    /// </summary>
    private static Dictionary<int, LayoutStation> StationsByModule(IReadOnlyList<Module> modules, IReadOnlyList<LayoutStation> stations, Func<Module, LayoutStation, bool> isRegisteredWith)
    {
        var result = new Dictionary<int, LayoutStation>();
        foreach (var station in stations.DistinctBy(s => s.StationId))
        {
            var module = modules
                .Where(m => m.StationId == station.StationId)
                .OrderByDescending(m => m.Id == station.Station.PrimaryModuleId)
                .ThenByDescending(m => isRegisteredWith(m, station))
                .ThenBy(m => m.Id)
                .FirstOrDefault();
            if (module is not null) result[module.Id] = station;
        }
        return result;
    }

    private static LayoutModuleForDrawing ForDrawing(Module module, byte[]? drawing, LayoutStation? station, Person responsible)
    {
        var (file, hasDrawing) = ModuleDrawings.InLayout(drawing, module, station);
        return new(
            module.Id,
            hasDrawing,
            Json(file),
            hasDrawing ? null : JsonSerializer.SerializeToElement(ModuleForDrawingService.Parameters(module) with { IsOperationPlace = station is not null }, DrawingJsonContext.Default.AutoDrawParameters),
            [.. (station?.Regions ?? []).OrderBy(r => r.Id).Select(r => new StationRegion(r.Id, r.LocalName.OrNullIfEmpty ?? r.EnglishName, r.Country?.IsoCode?.ToUpperInvariant(), r.BackColor.OrNullIfEmpty))],
            responsible.Name().OrNullIfEmpty);
    }

    private static JsonElement Json(string text)
    {
        using var document = JsonDocument.Parse(text);
        return document.RootElement.Clone();
    }

    // A module of a participant who hasn't cancelled.
    private static readonly Expression<Func<LayoutModule, bool>> IsRegistered = lm => lm.LayoutParticipant.MeetingParticipant.CancellationTime == null;

    private IQueryable<Layout> Layouts(ModulesDbContext dbContext, ClaimsPrincipal? principal)
    {
        var now = timeProvider.LocalTime;
        var today = now.Date;
        var personId = principal.PersonId();
        var registered = dbContext.LayoutModules.Where(IsRegistered);
        return dbContext.Layouts.AsNoTracking()
            .Where(l => l.IsRegistrationPermitted && l.RegistrationOpeningDate <= now)
            .Where(l => l.Meeting.EndDate >= today && l.Meeting.Status != (int)MeetingStatus.Canceled)
            .Where(l => !l.Meeting.IsOrganiserInternal || personId > 0 && (
                l.Meeting.OrganiserGroup.GroupMembers.Any(gm => gm.PersonId == personId) ||
                l.Meeting.Participants.Any(p => p.PersonId == personId && p.CancellationTime == null)))
            .Where(l => registered.Any(lm => lm.LayoutParticipant.LayoutId == l.Id));
    }

    private async Task<IReadOnlyList<LayoutForDrawing>> ForDrawingAsync(ModulesDbContext dbContext, IQueryable<Layout> query, CancellationToken cancellationToken)
    {
        var layouts = await query
            .Include(l => l.Meeting).ThenInclude(m => m.OrganiserGroup).ThenInclude(g => g.Country)
            .Include(l => l.Meeting).ThenInclude(m => m.VenueLocality).ThenInclude(v => v.Country)
            .Include(l => l.PrimaryModuleStandard).ThenInclude(s => s.Scale)
            .OrderBy(l => l.Meeting.StartDate).ThenBy(l => l.Meeting.Name).ThenBy(l => l.Id)
            .ToListAsync(cancellationToken);
        var layoutIds = layouts.Select(l => l.Id).ToList();
        var modules = (await dbContext.LayoutModules.AsNoTracking()
            .Where(IsRegistered).Where(lm => layoutIds.Contains(lm.LayoutParticipant.LayoutId))
            .Select(lm => new { lm.LayoutParticipant.LayoutId, lm.ModuleId, HasDrawing = lm.Module.ModuleDrawingId != null })
            .Distinct()
            .ToListAsync(cancellationToken))
            .ToLookup(m => m.LayoutId);
        return [.. layouts.Select(l => ForDrawing(l, modules[l.Id].Count(), modules[l.Id].Count(m => m.HasDrawing)))];
    }

    private LayoutForDrawing ForDrawing(Layout layout, int numberOfModules, int numberOfDrawings)
    {
        var meeting = layout.Meeting;
        var venue = meeting.VenueLocality is { IsMeetingVenue: true } locality ? locality : null;
        return new(
            layout.Id,
            meeting.Id,
            meeting.Name,
            layout.ShortName.OrNullIfEmpty,
            layout.Theme.OrNullIfEmpty,
            meeting.CityName.OrNullIfEmpty ?? venue?.PostalName,
            meeting.VenueName.OrNullIfEmpty ?? venue?.Name,
            venue is null ? null : CatalogueIds.Locality(venue.Id),
            (venue?.Country ?? meeting.OrganiserGroup.Country)?.IsoCode?.ToUpperInvariant(),
            DateOnly.FromDateTime(meeting.StartDate),
            DateOnly.FromDateTime(meeting.EndDate),
            layout.PrimaryModuleStandard.ShortName,
            CatalogueIds.Standard(layout.PrimaryModuleStandardId),
            layout.PrimaryModuleStandard.Scale.ShortName,
            layout.FirstYear,
            layout.LastYear,
            layout.IsOpenForRegistration(timeProvider.LocalTime),
            DateOnly.FromDateTime(layout.ModuleRegistrationClosingDate()),
            numberOfModules,
            numberOfDrawings);
    }
}
