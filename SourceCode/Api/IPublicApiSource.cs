using System.Security.Claims;
using ModulesRegistry.Data.Api;
using ModulesRegistry.Services.Implementations;
using Tellurian.Localization;

namespace ModulesRegistry.Api;

/// <summary>
/// The data the public API returns, and what it saves. Separated from the endpoints so they can be tested without a database.
/// </summary>
public interface IPublicApiSource
{
    Task<IEnumerable<CargoType>> CargoTypesAsync();
    IEnumerable<string> SupportedLanguages();
    Task<IEnumerable<Meeting>> MeetingsAsync(int? countryId, string? countries);
    /// <summary>The module standards and end profiles as a Module Draw catalogue file, limited to a scale and a country when given.</summary>
    Task<string> CatalogueAsync(string? scale, string? country);
    /// <summary>Saves the drawing of an existing end profile from Module Draw, for the API key's user.</summary>
    Task<EndProfileDrawingUpload> SaveEndProfileDrawingAsync(ClaimsPrincipal principal, int endProfileId, byte[] content);
    /// <summary>Saves the drawing of an existing meeting venue from Module Draw, for the API key's user.</summary>
    Task<LocalityDrawingUpload> SaveLocalityDrawingAsync(ClaimsPrincipal principal, int localityId, byte[] content);
    /// <summary>Whose modules the API key's user may draw: the user, administered groups and their members, and others for administrators; limited to a country and a scale when given.</summary>
    Task<IReadOnlyList<ModuleOwnerChoice>> ModuleOwnersAsync(ClaimsPrincipal principal, string? query, string? country, string? scale);
    /// <summary>The modules of a person (the user when none is given) or a group that the API key's user may edit, limited to a scale when given.</summary>
    Task<IReadOnlyList<ModuleForDrawing>> ModulesForDrawingAsync(ClaimsPrincipal principal, int? personId, int? groupId, string? scale);
    /// <summary>A module's drawing as a module file in Module Draw's format.</summary>
    Task<(ModuleApiStatus Status, string? Json)> ModuleDrawingAsync(ClaimsPrincipal principal, int moduleId);
    /// <summary>The data a module is auto-drawn from in Module Draw, as JSON in Module Draw's format.</summary>
    Task<(ModuleApiStatus Status, string? Json)> AutoDrawParametersAsync(ClaimsPrincipal principal, int moduleId);
    /// <summary>A module's SketchUp drawing, with a file name.</summary>
    Task<(ModuleApiStatus Status, byte[]? Content, string? FileName)> SkpDrawingAsync(ClaimsPrincipal principal, int moduleId);
    /// <summary>Saves the drawing of an existing module from Module Draw, for the API key's user.</summary>
    Task<ModuleDrawingUpload> SaveModuleDrawingAsync(ClaimsPrincipal principal, int moduleId, byte[] content);
    /// <summary>The layouts with registered modules to plan in Module Draw, limited to a country and a scale when given.</summary>
    Task<IReadOnlyList<LayoutForDrawing>> LayoutsForDrawingAsync(ClaimsPrincipal principal, string? country, string? scale);
    /// <summary>All modules registered for a layout, with their module files; null when there is no such layout to plan.</summary>
    Task<LayoutModulesForDrawing?> LayoutModulesForDrawingAsync(ClaimsPrincipal principal, int layoutId);
}

internal sealed class PublicApiSource(CargoService cargoService, ILanguageService languageService, MeetingService meetingService, ModuleCatalogueService catalogueService, DocumentService documentService, ModuleForDrawingService moduleForDrawingService, LayoutForDrawingService layoutForDrawingService) : IPublicApiSource
{
    public Task<IEnumerable<CargoType>> CargoTypesAsync() => cargoService.CargoTypesAsync();

    // The two-letter codes of the user interface languages, as a string[] (the JSON format depends on the runtime type).
    public IEnumerable<string> SupportedLanguages() =>
        languageService.GetSupportedLanguages().Where(l => l.IsFullySupported).Select(l => l.TwoLetterCode).ToArray();

    public Task<IEnumerable<Meeting>> MeetingsAsync(int? countryId, string? countries) => meetingService.GetMeetingsAsync(countryId, countries);

    public Task<string> CatalogueAsync(string? scale, string? country) => catalogueService.CatalogueFileAsync(scale, country);

    public Task<EndProfileDrawingUpload> SaveEndProfileDrawingAsync(ClaimsPrincipal principal, int endProfileId, byte[] content) =>
        documentService.SaveEndProfileDrawingAsync(principal, endProfileId, content);

    public Task<LocalityDrawingUpload> SaveLocalityDrawingAsync(ClaimsPrincipal principal, int localityId, byte[] content) =>
        documentService.SaveLocalityDrawingAsync(principal, localityId, content);

    public Task<IReadOnlyList<ModuleOwnerChoice>> ModuleOwnersAsync(ClaimsPrincipal principal, string? query, string? country, string? scale) =>
        moduleForDrawingService.OwnersAsync(principal, query, country, scale);

    public Task<IReadOnlyList<ModuleForDrawing>> ModulesForDrawingAsync(ClaimsPrincipal principal, int? personId, int? groupId, string? scale) =>
        moduleForDrawingService.ModulesAsync(principal, personId, groupId, scale);

    public Task<(ModuleApiStatus Status, string? Json)> ModuleDrawingAsync(ClaimsPrincipal principal, int moduleId) =>
        moduleForDrawingService.DrawingAsync(principal, moduleId);

    public Task<(ModuleApiStatus Status, string? Json)> AutoDrawParametersAsync(ClaimsPrincipal principal, int moduleId) =>
        moduleForDrawingService.AutoDrawParametersAsync(principal, moduleId);

    public Task<(ModuleApiStatus Status, byte[]? Content, string? FileName)> SkpDrawingAsync(ClaimsPrincipal principal, int moduleId) =>
        moduleForDrawingService.SkpDrawingAsync(principal, moduleId);

    public Task<ModuleDrawingUpload> SaveModuleDrawingAsync(ClaimsPrincipal principal, int moduleId, byte[] content) =>
        documentService.SaveModuleDrawingAsync(principal, moduleId, content);

    public Task<IReadOnlyList<LayoutForDrawing>> LayoutsForDrawingAsync(ClaimsPrincipal principal, string? country, string? scale) =>
        layoutForDrawingService.LayoutsAsync(principal, country, scale);

    public Task<LayoutModulesForDrawing?> LayoutModulesForDrawingAsync(ClaimsPrincipal principal, int layoutId) =>
        layoutForDrawingService.ModulesAsync(principal, layoutId);
}
