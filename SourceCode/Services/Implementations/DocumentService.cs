using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Logging;
using ModulesRegistry.Resources;
using ModulesRegistry.Services.Diagnostics;
using Tellurian.Trains.Models.Drawings.Json;

namespace ModulesRegistry.Services.Implementations;

public sealed class DocumentService(IDbContextFactory<ModulesDbContext> factory, ITimeProvider timeProvider, ILogger<DocumentService> logger)
{
    public static readonly IEnumerable<string> PermittedFileExtenstions = new[] { "pdf", "dwg", "skp", LocalityDrawings.FileExtension };
    public static readonly IEnumerable<Type> ValidDocumentObjects = new[] { typeof(Module), typeof(Station), typeof(Locality), typeof(ModuleEndProfile) };

    /// <summary>
    /// The message of an upload refused because the file is over the size limit; the page shows its own text with the limit.
    /// </summary>
    public const string FileTooLargeMessage = "UploadFileToLarge";

    private readonly IDbContextFactory<ModulesDbContext> Factory = factory;
    private readonly ITimeProvider TimeProvider = timeProvider;
    private readonly ILogger<DocumentService> Logger = logger;

    public async Task<Document?> FindByIdAsync(int id)
    {
        using var dbContext = Factory.CreateDbContext();
        var document = await dbContext.Documents.FindAsync(id);
        if (document is not null) document.FileExtension = document.FileExtension.TrimEnd(); // Fixes NCHAR(5) in database.
        return document;
    }

    /// <summary>
    /// Searches all objects that can refer to a document to find a suitable name.
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public async Task<string> GetDocumentName(int id)
    {
        using var dbContext = Factory.CreateDbContext();
        string? name;
        name = await dbContext.Modules.AsNoTracking()
            .Where(m => m.ModuleDrawingId == id)
            .Select(m => m.FullName)
            .SingleOrDefaultAsync();
        if (name is not null) return DrawingFileNameWithoutJsonExtension(name, DrawingFileKind.Module);
        name = await dbContext.Modules.AsNoTracking()
            .Where(m => m.PdfDocumentationId == id || m.DwgDrawingId == id || m.SkpDrawingId == id)
            .Select(m => m.FullName)
            .SingleOrDefaultAsync();
        if (name is not null) return name;
        name = await dbContext.Stations.AsNoTracking()
            .Where(s => s.PdfInstructionId == id)
            .Select(s => s.FullName)
            .SingleOrDefaultAsync();
        if (name is not null) return name;
        name = await dbContext.ModuleEndProfiles.AsNoTracking()
            .Where(mgt => mgt.DrawingId == id)
            .Select(mgt => mgt.Designation)
            .SingleOrDefaultAsync();
        if (name is not null) return DrawingFileNameWithoutJsonExtension(name, DrawingFileKind.EndProfile);
        name = await dbContext.ModuleEndProfiles.AsNoTracking()
            .Where(mgt => mgt.PdfDocumentId == id)
            .Select(mgt => mgt.Designation)
            .SingleOrDefaultAsync();
        if (name is not null) return name;
        name = await dbContext.Localities.AsNoTracking()
            .Where(l => l.DrawingId == id)
            .Select(l => l.Name)
            .SingleOrDefaultAsync();
        if (name is not null) return DrawingFileNameWithoutJsonExtension(name, DrawingFileKind.Locality);
        return id.ToString();
    }

    private static string DrawingFileNameWithoutJsonExtension(string name, DrawingFileKind kind) =>
        $"{name}{DrawingFileFormat.Extension(kind)[..^DrawingFileFormat.JsonExtension.Length]}";

