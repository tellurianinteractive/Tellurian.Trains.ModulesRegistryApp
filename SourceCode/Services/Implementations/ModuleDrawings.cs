using System.Text;
using Tellurian.Trains.Schedules.Exporters.Drawing;
using Tellurian.Trains.Schedules.Exporters.Interfaces;
using Tellurian.Trains.Schedules.Importers.Drawing;
using Tellurian.Trains.Schedules.Model.Drawings.Files;
using Tellurian.Trains.Schedules.Model.Files;
using Tellurian.Trains.Schedules.Model.Layouts;
using ModuleRegistryData = Tellurian.Trains.Schedules.Model.Drawings.ModuleRegistryData;
using ModuleRegistryDataWriting = Tellurian.Trains.Schedules.Model.Drawings.ModuleRegistryDataWriting;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// The drawing of a module: a module file from Module Draw (<c>.module.json</c>), checked with the module importer when uploaded.
/// It is stored as uploaded. What it shares with the module's row is stated once by <see cref="ModuleRegistryData"/> (Schedules,
/// Documentation/ModelSurfaceAnalysis.md 4.2): on upload the module takes what comes from the drawing (<see cref="Extensions.ModuleExtensionsForDrawings"/>),
/// and when it is read the drawing gets what the Registry owns or shares (<see cref="WithRegistryData"/>).
/// </summary>
public static class ModuleDrawings
{
    public const string FileExtension = HallDrawings.FileExtension;
    public const string ContentType = HallDrawings.ContentType;

    /// <summary>
    /// The resource key of why <paramref name="content"/> isn't a drawing of the module <paramref name="moduleId"/>, or null when it is:
    /// a file that the module importer can't read, or one whose Registry reference names another module (a copied file).
    /// </summary>
    public static string? ErrorKey(byte[] content, int moduleId)
    {
        var result = new ModuleImporter().Import(Text(content));
        if (result.IsFailure)
        {
            return result.Messages.FirstOrDefault()?.Code switch
            {
                FileErrorCode.NewerVersion or FileErrorCode.MigrationMissing => "ModuleDrawingNewerVersion",
                _ => "NotAModuleDrawing",
            };
        }
        var referredId = result.Item.Module.ExternalReferences.ModuleRegistryId(ExternalReferences.ModuleId);
        return referredId is int id && id != moduleId ? "ModuleDrawingOfAnotherModule" : null;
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
    /// The module file with what the Registry owns or shares written into it: the module's id in the Registry's external reference,
    /// the names of its owners, its name, labels, note, period, speed limit, and its stand-alone, end profile switcher, functional
    /// and landscape states. A shared value the Registry lacks keeps the drawing's. The drawing's geometry and what comes from it
    /// are never changed. The content as stored, when it can't be read.
    /// </summary>
    /// <remarks>
    /// Left as the drawing has them, until the apps agree: the standard, which the drawing embeds with more than the Registry's id
    /// gives, and the prefix and number, whose formats differ (Schedules, Documentation/CrossAppReview.md 3).
    /// </remarks>
    public static byte[] WithRegistryData(byte[] content, Module module, string? ownerNames)
    {
        ArgumentNullException.ThrowIfNull(module);
        var result = new ModuleImporter().Import(Text(content));
        if (result.IsFailure) return content;
        var file = result.Item;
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
                ModuleOwners = ownerNames ?? shared.ModuleOwners,
                IsEndProfileSwitcher = module.IsEndProfileSwitcher,
                IsStandAlone = module.IsStandAlone,
                FunctionalState = module.FunctionalState,
                LandscapeState = module.LandscapeState,
            });
        }
        else if (ownerNames is not null)
        {
            file.Module.ModuleOwners = ownerNames;
        }
        file.Module.ExternalReferences = ExternalReferences.WithModuleRegistryId(file.Module.ExternalReferences, ExternalReferences.ModuleId, module.Id);
        return Encoding.UTF8.GetBytes(new ModuleExporter().Write(file, ExportOptions.Default));
    }

    /// <summary>The text of a module file, without a byte order mark.</summary>
    public static string Text(byte[] content) => HallDrawings.Text(content);
}
