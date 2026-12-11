using System.Text;
using Tellurian.Trains.Models.Drawings.Json;
using Tellurian.Trains.Models.Layouts;
using Tellurian.Trains.Models.Layouts.Json;
using ModuleRegistryData = Tellurian.Trains.Models.Drawings.ModuleRegistryData;
using ModuleRegistryDataWriting = Tellurian.Trains.Models.Drawings.ModuleRegistryDataWriting;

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
    /// What the module file shares with the module's row, read and derived from it; null when it can't be read or an exit's end
    /// profile isn't embedded in it.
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
        catch (KeyNotFoundException)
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
    /// <remarks>
    /// Left as the drawing has it, until the apps agree: the standard, which the drawing embeds with more than the Registry's id
    /// gives (Schedules, Documentation/CrossAppReview.md 3).
    /// </remarks>
    public static byte[] WithRegistryData(byte[] content, Module module)
    {
        ArgumentNullException.ThrowIfNull(module);
        var result = new ModuleImporter().Import(Text(content));
        if (result.IsFailure) return content;
        var file = result.Item;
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
        return Encoding.UTF8.GetBytes(new ModuleExporter().Write(file, ExportOptions.Default));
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