    /// <summary>
    /// Deletes a document and clears the references to it, in one save. Only for a user who may edit
    /// <b>every</b> object that refers to it (see <see cref="MayChangeDocumentsOfAsync"/>), worked out from the database.
    /// </summary>
    /// <remarks>
    /// The references are cleared before the document is removed: the model has <c>OnDelete(Cascade)</c> from a document
    /// to modules and end profiles, so removing it while they refer to it would delete them too.
    /// A document that nothing refers to isn't deleted (it can't be reached in the UI; orphans are cleaned up by
    /// the scheduled task <see cref="Scheduling.UnreferencedDocumentCleanupTask"/>).
    /// </remarks>
    public async Task<(int Count, string Message)> DeleteAsync(ClaimsPrincipal? principal, int documentId)
    {
        if (!principal.IsAuthenticated()) return (-1).DeleteResult();
        using var dbContext = Factory.CreateDbContext();
        var document = await dbContext.Documents.FindAsync(documentId);
        if (document is null) return 0.DeleteResult();

        var modules = await dbContext.Modules.Where(m => m.PdfDocumentationId == documentId || m.DwgDrawingId == documentId || m.SkpDrawingId == documentId || m.ModuleDrawingId == documentId).ToListAsync();
        var stations = await dbContext.Stations.Where(s => s.PdfInstructionId == documentId).ToListAsync();
        var endProfiles = await dbContext.ModuleEndProfiles.Where(e => e.PdfDocumentId == documentId || e.DrawingId == documentId).ToListAsync();
        var localities = await dbContext.Localities.Where(l => l.DrawingId == documentId).ToListAsync();
        var references = modules.Count + stations.Count + endProfiles.Count + localities.Count;
        if (references == 0) return 0.DeleteResult();

        foreach (var module in modules)
        {
            if (!await MayChangeDocumentsOfAsync(dbContext, principal, module)) return Denied(principal, "delete", nameof(Document), documentId).DeleteResult();
        }
        foreach (var station in stations)
        {
            if (!await MayChangeDocumentsOfAsync(dbContext, principal, station)) return Denied(principal, "delete", nameof(Document), documentId).DeleteResult();
        }
        if (endProfiles.Count > 0 && !principal.MayManageEndProfiles()) return Denied(principal, "delete", nameof(Document), documentId).DeleteResult();
        foreach (var locality in localities)
        {
            if (!await MayChangeDocumentsOfAsync(dbContext, principal, locality)) return Denied(principal, "delete", nameof(Document), documentId).DeleteResult();
        }

        foreach (var module in modules)
        {
            if (module.PdfDocumentationId == documentId) module.PdfDocumentationId = null;
            if (module.DwgDrawingId == documentId) module.DwgDrawingId = null;
            if (module.SkpDrawingId == documentId) module.SkpDrawingId = null;
            if (module.ModuleDrawingId == documentId) module.ModuleDrawingId = null;
        }
        foreach (var station in stations) station.PdfInstructionId = null;
        foreach (var endProfile in endProfiles)
        {
            if (endProfile.PdfDocumentId == documentId) endProfile.PdfDocumentId = null;
            if (endProfile.DrawingId == documentId) endProfile.DrawingId = null;
        }
        foreach (var locality in localities) locality.DrawingId = null;
        dbContext.Documents.Remove(document);
        return (await dbContext.SaveChangesAsync()).DeleteResult();
    }

    /// <summary>
    /// Uploads a document for a module or station: replaces the content of the document the object refers to in the
    /// database, or adds a new one and sets the reference, in one save. Only for a user who may edit the object.
    /// </summary>
    /// <remarks>
    /// The object is loaded from the database by its id; the current reference is taken from there, not from the page,
    /// so a page with an old document id doesn't leave the replaced document behind.
    /// </remarks>
    public Task<(int Count, string Message, Document? Entity)> SaveAsync(ClaimsPrincipal? principal, IBrowserFile file, object? documentedObject, string? fileExtension, long maxFileSize) =>
        SaveAsync(principal, file.Size, async () =>
        {
            using var stream = file.OpenReadStream(file.Size);
            return await GetContent(stream, (int)file.Size);
        }, documentedObject, fileExtension, maxFileSize);

