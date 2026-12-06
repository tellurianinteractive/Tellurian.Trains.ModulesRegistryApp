using System.Text.Json;
using ModulesRegistry.Data.Api;
using ModulesRegistry.Services.Extensions;
using Tellurian.Trains.Models.Drawings;
using Tellurian.Trains.Models.Drawings.Json;
using Module = ModulesRegistry.Data.Module;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// What Module Draw needs to draw the modules a user may edit, through the public API with the user's API key (decided 2026-12-05):
/// whose modules the user may choose, those modules, a module's data to auto-draw it from and its SketchUp drawing to convert.
/// Line modules are auto-drawn in Module Draw from <see cref="AutoDrawParameters"/>; stations are converted from their SketchUp
/// drawings by a tool on the user's computer. Every drawing is checked in Module Draw before it is uploaded
/// (<see cref="DocumentService.SaveModuleDrawingAsync"/>).
/// </summary>
/// <remarks>
/// Only modules the user may edit (<c>MayEditModuleAsync</c>) are given: an owner's own, a group data administrator's groups' and
/// their members', a country administrator's in the country, a global administrator's all. Owners are named only to those who may
/// edit their modules.
/// </remarks>
public sealed class ModuleForDrawingService(IDbContextFactory<ModulesDbContext> factory, PersonService personService)
{
    /// <summary>The fewest characters searched for among persons and groups.</summary>
    public const int MinimumQueryLength = 3;

    /// <summary>The most persons and the most groups a search gives.</summary>
    public const int MaximumResults = 20;

    /// <summary>
    /// Whose modules the user may choose: the user, the groups the user is a data administrator of, and for a country or global
    /// administrator the persons and groups whose name contains <paramref name="query"/>, in the administrator's country or anywhere.
    /// </summary>
    public async Task<IReadOnlyList<ModuleOwnerChoice>> OwnersAsync(ClaimsPrincipal? principal, string? query, CancellationToken cancellationToken = default)
    {
        if (!principal.IsAuthenticated() || principal.IsReadOnly()) return [];
        using var dbContext = await factory.CreateDbContextAsync(cancellationToken);
        var personId = principal.PersonId();
        var result = new List<ModuleOwnerChoice>();
        var self = await dbContext.People.AsNoTracking().Where(p => p.Id == personId).SingleOrDefaultAsync(cancellationToken);
        if (self is not null) result.Add(new(ModuleOwnerChoice.Person, self.Id, self.Name()));
        var administered = await dbContext.Groups.AsNoTracking()
            .Where(g => g.GroupMembers.Any(gm => gm.PersonId == personId && gm.IsDataAdministrator))
            .OrderBy(g => g.FullName)
            .Select(g => new { g.Id, g.FullName })
            .ToListAsync(cancellationToken);
        result.AddRange(administered.Select(g => new ModuleOwnerChoice(ModuleOwnerChoice.Group, g.Id, g.FullName)));

        var text = query?.Trim() ?? string.Empty;
        if (text.Length >= MinimumQueryLength && (principal.IsGlobalAdministrator() || principal.IsCountryAdministrator()))
        {
            var countryId = principal.IsGlobalAdministrator() ? 0 : principal.CountryId();
            var persons = await personService.SearchAsync(principal, countryId, text, maxResults: MaximumResults, cancellationToken: cancellationToken);
            result.AddRange(persons.Select(p => new ModuleOwnerChoice(ModuleOwnerChoice.Person, p.Id, p.Description)));
            var groups = await dbContext.Groups.AsNoTracking()
                .Where(g => (countryId == 0 || g.CountryId == countryId) && (g.FullName.Contains(text) || g.ShortName.Contains(text)))
                .OrderBy(g => g.FullName)
                .Take(MaximumResults)
                .Select(g => new { g.Id, g.FullName })
                .ToListAsync(cancellationToken);
            result.AddRange(groups.Select(g => new ModuleOwnerChoice(ModuleOwnerChoice.Group, g.Id, g.FullName)));
        }
        return [.. result.DistinctBy(o => (o.Kind, o.Id))];
    }

    /// <summary>
    /// The modules of the person <paramref name="personId"/> (the user when neither is given) or the group <paramref name="groupId"/>
    /// that the user may edit, ordered by name.
    /// </summary>
    public async Task<IReadOnlyList<ModuleForDrawing>> ModulesAsync(ClaimsPrincipal? principal, int? personId, int? groupId, CancellationToken cancellationToken = default)
    {
        if (!principal.IsAuthenticated() || principal.IsReadOnly()) return [];
        using var dbContext = await factory.CreateDbContextAsync(cancellationToken);
        var ownerPersonId = groupId is > 0 ? 0 : personId is > 0 ? personId.Value : principal.PersonId();
        var ownerGroupId = groupId is > 0 ? groupId.Value : 0;
        var modules = await dbContext.Modules.AsNoTracking()
            .Where(m => m.ModuleOwnerships.Any(mo => ownerGroupId > 0 ? mo.GroupId == ownerGroupId : mo.PersonId == ownerPersonId))
            .Include(m => m.Scale)
            .Include(m => m.Standard)
            .Include(m => m.ModuleExits)
            .OrderBy(m => m.FullName).ThenBy(m => m.ConfigurationLabel)
            .ToListAsync(cancellationToken);
        var result = new List<ModuleForDrawing>(modules.Count);
        foreach (var module in modules)
            if (await dbContext.MayEditModuleAsync(principal, module.Id)) result.Add(ForDrawing(module));
        return result;
    }

