using System.Text;
using System.Text.Json;
using Tellurian.Trains.Models.Drawings.Json;
using Tellurian.Trains.Models.Layouts;
using Tellurian.Trains.Models.Layouts.Json;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// The locality drawing of a meeting venue: a locality drawing file from Module Draw (<c>.locality.json</c>, or <c>.hall.json</c> from
/// earlier versions), checked with the locality drawing importer when uploaded.
/// It is stored as uploaded; what the Registry knows about the locality is written into it when it is read (<see cref="WithRegistryData"/>).
/// </summary>
public static class LocalityDrawings
{
    public const string FileExtension = "json";
    public const string ContentType = "application/json";

    /// <summary>The Registry's entry in the file's external references (one entry per system, which Module Draw keeps unchanged).</summary>
    public const string ExternalReferenceKey = "moduleRegistry";

    /// <summary>The resource key of why <paramref name="content"/> isn't a locality drawing that can be read, or null when it is.</summary>
    public static string? ErrorKey(byte[] content)
    {
        var result = new LocalityDrawingImporter().Import(Text(content));
        if (result.IsSuccess) return null;
        return result.Messages.FirstOrDefault()?.Code switch
        {
            FileErrorCode.NewerVersion or FileErrorCode.MigrationMissing => "LocalityDrawingNewerVersion",
            _ => "NotALocalityDrawing",
        };
    }

    /// <summary>
    /// The locality drawing file with what the Registry knows about the locality: the drawing's name and address are the locality's, and the
    /// Registry's external reference holds the locality's id. The content as stored, when it can't be read.
    /// </summary>
    public static byte[] WithRegistryData(byte[] content, Locality locality)
    {
        var result = new LocalityDrawingImporter().Import(Text(content));
        if (result.IsFailure) return content;
        var drawing = result.Item;
        drawing.Name = locality.Name;
        drawing.Address = locality.FullAddress.OrNullIfEmpty;
        drawing.ExternalReferences = ExternalReferences.WithModuleRegistryId(drawing.ExternalReferences, ExternalReferences.LocalityId, locality.Id);
        return Encoding.UTF8.GetBytes(new LocalityDrawingExporter().Write(drawing, ExportOptions.Default));
    }

    /// <summary>
    /// The locality drawing file with only the Registry's external reference changed to name the locality <paramref name="localityId"/>.
    /// The content as stored, when it can't be read.
    /// </summary>
    public static byte[] WithLocalityId(byte[] content, int localityId)
    {
        var result = new LocalityDrawingImporter().Import(Text(content));
        if (result.IsFailure) return content;
        var drawing = result.Item;
        drawing.ExternalReferences = ExternalReferences.WithModuleRegistryId(drawing.ExternalReferences, ExternalReferences.LocalityId, localityId);
        return Encoding.UTF8.GetBytes(new LocalityDrawingExporter().Write(drawing, ExportOptions.Default));
    }

    /// <summary>The drawing's revision, which Module Draw steps up when it is saved; none for a file that can't be read.</summary>
    public static int? Revision(byte[] content)
    {
        var result = new LocalityDrawingImporter().Import(Text(content));
        return result.IsFailure ? null : result.Item.Revision;
    }

    /// <summary>
    /// The Registry's id of the locality the drawing names in its external reference, or null when it names none. A drawing sent
    /// for one locality must not name another.
    /// </summary>
    public static int? NamedLocalityId(byte[] content)
    {
        var result = new LocalityDrawingImporter().Import(Text(content));
        return result.IsFailure ? null : ExternalReferences.ModuleRegistryId(result.Item.ExternalReferences, ExternalReferences.LocalityId);
    }

    /// <summary>The text of a drawing file, without a byte order mark.</summary>
    public static string Text(byte[] content) =>
        content.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? Encoding.UTF8.GetString(content, 3, content.Length - 3) : Encoding.UTF8.GetString(content);
}
/// <summary>How a locality drawing sent through the public API went (<see cref="DocumentService.SaveLocalityDrawingAsync"/>).</summary>
public enum LocalityDrawingUploadStatus
{
    Saved,
    /// <summary>No such locality, or it isn't a meeting venue, which alone has a locality drawing.</summary>
    NotFound,
    NotAuthorised,
    TooLarge,
    Invalid,
    Conflict,
}

/// <summary>The result of a locality drawing sent through the public API: the status, and the resource key of why it wasn't saved.</summary>
public sealed record LocalityDrawingUpload(LocalityDrawingUploadStatus Status, string? MessageKey = null);