    /// <summary>As <see cref="SaveAsync(ClaimsPrincipal?, IBrowserFile, object?, string?, long)"/>, with content already read, as from the public API (which checks first that an end profile drawing names no other end profile).</summary>
    public Task<(int Count, string Message, Document? Entity)> SaveAsync(ClaimsPrincipal? principal, byte[] content, object? documentedObject, string? fileExtension, long maxFileSize) =>
        SaveAsync(principal, content.LongLength, () => Task.FromResult(content), documentedObject, fileExtension, maxFileSize);

    private async Task<(int Count, string Message, Document? Entity)> SaveAsync(ClaimsPrincipal? principal, long size, Func<Task<byte[]>> readContent, object? documentedObject, string? fileExtension, long maxFileSize)
    {
        if (!principal.IsAuthenticated()) return principal.SaveNotAuthorised<Document>();
        var (id, _, typeName) = DocumentedObject(documentedObject, fileExtension);
        if (id <= 0) return (0, "UploadFailed", null);

        using var dbContext = Factory.CreateDbContext();
        object? target = typeName switch
        {
            nameof(Module) => await dbContext.Modules.FindAsync(id),
            nameof(Station) => await dbContext.Stations.FindAsync(id),
            nameof(Locality) => await dbContext.Localities.FindAsync(id),
            nameof(ModuleEndProfile) => await dbContext.ModuleEndProfiles.FindAsync(id),
            _ => null
        };
        if (target is null) return (0, "UploadFailed", null);
        if (target is Locality { IsMeetingVenue: false }) return (0, "UploadFailed", null); // Only a meeting venue has a locality drawing.
        if (!await MayChangeDocumentsOfAsync(dbContext, principal, target))
        {
            Denied(principal, "upload", typeName, id);
            return principal.SaveNotAuthorised<Document>();
        }
        // Checked here, after the permission, so the log tells what sizes users who may upload need.
        if (size > maxFileSize)
        {
            Logger.FileTooLarge(DocumentKind(target, fileExtension), KiloBytes(size), KiloBytes(maxFileSize), principal.UserId(), typeName, id);
            return (0, FileTooLargeMessage, null);
        }

        var content = await readContent();
        // A locality drawing must be a locality drawing file Module Draw can read, a module drawing a module file and an end profile
        // drawing an end profile file; the user is told why not. A drawing may name another object of its kind, when it was started
        // from that one's drawing: it is stored naming this one (the public API refuses it before calling this).
        if (target is Locality drawnLocality)
        {
            if (LocalityDrawings.ErrorKey(content) is string errorKey) return (0, errorKey, null);
            if (LocalityDrawings.NamedLocalityId(content) is int named && named != drawnLocality.Id) content = LocalityDrawings.WithLocalityId(content, drawnLocality.Id);
        }
        if (target is Module drawnModule && fileExtension == ModuleDrawings.FileExtension)
        {
            if (ModuleDrawings.ErrorKey(content) is string moduleErrorKey) return (0, moduleErrorKey, null);
            // Stored with what the Registry owns or shares, such as the owners, the owner's prefix, the name and the number (2026-12-11).
            await LoadOwnersAsync(dbContext, drawnModule);
            await TakeOwnerPrefixAsync(dbContext, drawnModule, content);
            // The station takes the drawing's track lengths and the tracks it lacks before its tracks are written into the drawing (2026-12-12).
            // Not from a drawing started from another module's: its tracks are another station's.
            await LoadStationAsync(dbContext, drawnModule);
            if (drawnModule.Station is { } station && station.PrimaryModuleId == drawnModule.Id && !ModuleDrawings.IsOfAnotherModule(content, drawnModule.Id)) ModuleDrawings.TakeTracks(content, station);
            content = ModuleDrawings.WithRegistryData(content, drawnModule);
        }
        if (target is ModuleEndProfile drawnProfile)
        {
            if (EndProfileDrawings.ErrorKey(content) is string profileErrorKey) return (0, profileErrorKey, null);
            if (EndProfileDrawings.IsOfAnotherEndProfile(content, drawnProfile.Id)) content = EndProfileDrawings.WithRegistryData(content, drawnProfile.Id);
        }
        // A module takes what comes from its drawing: rail systems, measures and features (ModuleExtensionsForDrawings.TakeFromDrawing).
        if (target is Module measuredModule && fileExtension == ModuleDrawings.FileExtension && ModuleDrawings.SharedData(content) is { } shared)
        {
            measuredModule.TakeFromDrawing(shared);
        }
        // An end profile's width and height come from its drawing (2026-11-26); a measure the drawing doesn't have is kept.
        if (target is ModuleEndProfile measuredProfile && fileExtension == EndProfileDrawings.FileExtension)
        {
            var (width, height) = EndProfileDrawings.Measures(content);
            if (width.HasValue) measuredProfile.WidthMillimeter = width;
            if (height.HasValue) dbContext.Entry(measuredProfile).Property("HeightMillimeter").CurrentValue = height;
            // The number of tracks too, but only when none is given (2026-12-07).
            measuredProfile.NumberOfTracks ??= EndProfileDrawings.NumberOfTracks(content);
        }

        var (_, currentDocumentId, _) = DocumentedObject(target, fileExtension);
        var document = currentDocumentId.HasValue ? await dbContext.Documents.FindAsync(currentDocumentId.Value) : null;
        if (document is null)
        {
            document = CreateNewDocument(fileExtension);
            dbContext.Documents.Add(document);
            SetDocumentReference(target, fileExtension, document);
        }
        document.Content = content;
        document.LastModifiedTime = TimeProvider.Now;
        var result = await dbContext.SaveChangesAsync();
        return result > 0 ? result.SaveResult(document) : (0, "UploadFailed", null);

        static Document CreateNewDocument(string? fileExtension) =>
            new()
            {
                Id = 0,
                FileExtension = fileExtension,
                ContentType = ContentType(fileExtension)
            };

        static string ContentType(string? fileExtension) =>
              fileExtension switch
              {
                  "dwg" => "image/vnd.dwg",
                  "pdf" => "application/pdf",
                  LocalityDrawings.FileExtension => LocalityDrawings.ContentType,
                  _ => "application/octet-stream"
              };
    }

