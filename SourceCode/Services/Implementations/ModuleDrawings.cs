using System.Text;
using Tellurian.Trains.Models.Drawings.Json;
using Tellurian.Trains.Models.Layouts;
using Tellurian.Trains.Models.Layouts.Json;
using DrawnModule = Tellurian.Trains.Models.Drawings.Module;
using ModuleRegistryData = Tellurian.Trains.Models.Drawings.ModuleRegistryData;
using ModuleRegistryDataWriting = Tellurian.Trains.Models.Drawings.ModuleRegistryDataWriting;
using Station = ModulesRegistry.Data.Station;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// The drawing of a module: a module file from Module Draw (<c>.module.json</c>), checked with the module importer when uploaded.
/// What it shares with the module's row is stated once by <see cref="ModuleRegistryData"/> (Schedules, Documentation/ModelSurfaceAnalysis.md 4.2):
/// on upload the module takes what comes from the drawing (<see cref="Extensions.ModuleExtensionsForDrawings"/>), and the drawing gets what the
/// Registry owns or shares (<see cref="WithRegistryData"/>), before it is stored (2026-12-11) and again when it is read.
/// </summary>
public static class ModuleDrawings
{
    public const string FileExtension = LocalityDrawings.FileExtension;
    public const string ContentType = LocalityDrawings.ContentType;

    /// <summary>
    /// The resource key of why <paramref name="content"/> isn't a drawing of the module <paramref name="moduleId"/>, or null when it is:
    /// a file that the module importer can't read, or one whose Registry reference names another module (a copied file).
    /// </summary>
    public static string? ErrorKey(byte[] content, int moduleId) =>
        ErrorKey(content) ?? (IsOfAnotherModule(content, moduleId) ? "ModuleDrawingOfAnotherModule" : null);

    /// <summary>
    /// The resource key of why <paramref name="content"/> isn't a module drawing, or null when it is, whatever module its Registry
    /// reference names: an upload on the module page may start from the drawing of another module (2026-12-01).
    /// </summary>
    public static string? ErrorKey(byte[] content)
    {
        var result = new ModuleImporter().Import(Text(content));
        if (result.IsSuccess) return null;
        return result.Messages.FirstOrDefault()?.Code switch
        {
            FileErrorCode.NewerVersion or FileErrorCode.MigrationMissing => "ModuleDrawingNewerVersion",
            _ => "NotAModuleDrawing",
        };
    }

