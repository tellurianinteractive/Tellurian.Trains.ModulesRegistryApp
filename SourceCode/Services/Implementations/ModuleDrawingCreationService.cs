using System.Text;
using Tellurian.Trains.Drawing.Model.AutoDraw;
using Tellurian.Trains.Models.Drawings.Json;
using Tellurian.Trains.Models.Layouts;
using AutoDrawExit = Tellurian.Trains.Models.Drawings.AutoDrawExit;
using CurveSides = Tellurian.Trains.Models.Drawings.CurveSides;
using ExportOptions = Tellurian.Trains.Models.Layouts.ExportOptions;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// Creates the drawing of a module that has none from what the Registry has (decided 2026-12-11): the end profiles the user chooses
/// for its ends, and otherwise its measures, the same data Module Draw auto-draws from (<see cref="ModuleForDrawingService.Parameters"/>).
/// It is drawn with Module Draw's own auto-draw (<see cref="ModuleAutoDraw"/>, the package Tellurian.Trains.Drawing.Model) and the
/// Registry's catalogue (<see cref="ModuleCatalogueService"/>), and saved as an uploaded drawing (<see cref="DocumentService"/>), so the
/// Registry's data is written into it and the module takes what comes from it. Only for those who may edit the module.
/// </summary>
public sealed class ModuleDrawingCreationService(IDbContextFactory<ModulesDbContext> factory, ModuleCatalogueService catalogueService, DocumentService documentService)
{
    /// <summary>
    /// What a drawing of the module <paramref name="moduleId"/> is created from: its ends, each with the end profile proposed for it,
    /// and the end profiles to choose from. Null when the module isn't found, already has a drawing, or the user may not edit it.
    /// </summary>
    public async Task<ModuleDrawingCreationData?> GetAsync(ClaimsPrincipal? principal, int moduleId)
    {
        using var dbContext = await factory.CreateDbContextAsync();
        var module = await ModuleAsync(dbContext, moduleId);
        if (module is null || module.ModuleDrawingId.HasValue || !await dbContext.MayEditModuleAsync(principal, moduleId)) return null;
        var choices = await ChoicesAsync(dbContext, module);
        return new(module, Ends(module, choices), choices);
    }

    /// <summary>
    /// Draws the module <paramref name="moduleId"/> with the end profiles <paramref name="endProfileIds"/>, one per end in the order
    /// <see cref="GetAsync"/> gives them, and saves the drawing. A curve gets straight long sides with <paramref name="hasStraightSides"/>,
    /// otherwise sides that follow it. Not saved, with the resource key of why and auto-draw's notes, when an end has no end profile
    /// or the module can't be drawn whole from its measures.
    /// </summary>
    public async Task<ModuleDrawingCreationResult> CreateAsync(ClaimsPrincipal? principal, int moduleId, IReadOnlyList<int?> endProfileIds, bool hasStraightSides = false)
    {
        ArgumentNullException.ThrowIfNull(endProfileIds);
        using var dbContext = await factory.CreateDbContextAsync();
        var module = await ModuleAsync(dbContext, moduleId);
        if (module is null) return Failed("NoRecordsToDisplay");
        if (module.ModuleDrawingId.HasValue) return Failed("ModuleHasDrawing");
        if (!await dbContext.MayEditModuleAsync(principal, moduleId)) return Failed("NotAuthorised");
        var choices = await ChoicesAsync(dbContext, module);
        var ends = Ends(module, choices);
        if (endProfileIds.Count != ends.Count || endProfileIds.Any(id => id is null || choices.All(c => c.Id != id))) return Failed("SelectEndProfileForEveryEnd");

        var parameters = ModuleForDrawingService.Parameters(module) with
        {
            Exits = [.. ends.Select((end, i) => Exit(end.Label, choices.Single(c => c.Id == endProfileIds[i])))],
            CurveSides = hasStraightSides && HasCurve(module) ? CurveSides.Straight : CurveSides.Curved,
        };
        var catalogue = await catalogueService.CatalogueAsync();
        var drawing = ModuleAutoDraw.Create(parameters, catalogue);
        var notes = Notes(drawing);
        if (drawing.Module is not { } drawn || drawing.Status is AutoDrawStatus.NeedsManualCompletion or AutoDrawStatus.NeedsManualDrawing)
            return Failed("ModuleDrawingNotCreated", notes);
        if (drawn.Drawing.EndPlates.Any(p => drawn.Drawing.ExitsOn(p.Id).Count == 0)) return Failed("ModuleDrawingNotCreated", notes);

        // Which of the station's tracks the drawn ones are is for the user to say in Module Draw.
        if (module.Station is { } station && station.StationTracks.Count > 0) drawn.RemoveTracks();
        drawn.ExternalReferences = ExternalReferences.WithModuleRegistryId(drawn.ExternalReferences, ExternalReferences.ModuleId, moduleId);
        var content = Encoding.UTF8.GetBytes(new ModuleExporter().Write(ModuleFileContent.Create(drawn, catalogue.FindEndProfile), ExportOptions.Default));
        var (count, message, _) = await documentService.SaveAsync(principal, content, new Module { Id = moduleId }, ModuleDrawings.FileExtension, DocumentService.MaxModuleDrawingSize);
        return count > 0 ? new(true, null, notes) : Failed(message ?? "SaveFailed", notes);
    }