    /// <summary>Loads the owners of a tracked module, with their person and group, for writing them into its drawing.</summary>
    private static Task LoadOwnersAsync(ModulesDbContext dbContext, Module module) =>
        dbContext.Entry(module).Collection(m => m.ModuleOwnerships).Query()
            .Include(mo => mo.Person).ThenInclude(p => p.Country)
            .Include(mo => mo.Group).ThenInclude(g => g.Country)
            .LoadAsync();

    /// <summary>Loads the station of a tracked module, with its tracks and country, for its drawing.</summary>
    private static Task LoadStationAsync(ModulesDbContext dbContext, Module module) =>
        dbContext.Entry(module).Reference(m => m.Station).Query()
            .Include(s => s.StationTracks)
            .Include(s => s.Region).ThenInclude(r => r.Country)
            .LoadAsync();

    /// <summary>
    /// A person who owns the module, without a FREMO prefix in the Registry, gets the prefix of its drawing (2026-12-11), as a user
    /// may set an empty prefix in the user settings. Not one that another person has: the drawing may be started from someone else's.
    /// The owners must be loaded and tracked; saved with the upload.
    /// </summary>
    private static async Task TakeOwnerPrefixAsync(ModulesDbContext dbContext, Module module, byte[] content)
    {
        if (module.PrincipalOwner()?.Person is not { } owner || owner.FremoOwnerSignature.HasValue) return;
        var prefix = ModuleDrawings.Prefix(content).Corrected(TextCase.AsTyped, TextCleanup.OrdinaryText | TextCleanup.NullIfEmpty);
        if (prefix is null || prefix.Length > MaxFremoOwnerSignatureLength) return;
        if (await dbContext.People.AnyAsync(p => p.Id != owner.Id && p.FremoOwnerSignature == prefix)) return;
        owner.FremoOwnerSignature = prefix;
    }

