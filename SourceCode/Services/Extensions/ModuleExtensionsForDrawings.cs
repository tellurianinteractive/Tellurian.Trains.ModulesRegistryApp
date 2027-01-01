using ModuleRegistryData = Tellurian.Trains.Models.Drawings.ModuleRegistryData;
using ModuleRegistryDimensions = Tellurian.Trains.Models.Drawings.ModuleRegistryDimensions;
using ModuleShape = Tellurian.Trains.Models.Drawings.ModuleShape;
using RailSystem = Tellurian.Trains.Models.Drawings.RailSystem;

namespace ModulesRegistry.Services.Extensions;

/// <summary>What a module takes from its drawing when one is uploaded (<see cref="Implementations.ModuleDrawings"/>).</summary>
public static class ModuleExtensionsForDrawings
{
    private const double LengthTolerance = 10;
    private const double RelativeLengthTolerance = 0.02;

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
            if (shared.Measures is { NumberOfSections: > 0 } measures) module.NumberOfSections = (short)measures.NumberOfSections;
            if (shared.Dimensions is { } dimensions) module.TakeDimensions(dimensions);
            if (string.IsNullOrWhiteSpace(module.ConfigurationLabel)) module.ConfigurationLabel = shared.ConfigurationLabel;
            if (string.IsNullOrWhiteSpace(module.PackageLabel)) module.PackageLabel = shared.PackageLabel;
            if (string.IsNullOrWhiteSpace(module.Note)) module.Note = shared.Note;
            module.RepresentsFromYear ??= (short?)shared.RepresentsFromYear;
            module.RepresentsUptoYear ??= (short?)shared.RepresentsUptoYear;
            module.SpeedLimit ??= (short?)shared.SpeedLimit;
        }

        /// <summary>
        /// Sets the module's dimensions to those of its drawing. A module they can't describe, such as one with more than two end plates,
        /// gets only the length along its tracks, and its drawing is referred to instead (<see cref="ModuleExtensions.HasDimensionsInDrawing"/>). When the
        /// drawing doesn't tell the shape for sure, the module keeps the dimensions entered, unless the drawn length contradicts them.
        /// </summary>
        /// <returns>True when a dimension was changed.</returns>
        public bool TakeDimensions(ModuleRegistryDimensions dimensions)
        {
            ArgumentNullException.ThrowIfNull(dimensions);
            if (dimensions.Shape == ModuleShape.Unknown && (dimensions.Length is not double drawn || module.HasLengthNear(drawn))) return false;
            var before = (module.Radius, module.Angle, module.Straight, module.Length, module.Width);
            module.Radius = dimensions.Radius;
            module.Angle = dimensions.Angle;
            module.Straight = dimensions.Straight;
            module.Length = dimensions.Length ?? 0; // None when no tracks join the end plates: an earlier length was of other dimensions.
            // A regular module whose outline can't be told keeps its width.
            if (dimensions.Shape != ModuleShape.Regular || dimensions.Width.HasValue) module.Width = dimensions.Width;
            module.CorrectMeasures();
            return before != (module.Radius, module.Angle, module.Straight, module.Length, module.Width);
        }

        /// <summary>Whether the dimensions entered give the drawn length: a track beside the centre line of a curve is a little longer or shorter.</summary>
        private bool HasLengthNear(double drawnLength) =>
            module.HasDimensions() && Math.Abs(module.TotalLength() - drawnLength) <= Math.Max(LengthTolerance, drawnLength * RelativeLengthTolerance);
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