    private static Task<Module?> ModuleAsync(ModulesDbContext dbContext, int moduleId) =>
        dbContext.Modules.AsNoTracking()
            .Include(m => m.Standard)
            .Include(m => m.Station).ThenInclude(s => s.StationTracks)
            .Include(m => m.ModuleExits).ThenInclude(e => e.EndProfile)
            .Include(m => m.ModuleOwnerships).ThenInclude(mo => mo.Person)
            .Include(m => m.ModuleOwnerships).ThenInclude(mo => mo.Group)
            .AsSplitQuery()
            .SingleOrDefaultAsync(m => m.Id == moduleId);

    /// <summary>
    /// The end profiles of the module's scale that have a drawing, which auto-draw needs for the end plates: those of the module's
    /// standard first.
    /// </summary>
    private static async Task<IReadOnlyList<ModuleDrawingEndProfileChoice>> ChoicesAsync(ModulesDbContext dbContext, Module module)
    {
        var profiles = await dbContext.ModuleEndProfiles.AsNoTracking()
            .Where(p => p.ScaleId == module.ScaleId && p.DrawingId != null)
            .Select(p => new { p.Id, p.Designation, p.ModuleStandardId, p.NumberOfTracks, p.IsDefault })
            .ToListAsync();
        return [.. profiles
            .Select(p => new ModuleDrawingEndProfileChoice(p.Id, p.Designation, p.ModuleStandardId == module.StandardId, p.NumberOfTracks, p.IsDefault))
            .OrderByDescending(p => p.IsOfStandard)
            .ThenBy(p => p.Designation, StringComparer.CurrentCultureIgnoreCase)];
    }

    /// <summary>
    /// The module's ends: its registered exits, or else two ends, A and B, one for an end of line module. Each is proposed the end
    /// profile of its registered exit, or else the one of the module's standard with its number of through tracks.
    /// </summary>
    internal static IReadOnlyList<ModuleDrawingEnd> Ends(Module module, IReadOnlyList<ModuleDrawingEndProfileChoice> choices)
    {
        var proposed = Proposed(module, choices);
        if (module.ModuleExits.Count > 0)
            return [.. module.ModuleExits.OrderBy(e => e.Id).Select(e => new ModuleDrawingEnd(e.Label, choices.Any(c => c.Id == e.EndProfileId) ? e.EndProfileId : proposed))];
        return module.IsEndOfLine ? [new("A", proposed)] : [new("A", proposed), new("B", proposed)];
    }

    private static int? Proposed(Module module, IReadOnlyList<ModuleDrawingEndProfileChoice> choices)
    {
        var fitting = choices.Where(c => c.IsOfStandard && c.NumberOfTracks == module.NumberOfThroughTracks).ToList();
        return (fitting.FirstOrDefault(c => c.IsDefault) ?? (fitting.Count == 1 ? fitting[0] : null))?.Id;
    }

    /// <summary>Whether the module turns, so its long sides can be drawn straight (<see cref="CurveSides.Straight"/>).</summary>
    internal static bool HasCurve(Module module) => module.Angle is not null and not 0;

    private static AutoDrawExit Exit(string label, ModuleDrawingEndProfileChoice endProfile) => new()
    {
        Label = label,
        EndProfile = endProfile.Designation,
        EndProfileId = CatalogueIds.EndProfile(endProfile.Id),
    };

    /// <summary>Auto-draw's notes for the user, in English: what was assumed and what is wrong; not that the exits were inferred.</summary>
    private static IReadOnlyList<string> Notes(AutoDrawResult drawing) =>
        [.. drawing.Notes.Where(n => n.Code != AutoDrawNoteCode.ExitsInferred).Select(n => n.Message)];

    private static ModuleDrawingCreationResult Failed(string messageKey, IReadOnlyList<string>? notes = null) => new(false, messageKey, notes ?? []);
}

/// <summary>An end of a module to draw, with its label and the end profile proposed for it, if any.</summary>
public sealed record ModuleDrawingEnd(string Label, int? EndProfileId);

/// <summary>An end profile that a module's end can be drawn with.</summary>
public sealed record ModuleDrawingEndProfileChoice(int Id, string Designation, bool IsOfStandard, int? NumberOfTracks, bool IsDefault);

/// <summary>What a module's drawing is created from (<see cref="ModuleDrawingCreationService.GetAsync"/>).</summary>
public sealed record ModuleDrawingCreationData(Module Module, IReadOnlyList<ModuleDrawingEnd> Ends, IReadOnlyList<ModuleDrawingEndProfileChoice> EndProfiles)
{
    /// <summary>Whether the module has a curve, whose long sides can be drawn straight.</summary>
    public bool HasCurve => ModuleDrawingCreationService.HasCurve(Module);
}

/// <summary>How creating a module's drawing went, with auto-draw's notes (<see cref="ModuleDrawingCreationService.CreateAsync"/>).</summary>
public sealed record ModuleDrawingCreationResult(bool IsSaved, string? MessageKey, IReadOnlyList<string> Notes);