    /// <summary>The length of <see cref="Person.FremoOwnerSignature"/> in the database.</summary>
    private const int MaxFremoOwnerSignatureLength = 10;

    private static async Task<byte[]> GetContent(Stream stream, int size)
    {
        byte[] buffer = new byte[size];
        await stream.ReadExactlyAsync(buffer, 0, size);
        return buffer;
    }

    /// <summary>The largest end profile drawing accepted, as on the end profile page.</summary>
    public const long MaxEndProfileDrawingSize = 200 * 1024;

    /// <summary>
    /// Saves the drawing of an existing end profile from Module Draw, through the public API: only for those who manage end profiles (as
    /// on the end profile page), only an end profile file that the end profile importer reads and that names no other end profile, and
    /// only when it isn't older than the stored drawing: its revision must be higher than the stored one's, unless the content is
    /// the same, so a drawing saved by someone else in between isn't replaced. The end profile gets the drawing's width and height.
    /// </summary>
    public async Task<EndProfileDrawingUpload> SaveEndProfileDrawingAsync(ClaimsPrincipal? principal, int endProfileId, byte[] content)
    {
        using var dbContext = Factory.CreateDbContext();
        var endProfile = await dbContext.ModuleEndProfiles.AsNoTracking().SingleOrDefaultAsync(p => p.Id == endProfileId);
        if (endProfile is null) return new(EndProfileDrawingUploadStatus.NotFound);
        if (!principal.MayManageEndProfiles())
        {
            Denied(principal, "upload", nameof(ModuleEndProfile), endProfileId);
            return new(EndProfileDrawingUploadStatus.NotAuthorised);
        }
        if (content.LongLength > MaxEndProfileDrawingSize) return new(EndProfileDrawingUploadStatus.TooLarge, FileTooLargeMessage);
        if (EndProfileDrawings.ErrorKey(content, endProfileId) is string errorKey) return new(EndProfileDrawingUploadStatus.Invalid, errorKey);
        if (endProfile.DrawingId is int drawingId)
        {
            var stored = await dbContext.Documents.AsNoTracking().Where(d => d.Id == drawingId).Select(d => d.Content).SingleOrDefaultAsync();
            if (stored is not null && !stored.AsSpan().SequenceEqual(content) &&
                EndProfileDrawings.Revision(stored) is int storedRevision && EndProfileDrawings.Revision(content) <= storedRevision)
                return new(EndProfileDrawingUploadStatus.Conflict, "EndProfileDrawingIsOlder");
        }
        var (count, message, _) = await SaveAsync(principal, content, endProfile, EndProfileDrawings.FileExtension, MaxEndProfileDrawingSize);
        if (count == 0) return new(EndProfileDrawingUploadStatus.Invalid, message);
        var (width, height) = EndProfileDrawings.Measures(content);
        return new(EndProfileDrawingUploadStatus.Saved, null, width, height);
    }

    /// <summary>The largest locality drawing accepted, as on the locality page.</summary>
    public const long MaxLocalityDrawingSize = 1024 * 1024;

