using ModuleRegistryData = Tellurian.Trains.Models.Drawings.ModuleRegistryData;
using RailSystem = Tellurian.Trains.Models.Drawings.RailSystem;

namespace ModulesRegistry.Services.Extensions;

/// <summary>What a module takes from its drawing when one is uploaded (<see cref="Implementations.ModuleDrawings"/>).</summary>
public static class ModuleExtensionsForDrawings
{
    extension(Module module)
    {
        /// <summary>
        /// Sets what comes from the module's drawing: the rail systems (<c>Is2R</c>, <c>Is3R</c>), the measures, the number of tracks
        /// through, and whether it is a duck-under, an end of line, a turntable or a signal module. What goes both ways is taken from
        /// the drawing only where the module has none, so an upload never clears what the Registry has.
        /// </summary>
        public void TakeFromDrawing(ModuleRegistryData shared)
        {
            ArgumentNullException.ThrowIfNull(shared);
            if (shared.RailSystems.Count > 0)
            {
                module.Is2R = shared.RailSystems.Contains(RailSystem.TwoRail);
                module.Is3R = shared.RailSystems.Contains(RailSystem.ThreeRail);
            }
            module.IsDuckunder = shared.IsDuckunder;
            module.IsEndOfLine = shared.IsEndOfLine;
            module.IsTurntable = shared.IsTurntable;
            module.IsSignalModule = shared.IsSignalModule;
            if (shared.NumberOfThroughTracks is int throughTracks) module.NumberOfThroughTracks = (short)throughTracks;
            if (shared.Measures is { } measures)
            {
                // The measures are taken along the drawing's main path. A drawing without one, such as a converted SketchUp drawing
                // of a shape whose centre line can't be told, has no length and tells nothing of them: the module keeps its own
                // (before 2.1.14 its radius, angle and straight were cleared).
                if (measures.Length is double length)
                {
                    module.Radius = measures.Radius;
                    module.Angle = measures.Angle;
                    module.Straight = measures.Straight;
                    module.Length = length;
                    if (measures.Width is double width) module.Width = width;
                }
                if (measures.NumberOfSections > 0) module.NumberOfSections = (short)measures.NumberOfSections;
                module.CorrectMeasures();
            }
            if (string.IsNullOrWhiteSpace(module.ConfigurationLabel)) module.ConfigurationLabel = shared.ConfigurationLabel;
            if (string.IsNullOrWhiteSpace(module.PackageLabel)) module.PackageLabel = shared.PackageLabel;
            if (string.IsNullOrWhiteSpace(module.Note)) module.Note = shared.Note;
            module.RepresentsFromYear ??= (short?)shared.RepresentsFromYear;
            module.RepresentsUptoYear ??= (short?)shared.RepresentsUptoYear;
            module.SpeedLimit ??= (short?)shared.SpeedLimit;
        }
    }

    extension(IQueryable<Module> modules)
    {
        /// <summary>
        /// With what is written into a module's drawing (<see cref="Implementations.ModuleDrawings.WithRegistryData(byte[], Module)"/>):
        /// the owners, and the station with its tracks, with their countries.
        /// </summary>
        public IQueryable<Module> IncludeForDrawing() => modules
            .Include(m => m.ModuleOwnerships).ThenInclude(mo => mo.Person).ThenInclude(p => p.Country)
            .Include(m => m.ModuleOwnerships).ThenInclude(mo => mo.Group).ThenInclude(g => g.Country)
            .Include(m => m.Station).ThenInclude(s => s.StationTracks)
            .Include(m => m.Station).ThenInclude(s => s.Region).ThenInclude(r => r.Country)
            .AsSplitQuery();
    }
}