    /// <summary>True when <paramref name="content"/> is a module file whose Registry reference names another module.</summary>
    public static bool IsOfAnotherModule(byte[] content, int moduleId)
    {
        var result = new ModuleImporter().Import(Text(content));
        return result.IsSuccess && result.Item.Module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId) is int id && id != moduleId;
    }

    /// <summary>
    /// The module file with only the Registry's external reference changed to name the module <paramref name="moduleId"/>. The content
    /// as stored, when it can't be read.
    /// </summary>
    public static byte[] WithModuleId(byte[] content, int moduleId)
    {
        var result = new ModuleImporter().Import(Text(content));
        if (result.IsFailure) return content;
        var file = result.Item;
        file.Module.ExternalReferences = ExternalReferences.WithModuleRegistryId(file.Module.ExternalReferences, ExternalReferences.ModuleId, moduleId);
        return Encoding.UTF8.GetBytes(new ModuleExporter().Write(file, ExportOptions.Default));
    }

    /// <summary>
    /// What the module file shares with the module's row, read and derived from it; null when it can't be read, an exit's end
    /// profile isn't embedded in it, or its geometry can't be worked out.
    /// </summary>
    public static ModuleRegistryData? SharedData(byte[] content)
    {
        var result = new ModuleImporter().Import(Text(content));
        return result.IsFailure ? null : SharedData(result.Item);
    }

    private static ModuleRegistryData? SharedData(ModuleFileContent file)
    {
        try
        {
            return ModuleRegistryData.From(file);
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// The names of the module's owners, as written into its drawing; null when it has none. The owners must be loaded with their
    /// person and group.
    /// </summary>
    public static string? OwnerNames(Module module) =>
        module.ModuleOwnerships?.Any(mo => mo.OwnedShare > 0) == true ? module.ModuleOwnerships.OwnerNames() : null;

    /// <summary>
    /// The module file with what the Registry owns or shares written into it, both when a drawing is uploaded (also again) and when it
    /// is read. The Registry is authoritative for the module's identity (2026-12-11): its id in the Registry's external reference, its
    /// name, the names of its owners, the owner's prefix, its number and whether that is a FREMO designation are always the Registry's,
    /// also when the Registry has none. The owners must be loaded with their person and group. Of the other shared values (labels, note,
    /// period, speed limit) one the Registry lacks keeps the drawing's; the stand-alone, end profile switcher, functional and landscape
    /// states are the Registry's. The drawing's geometry and what comes from it are never changed. The content as stored, when it
    /// can't be read.
    /// </summary>
    /// <param name="content">The module file.</param>
    /// <param name="module">
    /// The module in the Registry. When it is its station's primary module, loaded with the station and its tracks, they are written too
    /// (<see cref="StationExtensionsForDrawings"/>, 2026-12-12).
    /// </param>
    /// <remarks>
    /// Left as the drawing has it, until the apps agree: the standard, which the drawing embeds with more than the Registry's id
    /// gives (Schedules, Documentation/CrossAppReview.md 3).
    /// </remarks>
    public static byte[] WithRegistryData(byte[] content, Module module)
    {
        ArgumentNullException.ThrowIfNull(module);
        var result = new ModuleImporter().Import(Text(content));
        if (result.IsFailure) return content;
        return Encoding.UTF8.GetBytes(WithRegistryData(result.Item, module, OwnStation(module)));
    }

    /// <summary>
    /// The module file of a module registered for a layout, as <see cref="WithRegistryData(byte[], Module)"/> gives it, but with the
    /// station it has there, <paramref name="station"/>, called what it is called in the layout. A module without a drawing, or with
    /// one that can't be read, gives a module file without a drawing: the module with its station and tracks only. Its standard must
    /// be loaded, with the scale.
    /// </summary>
    /// <returns>The text of the module file, and whether it has a drawing.</returns>
    internal static (string File, bool HasDrawing) InLayout(byte[]? content, Module module, LayoutStation? station)
    {
        ArgumentNullException.ThrowIfNull(module);
        var file = FileOf(content, module);
        return (WithRegistryData(file, module, station?.Station, station), file.Module.HasDrawing);
    }

    /// <summary>
    /// The module file to change in Module Draw and upload again, as <see cref="WithRegistryData(byte[], Module)"/> gives it. A module
    /// without a drawing, or with one that can't be read, gives a module file without a drawing, to draw it in: the module with its
    /// station and tracks only (2026-12-12). Its standard must be loaded, with the scale.
    /// </summary>
    internal static string ToEdit(byte[]? content, Module module)
    {
        ArgumentNullException.ThrowIfNull(module);
        return WithRegistryData(FileOf(content, module), module, OwnStation(module));
    }

    private static ModuleFileContent FileOf(byte[]? content, Module module) =>
        content is not null && new ModuleImporter().Import(Text(content)) is { IsSuccess: true } result ? result.Item : new() { Module = WithoutDrawing(module) };

    /// <summary>The station that the module is the primary module of.</summary>
    private static Station? OwnStation(Module module) => module.Station is { } station && station.PrimaryModuleId == module.Id ? station : null;

    private static DrawnModule WithoutDrawing(Module module) => new()
    {
        Name = module.FullName,
        Standard = new()
        {
            Id = CatalogueIds.Standard(module.Standard.Id),
            ShortName = module.Standard.ShortName,
            Scale = new() { ShortName = module.Standard.Scale.ShortName, Denominator = module.Standard.Scale.Denominator },
        },
        NumberOfThroughTracks = module.NumberOfThroughTracks,
        IsTurntable = module.IsTurntable,
        IsSignalModule = module.IsSignalModule,
    };

    private static string WithRegistryData(ModuleFileContent file, Module module, Station? station, LayoutStation? inLayout = null)
    {
        var prefix = module.OwnerPrefix();
        var ownerNames = OwnerNames(module);
        if (SharedData(file) is { } shared)
        {
            file = ModuleRegistryDataWriting.WithRegistryData(file, shared with
            {
                Name = string.IsNullOrWhiteSpace(module.FullName) ? shared.Name : module.FullName,
                ConfigurationLabel = string.IsNullOrWhiteSpace(module.ConfigurationLabel) ? shared.ConfigurationLabel : module.ConfigurationLabel,
                PackageLabel = string.IsNullOrWhiteSpace(module.PackageLabel) ? shared.PackageLabel : module.PackageLabel,
                Note = string.IsNullOrWhiteSpace(module.Note) ? shared.Note : module.Note,
                RepresentsFromYear = module.RepresentsFromYear ?? shared.RepresentsFromYear,
                RepresentsUptoYear = module.RepresentsUptoYear ?? shared.RepresentsUptoYear,
                SpeedLimit = module.SpeedLimit ?? shared.SpeedLimit,
                ModuleOwners = ownerNames,
                Prefix = prefix,
                Number = module.FremoNumber,
                HasFremoDesignation = module.HasFremoDesignation(),
                IsEndProfileSwitcher = module.IsEndProfileSwitcher,
                IsStandAlone = module.IsStandAlone,
                FunctionalState = module.FunctionalState,
                LandscapeState = module.LandscapeState,
            });
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(module.FullName)) file.Module.Name = module.FullName;
            file.Module.ModuleOwners = ownerNames;
            file.Module.Prefix = prefix;
            file.Module.Number = module.FremoNumber;
            file.Module.HasFremoDesignation = module.HasFremoDesignation();
        }
        file.Module.ExternalReferences = ExternalReferences.WithModuleRegistryId(file.Module.ExternalReferences, ExternalReferences.ModuleId, module.Id);
        station?.WriteTo(file.Module, CountryCode(module, station, inLayout), inLayout);
        return new ModuleExporter().Write(file, ExportOptions.Default);
    }

    /// <summary>The station's country: in the layout, else of its region, else of the module's principal owner, as far as they are loaded.</summary>
    private static string? CountryCode(Module module, Station station, LayoutStation? inLayout) =>
        (inLayout?.OtherCountry ?? station.Region?.Country ?? module.PrincipalOwner() switch
        {
            { Person: { } person } => person.Country,
            { Group: { } group } => group.Country,
            _ => null,
        })?.IsoCode.OrNullIfEmpty;

    /// <summary>The station takes its tracks from the module file (<see cref="StationExtensionsForDrawings"/>); nothing when it can't be read.</summary>
    public static void TakeTracks(byte[] content, Station station)
    {
        ArgumentNullException.ThrowIfNull(station);
        var result = new ModuleImporter().Import(Text(content));
        if (result.IsSuccess) station.TakeTracksFrom(result.Item.Module);
    }

    /// <summary>The owner's prefix as the module file has it; null when it has none or can't be read.</summary>
    public static string? Prefix(byte[] content)
    {
        var result = new ModuleImporter().Import(Text(content));
        return result.IsFailure ? null : result.Item.Module.Prefix;
    }

    /// <summary>The module's revision, which Module Draw steps up when it is saved; none for a file that can't be read.</summary>
    public static int? Revision(byte[] content)
    {
        var result = new ModuleImporter().Import(Text(content));
        return result.IsFailure ? null : result.Item.Module.Revision;
    }

    /// <summary>The text of a module file, without a byte order mark.</summary>
    public static string Text(byte[] content) => LocalityDrawings.Text(content);
}

/// <summary>How saving a module drawing from Module Draw went (<see cref="DocumentService.SaveModuleDrawingAsync"/>).</summary>
public enum ModuleDrawingUploadStatus
{
    Saved,
    NotFound,
    NotAuthorised,
    TooLarge,
    /// <summary>Not a module file the importer reads, or one that names another module.</summary>
    Invalid,
    /// <summary>The stored drawing is another one with the same or a higher revision.</summary>
    Conflict,
}

/// <summary>The outcome of saving a module drawing, with the resource key of the reason when it wasn't saved.</summary>
public sealed record ModuleDrawingUpload(ModuleDrawingUploadStatus Status, string? MessageKey = null);