    /// <summary>
    /// Saves the drawing of an existing meeting venue from Module Draw, through the public API: only for those who may edit the
    /// locality (as on the locality page), only a locality drawing file that the locality drawing importer reads and that names no
    /// other locality, and only when it isn't older than the stored drawing: its revision must be higher than the stored one's,
    /// unless the content is the same, so a drawing saved by someone else in between isn't replaced.
    /// </summary>
    public async Task<LocalityDrawingUpload> SaveLocalityDrawingAsync(ClaimsPrincipal? principal, int localityId, byte[] content)
    {
        using var dbContext = Factory.CreateDbContext();
        var locality = await dbContext.Localities.AsNoTracking().SingleOrDefaultAsync(l => l.Id == localityId);
        if (locality is not { IsMeetingVenue: true }) return new(LocalityDrawingUploadStatus.NotFound);
        if (!await dbContext.MayEditLocalityAsync(principal, locality))
        {
            Denied(principal, "upload", nameof(Locality), localityId);
            return new(LocalityDrawingUploadStatus.NotAuthorised);
        }
        if (content.LongLength > MaxLocalityDrawingSize) return new(LocalityDrawingUploadStatus.TooLarge, FileTooLargeMessage);
        if (LocalityDrawings.ErrorKey(content) is string errorKey) return new(LocalityDrawingUploadStatus.Invalid, errorKey);
        if (LocalityDrawings.NamedLocalityId(content) is int named && named != localityId) return new(LocalityDrawingUploadStatus.Invalid, "LocalityDrawingOfAnotherLocality");
        if (locality.DrawingId is int drawingId)
        {
            var stored = await dbContext.Documents.AsNoTracking().Where(d => d.Id == drawingId).Select(d => d.Content).SingleOrDefaultAsync();
            if (stored is not null && !stored.AsSpan().SequenceEqual(content) &&
                LocalityDrawings.Revision(stored) is int storedRevision && LocalityDrawings.Revision(content) <= storedRevision)
                return new(LocalityDrawingUploadStatus.Conflict, "LocalityDrawingIsOlder");
        }
        var (count, message, _) = await SaveAsync(principal, content, locality, LocalityDrawings.FileExtension, MaxLocalityDrawingSize);
        return count == 0 ? new(LocalityDrawingUploadStatus.Invalid, message) : new(LocalityDrawingUploadStatus.Saved);
    }

    /// <summary>The largest module drawing accepted, as on the module page.</summary>
    public const long MaxModuleDrawingSize = 500 * 1024;

    /// <summary>
    /// Saves the drawing of an existing module from Module Draw, through the public API: only for those who may edit the module (as
    /// on the module page), only a module file that the module importer reads and that names no other module, and only when it
    /// isn't older than the stored drawing: its revision must be higher than the stored one's, unless the content is the same, so a
    /// drawing saved by someone else in between isn't replaced. The module takes what comes from the drawing.
    /// </summary>
    public async Task<ModuleDrawingUpload> SaveModuleDrawingAsync(ClaimsPrincipal? principal, int moduleId, byte[] content)
    {
        using var dbContext = Factory.CreateDbContext();
        var module = await dbContext.Modules.AsNoTracking()
            .IncludeForDrawing()
            .SingleOrDefaultAsync(m => m.Id == moduleId);
        if (module is null) return new(ModuleDrawingUploadStatus.NotFound);
        if (!await dbContext.MayEditModuleAsync(principal, moduleId))
        {
            Denied(principal, "upload", nameof(Module), moduleId);
            return new(ModuleDrawingUploadStatus.NotAuthorised);
        }
        if (content.LongLength > MaxModuleDrawingSize) return new(ModuleDrawingUploadStatus.TooLarge, FileTooLargeMessage);
        if (ModuleDrawings.ErrorKey(content, moduleId) is string errorKey) return new(ModuleDrawingUploadStatus.Invalid, errorKey);
        if (module.ModuleDrawingId is int drawingId)
        {
            var stored = await dbContext.Documents.AsNoTracking().Where(d => d.Id == drawingId).Select(d => d.Content).SingleOrDefaultAsync();
            // A drawing is stored and given with the Registry's data written into it, so the same drawing again is compared as it is given now.
            if (stored is not null && !stored.AsSpan().SequenceEqual(content) &&
                !ModuleDrawings.WithRegistryData(stored, module).AsSpan().SequenceEqual(ModuleDrawings.WithRegistryData(content, module)) &&
                ModuleDrawings.Revision(stored) is int storedRevision && ModuleDrawings.Revision(content) <= storedRevision)
                return new(ModuleDrawingUploadStatus.Conflict, "ModuleDrawingIsOlder");
        }
        var (count, message, _) = await SaveAsync(principal, content, module, ModuleDrawings.FileExtension, MaxModuleDrawingSize);
        return count == 0 ? new(ModuleDrawingUploadStatus.Invalid, message) : new(ModuleDrawingUploadStatus.Saved);
    }

