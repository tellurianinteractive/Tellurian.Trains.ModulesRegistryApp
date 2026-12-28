using System.Text.Json;

namespace ModulesRegistry.Data.Api;

/// <summary>A layout at a meeting with registered modules, to be planned in Module Draw.</summary>
/// <param name="Id">The layout's id, for getting its modules.</param>
/// <param name="MeetingId">The meeting's id.</param>
/// <param name="MeetingName">The meeting's name.</param>
/// <param name="Name">The layout's own name, when it has one.</param>
/// <param name="Theme">The layout's theme, as the organiser wrote it.</param>
/// <param name="City">Where the meeting is.</param>
/// <param name="Venue">The name of the meeting venue.</param>
/// <param name="VenueLocalityId">The venue's GUID in the catalogue (<c>/api/catalogue</c>), when it is a registered meeting venue.</param>
/// <param name="CountryCode">The two-letter code of the venue's country, or else the organiser's.</param>
/// <param name="StartDate">The meeting's first day.</param>
/// <param name="EndDate">The meeting's last day.</param>
/// <param name="Standard">The short name of the layout's preferred module standard.</param>
/// <param name="StandardId">The standard's GUID in the catalogue.</param>
/// <param name="Scale">The short name of the layout's scale.</param>
/// <param name="FirstYear">The first year of the layout's period.</param>
/// <param name="LastYear">The last year of the layout's period.</param>
/// <param name="IsOpenForRegistration">Whether registration is open, so modules may still be added or removed by the participants.</param>
/// <param name="ModuleRegistrationClosingDate">The last day for registering modules.</param>
/// <param name="NumberOfModules">How many modules are registered.</param>
/// <param name="NumberOfDrawings">How many of them have a Module Draw drawing.</param>
public record LayoutForDrawing(
    int Id,
    int MeetingId,
    string MeetingName,
    string? Name,
    string? Theme,
    string? City,
    string? Venue,
    Guid? VenueLocalityId,
    string? CountryCode,
    DateOnly StartDate,
    DateOnly EndDate,
    string Standard,
    Guid StandardId,
    string Scale,
    int? FirstYear,
    int? LastYear,
    bool IsOpenForRegistration,
    DateOnly ModuleRegistrationClosingDate,
    int NumberOfModules,
    int NumberOfDrawings);

/// <summary>All modules registered for a layout, to be planned in Module Draw.</summary>
public record LayoutModulesForDrawing(LayoutForDrawing Layout, IReadOnlyList<LayoutModuleForDrawing> Modules);

/// <summary>A module registered for a layout.</summary>
/// <param name="ModuleId">The module's id in the Registry, also in the file's external references.</param>
/// <param name="HasDrawing">Whether <paramref name="File"/> has a drawing.</param>
/// <param name="File">
/// The module file in Module Draw's format: the module with its owners, its station and tracks when it has one, and its drawing when
/// there is one.
/// </param>
/// <param name="AutoDraw">For a module without a drawing: the data it can be auto-drawn from, in Module Draw's format.</param>
/// <param name="Regions">The regions the module's station, mostly a shadow station, stands for in the layout.</param>
/// <param name="ResponsiblePerson">
/// The name of the participant the module is registered on, who brings it to the meeting: always a person, and not always an owner.
/// </param>
public record LayoutModuleForDrawing(int ModuleId, bool HasDrawing, JsonElement File, JsonElement? AutoDraw, IReadOnlyList<StationRegion> Regions, string? ResponsiblePerson = null);

/// <summary>A region that a station stands for in a layout.</summary>
public record StationRegion(int Id, string Name, string? CountryCode, string? BackgroundColor);