    private static ModuleForDrawing ForDrawing(Module module) => new(
        module.Id,
        module.FullName,
        string.IsNullOrWhiteSpace(module.ConfigurationLabel) ? null : module.ConfigurationLabel,
        module.Scale?.ShortName ?? string.Empty,
        module.Standard?.ShortName ?? string.Empty,
        module.NumberOfThroughTracks,
        module.Length,
        module.Width,
        module.Straight,
        module.Radius,
        module.Angle,
        module.ModuleExits.Count,
        module.StationId.HasValue,
        module.IsDuckunder,
        module.IsEndOfLine,
        module.IsTurntable,
        module.IsEndProfileSwitcher,
        module.IsUnavailable,
        module.ModuleDrawingId.HasValue,
        module.SkpDrawingId.HasValue);

    /// <summary>
    /// The data the module <paramref name="moduleId"/> is auto-drawn from in Module Draw, as JSON in Module Draw's format: its
    /// standard, measures, exits with their end profiles by catalogue id (<see cref="CatalogueIds.EndProfile"/>) and flags.
    /// </summary>
    public async Task<(ModuleApiStatus Status, string? Json)> AutoDrawParametersAsync(ClaimsPrincipal? principal, int moduleId, CancellationToken cancellationToken = default)
    {
        using var dbContext = await factory.CreateDbContextAsync(cancellationToken);
        var module = await dbContext.Modules.AsNoTracking()
            .Include(m => m.Standard)
            .Include(m => m.Station)
            .Include(m => m.ModuleExits).ThenInclude(e => e.EndProfile)
            .Include(m => m.ModuleOwnerships).ThenInclude(mo => mo.Person)
            .Include(m => m.ModuleOwnerships).ThenInclude(mo => mo.Group)
            .AsSplitQuery()
            .SingleOrDefaultAsync(m => m.Id == moduleId, cancellationToken);
        if (module is null) return (ModuleApiStatus.NotFound, null);
        if (!await dbContext.MayEditModuleAsync(principal, moduleId)) return (ModuleApiStatus.NotAuthorised, null);
        return (ModuleApiStatus.Found, JsonSerializer.Serialize(Parameters(module), DrawingJsonContext.Default.AutoDrawParameters));
    }

    /// <summary>The module's data as the parameters it is auto-drawn from; the names follow the Registry's (ModuleDrawing §8.1).</summary>
    public static AutoDrawParameters Parameters(Module module)
    {
        ArgumentNullException.ThrowIfNull(module);
        return new()
        {
            Name = module.FullName ?? string.Empty,
            Number = module.FremoNumber,
            ModuleOwners = module.ModuleOwnerships.Count == 0 ? null : module.ModuleOwnerships.OwnerNames(),
            ConfigurationLabel = string.IsNullOrWhiteSpace(module.ConfigurationLabel) ? null : module.ConfigurationLabel,
            Standard = module.Standard?.ShortName ?? string.Empty,
            Straight = module.Straight,
            Radius = module.Radius,
            Angle = module.Angle,
            Length = module.Length > 0 ? module.Length : null,
            Width = module.Width,
            NumberOfThroughTracks = module.NumberOfThroughTracks,
            NumberOfSections = module.NumberOfSections,
            Exits = [.. module.ModuleExits.OrderBy(e => e.Id).Select(e => new AutoDrawExit
            {
                Label = e.Label,
                EndProfile = e.EndProfile?.Designation ?? string.Empty,
                EndProfileId = CatalogueIds.EndProfile(e.EndProfileId),
            })],
            IsEndOfLine = module.IsEndOfLine,
            IsDuckunder = module.IsDuckunder,
            IsTurntable = module.IsTurntable,
            IsEndProfileSwitcher = module.IsEndProfileSwitcher,
            IsOperationPlace = module.Station is not null && module.Station.PrimaryModuleId == module.Id,
        };
    }

    /// <summary>The SketchUp drawing of the module <paramref name="moduleId"/>, with a file name, for the user to convert it.</summary>
    public async Task<(ModuleApiStatus Status, byte[]? Content, string? FileName)> SkpDrawingAsync(ClaimsPrincipal? principal, int moduleId, CancellationToken cancellationToken = default)
    {
        using var dbContext = await factory.CreateDbContextAsync(cancellationToken);
        var module = await dbContext.Modules.AsNoTracking()
            .Where(m => m.Id == moduleId)
            .Select(m => new { m.FullName, m.ConfigurationLabel, m.SkpDrawingId })
            .SingleOrDefaultAsync(cancellationToken);
        if (module?.SkpDrawingId is not int documentId) return (ModuleApiStatus.NotFound, null, null);
        if (!await dbContext.MayEditModuleAsync(principal, moduleId)) return (ModuleApiStatus.NotAuthorised, null, null);
        var content = await dbContext.Documents.AsNoTracking().Where(d => d.Id == documentId).Select(d => d.Content).SingleOrDefaultAsync(cancellationToken);
        if (content is null) return (ModuleApiStatus.NotFound, null, null);
        var name = string.IsNullOrWhiteSpace(module.ConfigurationLabel) ? module.FullName : $"{module.FullName} {module.ConfigurationLabel}";
        return (ModuleApiStatus.Found, content, $"{FileName(name)}.skp");
    }

    private static string FileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string([.. name.Select(c => invalid.Contains(c) || c is '"' or '/' or '\\' or ':' ? '_' : c)]).Trim();
        return cleaned.Length == 0 ? "module" : cleaned;
    }
}

/// <summary>Whether what was asked for through the public API was found and may be given to the user.</summary>
public enum ModuleApiStatus
{
    Found,
    NotFound,
    NotAuthorised,
}