    /// <summary>
    /// For deleting a module or station: removes the documents it refers to, saved by the caller in the same save as
    /// the delete, so no orphans are left. A document belongs to one object only (by design), so nothing else refers
    /// to it; if one ever did, the save fails on the foreign key instead of removing it.
    /// </summary>
    /// <returns>The number of documents removed.</returns>
    internal static async Task<int> RemoveDocumentsAsync(ModulesDbContext dbContext, IEnumerable<int> documentIds)
    {
        var ids = documentIds.Distinct().ToList();
        if (ids.Count == 0) return 0;
        var documents = await dbContext.Documents.Where(d => ids.Contains(d.Id)).ToListAsync();
        dbContext.Documents.RemoveRange(documents);
        return documents.Count;
    }

    /// <summary>
    /// The kind of document, as the referring property is named: <c>DwgDrawing</c>, <c>PdfDocumentation</c>,
    /// <c>SkpDrawing</c>, <c>ModuleDrawing</c>, <c>PdfInstruction</c> or <c>Drawing</c> (of a locality or an end profile).
    /// </summary>
    public static string DocumentKind(object? documentObject, string? fileExtension) =>
        (documentObject, fileExtension) switch
        {
            (Module, "dwg") => nameof(Module.DwgDrawing),
            (Module, "pdf") => nameof(Module.PdfDocumentation),
            (Module, "skp") => nameof(Module.SkpDrawing),
            (Module, ModuleDrawings.FileExtension) => nameof(Module.ModuleDrawing),
            (Station, "pdf") => nameof(Station.PdfInstruction),
            (Locality, LocalityDrawings.FileExtension) => nameof(Locality.Drawing),
            (ModuleEndProfile, EndProfileDrawings.FileExtension) => nameof(ModuleEndProfile.Drawing),
            _ => fileExtension ?? string.Empty
        };

    /// <summary>
    /// Rounded up, so a file just over the limit doesn't show as equal to it.
    /// </summary>
    private static long KiloBytes(long bytes) => (bytes + 1023) / 1024;

    /// <summary>
    /// Sets the navigation, so EF sets the reference to the new document's generated id in the same save.
    /// </summary>
    private static void SetDocumentReference(object target, string? fileExtension, Document document)
    {
        switch (target, fileExtension)
        {
            case (Module module, "dwg"): module.DwgDrawing = document; break;
            case (Module module, "pdf"): module.PdfDocumentation = document; break;
            case (Module module, "skp"): module.SkpDrawing = document; break;
            case (Module module, ModuleDrawings.FileExtension): module.ModuleDrawing = document; break;
            case (Station station, "pdf"): station.PdfInstruction = document; break;
            case (Locality locality, LocalityDrawings.FileExtension): locality.Drawing = document; break;
            case (ModuleEndProfile profile, EndProfileDrawings.FileExtension): profile.Drawing = document; break;
        }
    }

    /// <summary>
    /// Who may upload or delete the documents of an object, from the database (never from the page's owner reference): for a
    /// module those who may edit it (<c>MayEditModuleAsync</c>), for a station those who may edit it (<c>MayEditStationAsync</c>),
    /// for an end profile those who manage end profiles (<see cref="ClaimsPrincipalExtensions.MayManageEndProfiles"/>). Read-only users never. Before Migration step 3.6 a country administrator could change documents in any country.
    /// </summary>
    internal static async Task<bool> MayChangeDocumentsOfAsync(ModulesDbContext dbContext, ClaimsPrincipal? principal, object target) =>
        target switch
        {
            Module module => await dbContext.MayEditModuleAsync(principal, module.Id),
            Station station => await dbContext.MayEditStationAsync(principal, station.Id),
            Locality locality => await dbContext.MayEditLocalityAsync(principal, locality),
            ModuleEndProfile => principal.MayManageEndProfiles(),
            _ => false
        };

    /// <summary>
    /// End profiles are edited by administrators only: as in <see cref="ModuleEndProfileService"/>, which in practice
    /// means global administrators (it checks a country administrator against country 0).
    /// </summary>
    private static bool MayChangeEndProfileDocuments(ClaimsPrincipal? principal) =>
        principal.IsGlobalOrCountryAdministrator() && !principal.IsReadOnly();

    /// <summary>
    /// Logs the refusal as a security event and gives the "not authorised" text.
    /// </summary>
    private string Denied(ClaimsPrincipal? principal, string operation, string objectType, int objectId)
    {
        Logger.DocumentChangeDenied(principal.UserId(), operation, objectType, objectId);
        return Strings.NotAuthorized;
    }

    /// <summary>
    /// Clears the reference to a deleted document on the object a page holds, so that saving the object afterwards
    /// doesn't write the deleted document's id back (which fails on the foreign key). The same mapping as <see cref="DocumentedObject"/>.
    /// </summary>
    /// <returns>True when a reference was cleared.</returns>
    public static bool ClearDocumentReference(object? documentObject, string? fileExtension)
    {
        switch (documentObject, fileExtension)
        {
            case (Module module, "dwg"): module.DwgDrawingId = null; return true;
            case (Module module, "pdf"): module.PdfDocumentationId = null; return true;
            case (Module module, "skp"): module.SkpDrawingId = null; return true;
            case (Module module, ModuleDrawings.FileExtension): module.ModuleDrawingId = null; return true;
            case (Station station, "pdf"): station.PdfInstructionId = null; return true;
            case (Locality locality, LocalityDrawings.FileExtension): locality.DrawingId = null; return true;
            case (ModuleEndProfile profile, EndProfileDrawings.FileExtension): profile.DrawingId = null; return true;
            default: return false;
        }
    }

    /// <summary>
    /// This function contains all valid document types valid for different entities.
    /// </summary>
    /// <param name="documentObject">The object that should refer to the <see cref=">Document"/></param>
    /// <param name="fileExtension">Determines which property on the <paramref name="documentObject"/> that should refer the <see cref="Document"/></param>
    /// <returns></returns>
    public static (int Id, int? DocumentId, string TypeName) DocumentedObject(object? documentObject, string? fileExtension) =>
        documentObject switch
        {
            Module module => fileExtension switch
            {
                "dwg" => (module.Id, module.DwgDrawingId, nameof(Module)),
                "pdf" => (module.Id, module.PdfDocumentationId, nameof(Module)),
                "skp" => (module.Id, module.SkpDrawingId, nameof(Module)),
                ModuleDrawings.FileExtension => (module.Id, module.ModuleDrawingId, nameof(Module)),
                _ => (0, null, string.Empty)
            },
            Station station => fileExtension switch
            {
                "pdf" => (station.Id, station.PdfInstructionId, nameof(Station)), // Was PrimaryModuleId, which linked the wrong station.
                _ => (0, null, string.Empty)
            },
            Locality locality => fileExtension switch
            {
                LocalityDrawings.FileExtension => (locality.Id, locality.DrawingId, nameof(Locality)),
                _ => (0, null, string.Empty)
            },
            ModuleEndProfile profile => fileExtension switch
            {
                EndProfileDrawings.FileExtension => (profile.Id, profile.DrawingId, nameof(ModuleEndProfile)),
                _ => (0, null, string.Empty)
            },
            _ => (0, null, string.Empty)
        };




}

public static class DocumentExtenstions
{
    public static bool IsValidDocumentObject(this object? me) =>
        me is not null && DocumentService.ValidDocumentObjects.Contains(me.GetType());

    public static int? Id(this object? documentedObject) => documentedObject switch
    {
        Module m => m.Id,
        Station s => s.Id,
        Locality l => l.Id,
        ModuleEndProfile p => p.Id,
        _ => null
    };

}