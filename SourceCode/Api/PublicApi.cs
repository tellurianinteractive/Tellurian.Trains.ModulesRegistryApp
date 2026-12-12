using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ModulesRegistry.Services.Diagnostics;
using ModulesRegistry.Data.Api;
using ModulesRegistry.Services.Extensions;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Api;

/// <summary>
/// The public API for other systems, under <c>/api/...</c>.
/// </summary>
/// <remarks>
/// Conventions for every endpoint in this group:
/// <list type="bullet">
/// <item><b>API key:</b> the whole group requires a valid API key (<see cref="ApiKeyFilter"/>).</item>
/// <item><b>Contracts:</b> only <c>Data.Api</c> types are returned, never EF entities.</item>
/// <item><b>Format:</b> <see cref="PublicApiJson"/>, unchanged from the earlier MVC controllers.</item>
/// <item><b>Read, and a few writes:</b> GET endpoints, and POST for what Module Draw saves in the Registry (end profile, locality
/// and module drawings), for the API key's user and only what that user may change in the app (decided 2026-11-26). A POST answers
/// in the default JSON format, and its errors are problem details whose <c>key</c> is the resource key of the reason and whose title
/// is its English text.</item>
/// <item><b>Module Draw's module endpoints</b> (<c>/api/modules...</c>, decided 2026-12-05) give only the modules the API key's user may
/// edit, for drawing them in Module Draw: the lists in the default JSON format, a module's drawing and auto-draw parameters in Module Draw's format,
/// and its SketchUp drawing as a file. Exits aren't kept in the Registry for drawn modules: a module's exits are those of its drawing.</item>
/// <item><b>Module Draw's layout endpoints</b> (<c>/api/layouts...</c>, decided 2026-12-12) give any API key's user the layouts with
/// registered modules, until the meeting has ended, and all modules of one, in the default JSON format with the module files in Module
/// Draw's format.</item>
/// </list>
/// The catalogue (<see cref="CataloguePath"/>), a Module Draw catalogue file with the module standards and end profiles, needs an
/// API key too (since 2026-11-30). The browser app Module Draw on another origin calls it, so it has a CORS policy
/// (<see cref="CatalogueCorsPolicy"/>) for Module Draw's origins that allows the API key header.
/// The app's own browser calls are under <c>/app</c> (<c>ModulesRegistry.Endpoints.AppEndpoints</c>), with the sign-in cookie.
/// </remarks>
public static class PublicApi
{
    public const string Prefix = "/api";
    public const string CataloguePath = Prefix + "/catalogue";
    public const string CatalogueCorsPolicy = "ModuleDraw";
    public const string UploadCorsPolicy = "ModuleDrawUpload";

    /// <summary>Where Module Draw publishes the JSON Schema of its catalogue file, which it owns; the OpenAPI document links to it instead of copying it.</summary>
    public const string CatalogueSchemaUrl = "https://github.com/tellurianinteractive/Tellurian.Trains.Drawing/blob/master/schemas/catalogue.v2.json";

    private const string EndProfileDrawingDescription =
        "The body is an end profile file from Module Draw (format tellurian-drawing, kind EndProfile, at most 200 kB), described by its JSON Schema: " +
        "https://github.com/tellurianinteractive/Tellurian.Trains.Drawing/blob/master/schemas/endprofile.v2.json. " +
        "The end profile must exist in the Registry, and the file must not name another end profile in externalReferences.moduleRegistry.endProfileId. " +
        "Its revision must be higher than the stored drawing's, unless the content is the same; otherwise 409, since someone else may have saved a newer drawing. " +
        "The end profile gets the drawing's width and height, which the response gives.";

    private const string LocalityDrawingDescription =
        "The body is a locality drawing file from Module Draw (format tellurian-drawing, kind Hall, at most 1 MB), described by its JSON Schema: " +
        "https://github.com/tellurianinteractive/Tellurian.Trains.Drawing/blob/master/schemas/hall.v2.json. " +
        "The locality must exist in the Registry and be a meeting venue, and the file must not name another locality in externalReferences.moduleRegistry.localityId. " +
        "Its revision must be higher than the stored drawing's, unless the content is the same; otherwise 409, since someone else may have saved a newer drawing.";

    private const string CatalogueDescription =
        "A Module Draw catalogue file (format tellurian-drawing, kind Catalogue) with the module standards and the end profiles, " +
        "those with a drawing with their shape. Its format is Module Draw's, described by its JSON Schema: " + CatalogueSchemaUrl + ". " +
        "Each standard and end profile has a GUID derived from the Registry's id, which is also in externalReferences.moduleRegistry. " +
        "Optional filters: scale, a scale's short name such as H0, and country, a two-letter code, which leaves out the national standards of other countries. " +
        "With a country, the catalogue also has the meeting venues in that country as localities, those with a drawing with it.";

    private const string ModuleOwnersDescription =
        "For Module Draw, in the default JSON format: the API key's user, and the persons and groups owning modules that the user may edit: " +
        "the groups the user is a data administrator of and their members, and for country and global administrators those in the administrator's country or anywhere. " +
        "Optional filters: country, the two-letter code of the owner's country, and scale, the short name of a scale such as H0 that the owner has modules in; the user is always given. " +
        "Administrators can search with query (at least 3 characters): groups by name, persons by name or city. " +
        "A global administrator gets only themselves and what their own groups give without a country or a query.";

    private const string ModulesForDrawingDescription =
        "For Module Draw, in the default JSON format: the modules of the person personId, or of the group groupId, or else of the API key's user, " +
        "that the user may edit, limited to a scale (a short name such as H0) when given, with what tells how they can be drawn: measures, number of exits, station, flags and whether they have a Module Draw drawing or a SketchUp drawing.";

    private const string GetModuleDrawingDescription =
        "The module's drawing as a module file in Module Draw's format (format tellurian-drawing, kind Module), described by its JSON Schema: " +
        "https://github.com/tellurianinteractive/Tellurian.Trains.Drawing/blob/master/schemas/module.v3.json. " +
        "It has the Registry's name, owners, prefix, number and module id, and a station's tracks. " +
        "Its revision is the stored drawing's: step it up before saving the changed drawing with POST to the same address. " +
        "A module without a drawing (hasDrawing false in /api/modules) gives a module file without one, with the module's standard and a station's tracks, to draw the module in and save with POST; " +
        "its measures to auto-draw from are in /api/modules/{id}/autodraw.";

    private const string AutoDrawDescription =
        "The module's data as Module Draw's auto-draw parameters (AutoDrawParameters in the package Tellurian.Trains.Models.Drawings), in Module Draw's format, described by $defs/AutoDrawParameters in its JSON Schema: " +
        "https://github.com/tellurianinteractive/Tellurian.Trains.Drawing/blob/master/schemas/module.v3.json. It has " +
        "the standard by short name, measures, number of through tracks and sections, flags, and the exits with their end profiles by designation and by the catalogue's GUID (as in /api/catalogue). " +
        "The exits registered earlier are given without a side.";

    private const string LayoutsDescription =
        "For Module Draw, in the default JSON format: the layouts that have at least one registered module, from when their registration opens until the meeting has ended, " +
        "not those of cancelled meetings, and those of meetings internal to the organising group only for its members and the participants. " +
        "Optional filters: country, the two-letter code of the venue's or the organiser's country, and scale, a scale's short name such as H0.";

    private const string LayoutModulesDescription =
        "For Module Draw, in the default JSON format: every module registered for the layout, each with file, its module file in Module Draw's format " +
        "(https://github.com/tellurianinteractive/Tellurian.Trains.Drawing/blob/master/schemas/module.v3.json), also for a module without a drawing (hasDrawing false), " +
        "which then also has autoDraw, the data it can be auto-drawn from. " +
        "A module that is a station has it as its operationLocation, called as in the layout, with the station's tracks. " +
        "A track that no track element of the drawing refers to with stationTrackId is to be assigned in Module Draw; several elements can refer to the same track. " +
        "The Registry's track length is an entered length (isLengthEntered), since it can be shorter than the drawn track for clearance or a signal. It is given as it is, also when the track's elements so far are shorter: warn the user, who assigns more elements or enters a shorter length. " +
        "Tracks are the same as the Registry's when they have the same designation, ignoring case. 404 when the layout isn't among those of /api/layouts.";

    private const string ModuleDrawingDescription =
        "The body is a module file from Module Draw (format tellurian-drawing, kind Module, at most 500 kB), described by its JSON Schema: " +
        "https://github.com/tellurianinteractive/Tellurian.Trains.Drawing/blob/master/schemas/module.v3.json. " +
        "The module must exist in the Registry, and the file must not name another module in externalReferences.moduleRegistry.moduleId. " +
        "Its revision must be higher than the stored drawing's, unless the content is the same; otherwise 409, since someone else may have saved a newer drawing. " +
        "The module takes the drawing's measures and features, and its station the length of each track that has track elements, the speed limits and the tracks it lacks. Any end profiles may be used: a module's exits are those of its drawing.";

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers what the public API needs, apart from the services in <c>ModulesRegistry.Services</c> that the app registers:
        /// also the CORS policy of the catalogue, for Module Draw's <paramref name="moduleDrawOrigins"/> (such as
        /// <c>https://example.azurestaticapps.net</c>). The app must use the CORS middleware (<c>UseCors()</c>) after routing.
        /// </summary>
        public IServiceCollection AddPublicApi(params IEnumerable<string> moduleDrawOrigins)
        {
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<UserActivityRecorder>();
            return services
            .AddScoped<IPublicApiSource, PublicApiSource>()
            .AddScoped<IApiKeyValidator, ApiKeyValidator>()
            .AddCors(options =>
            {
                // No cookies (no AllowCredentials): the user is the API key's.
                options.AddPolicy(CatalogueCorsPolicy, policy => policy.WithOrigins([.. moduleDrawOrigins]).WithMethods(HttpMethods.Get).WithHeaders(ApiKeyFilter.HeaderName));
                options.AddPolicy(UploadCorsPolicy, policy => policy.WithOrigins([.. moduleDrawOrigins]).WithMethods(HttpMethods.Post).WithHeaders(ApiKeyFilter.HeaderName, "Content-Type"));
            });
        }
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        public RouteGroupBuilder MapPublicApi()
        {
            var api = endpoints.MapGroup(Prefix).AddEndpointFilter<ApiKeyFilter>();
            api.MapGet("catalogue", GetCatalogueAsync)
                .WithTags("Catalogue")
                .WithSummary("The module standards and end profiles as a Module Draw catalogue file.")
                .WithDescription(CatalogueDescription)
                .Produces<System.Text.Json.JsonElement>(StatusCodes.Status200OK, "application/json") // Any JSON: the schema is Module Draw's.
                .RequireCors(CatalogueCorsPolicy);
            api.MapGet("cargoes", GetCargoTypesAsync).WithTags("Cargo");
            api.MapGet("languages/all/supported", GetSupportedLanguages).WithTags("Language");
            api.MapGet("meetings/{countryId:int?}", GetMeetingsAsync).WithTags("Meeting");
            api.MapPost("endprofiles/{id:int}/drawing", PostEndProfileDrawingAsync)
                .WithTags("End profile")
                .WithSummary("Saves the drawing of an existing end profile from Module Draw. For global administrators and users who may manage end profiles.")
                .WithDescription(EndProfileDrawingDescription)
                .Accepts<System.Text.Json.JsonElement>("application/json")
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
                .RequireCors(UploadCorsPolicy);
            api.MapPost("localities/{id:int}/drawing", PostLocalityDrawingAsync)
                .WithTags("Locality")
                .WithSummary("Saves the drawing of an existing meeting venue from Module Draw. For users who may edit the locality.")
                .WithDescription(LocalityDrawingDescription)
                .Accepts<System.Text.Json.JsonElement>("application/json")
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
                .RequireCors(UploadCorsPolicy);
            api.MapGet("layouts", GetLayoutsForDrawingAsync)
                .WithTags("Layout")
                .WithSummary("The layouts with registered modules, to plan in Module Draw.")
                .WithDescription(LayoutsDescription)
                .RequireCors(CatalogueCorsPolicy);
            api.MapGet("layouts/{id:int}/modules", GetLayoutModulesForDrawingAsync)
                .WithTags("Layout")
                .WithSummary("All modules registered for a layout, with their drawings and stations, to plan it in Module Draw.")
                .WithDescription(LayoutModulesDescription)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .RequireCors(CatalogueCorsPolicy);
            api.MapGet("modules/owners", GetModuleOwnersAsync)
                .WithTags("Module")
                .WithSummary("Whose modules the API key's user may draw in Module Draw.")
                .WithDescription(ModuleOwnersDescription)
                .RequireCors(CatalogueCorsPolicy);
            api.MapGet("modules", GetModulesForDrawingAsync)
                .WithTags("Module")
                .WithSummary("The modules of a person or a group that the API key's user may edit, for drawing them in Module Draw.")
                .WithDescription(ModulesForDrawingDescription)
                .RequireCors(CatalogueCorsPolicy);
            api.MapGet("modules/{id:int}/drawing", GetModuleDrawingAsync)
                .WithTags("Module")
                .WithSummary("A module's drawing, or a module file to draw it in, to change in Module Draw. For users who may edit the module.")
                .WithDescription(GetModuleDrawingDescription)
                .Produces<System.Text.Json.JsonElement>(StatusCodes.Status200OK, "application/json") // Module Draw's format.
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .RequireCors(CatalogueCorsPolicy);
            api.MapGet("modules/{id:int}/autodraw", GetAutoDrawParametersAsync)
                .WithTags("Module")
                .WithSummary("The data a module is auto-drawn from in Module Draw. For users who may edit the module.")
                .WithDescription(AutoDrawDescription)
                .Produces<System.Text.Json.JsonElement>(StatusCodes.Status200OK, "application/json") // Module Draw's format.
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .RequireCors(CatalogueCorsPolicy);
            api.MapGet("modules/{id:int}/skp", GetSkpDrawingAsync)
                .WithTags("Module")
                .WithSummary("A module's SketchUp drawing, to convert it to a Module Draw drawing. For users who may edit the module.")
                .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound);
            api.MapPost("modules/{id:int}/drawing", PostModuleDrawingAsync)
                .WithTags("Module")
                .WithSummary("Saves the drawing of an existing module from Module Draw. For users who may edit the module.")
                .WithDescription(ModuleDrawingDescription)
                .Accepts<System.Text.Json.JsonElement>("application/json")
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status403Forbidden)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
                .RequireCors(UploadCorsPolicy);
            // Any other /api path: 401 without an API key, 404 with one (instead of falling through to the app's pages).
            api.Map("{**path}", () => TypedResults.NotFound()).ExcludeFromDescription();
            return api;
        }
    }

    // An empty result is 200 with an empty list (before release 1.14.3 it was 404 Not Found).

    private static async Task<PublicApiOk<IEnumerable<CargoType>>> GetCargoTypesAsync(IPublicApiSource source) =>
        PublicApiResults.Ok(await source.CargoTypesAsync());

    private static PublicApiOk<IEnumerable<string>> GetSupportedLanguages(IPublicApiSource source) =>
        PublicApiResults.Ok(source.SupportedLanguages());

    private static async Task<PublicApiOk<IEnumerable<Meeting>>> GetMeetingsAsync(int? countryId, string? countries, IPublicApiSource source) =>
        PublicApiResults.Ok(await source.MeetingsAsync(countryId > 0 ? countryId : null, countries));

    /// <summary>Saves an end profile drawing from Module Draw (<see cref="DocumentService.SaveEndProfileDrawingAsync"/>) for the API key's user.</summary>
    private static async Task<Results<Ok<EndProfileDrawingSaved>, ProblemHttpResult>> PostEndProfileDrawingAsync(int id, HttpContext context, IPublicApiSource source)
    {
        var content = await ReadBodyAsync(context.Request, DocumentService.MaxEndProfileDrawingSize);
        if (content is null) return Problem(StatusCodes.Status413PayloadTooLarge, DocumentService.FileTooLargeMessage);
        var result = await source.SaveEndProfileDrawingAsync(context.User, id, content);
        return result.Status switch
        {
            EndProfileDrawingUploadStatus.Saved => TypedResults.Ok(new EndProfileDrawingSaved(id, result.WidthMillimeter, result.HeightMillimeter)),
            EndProfileDrawingUploadStatus.NotFound => Problem(StatusCodes.Status404NotFound, "NotFound"),
            EndProfileDrawingUploadStatus.NotAuthorised => Problem(StatusCodes.Status403Forbidden, "NotAuthorized"),
            EndProfileDrawingUploadStatus.TooLarge => Problem(StatusCodes.Status413PayloadTooLarge, result.MessageKey ?? DocumentService.FileTooLargeMessage),
            EndProfileDrawingUploadStatus.Conflict => Problem(StatusCodes.Status409Conflict, result.MessageKey ?? "EndProfileDrawingIsOlder"),
            _ => Problem(StatusCodes.Status400BadRequest, result.MessageKey ?? "UploadFailed"),
        };
    }

    /// <summary>Saves a meeting venue's locality drawing from Module Draw (<see cref="DocumentService.SaveLocalityDrawingAsync"/>) for the API key's user.</summary>
    private static async Task<Results<Ok<LocalityDrawingSaved>, ProblemHttpResult>> PostLocalityDrawingAsync(int id, HttpContext context, IPublicApiSource source)
    {
        var content = await ReadBodyAsync(context.Request, DocumentService.MaxLocalityDrawingSize);
        if (content is null) return Problem(StatusCodes.Status413PayloadTooLarge, DocumentService.FileTooLargeMessage);
        var result = await source.SaveLocalityDrawingAsync(context.User, id, content);
        return result.Status switch
        {
            LocalityDrawingUploadStatus.Saved => TypedResults.Ok(new LocalityDrawingSaved(id)),
            LocalityDrawingUploadStatus.NotFound => Problem(StatusCodes.Status404NotFound, "NotFound"),
            LocalityDrawingUploadStatus.NotAuthorised => Problem(StatusCodes.Status403Forbidden, "NotAuthorized"),
            LocalityDrawingUploadStatus.TooLarge => Problem(StatusCodes.Status413PayloadTooLarge, result.MessageKey ?? DocumentService.FileTooLargeMessage),
            LocalityDrawingUploadStatus.Conflict => Problem(StatusCodes.Status409Conflict, result.MessageKey ?? "LocalityDrawingIsOlder"),
            _ => Problem(StatusCodes.Status400BadRequest, result.MessageKey ?? "UploadFailed"),
        };
    }

    private static async Task<Ok<IReadOnlyList<LayoutForDrawing>>> GetLayoutsForDrawingAsync(string? country, string? scale, HttpContext context, IPublicApiSource source) =>
        TypedResults.Ok(await source.LayoutsForDrawingAsync(context.User, country, scale));

    private static async Task<Results<Ok<LayoutModulesForDrawing>, ProblemHttpResult>> GetLayoutModulesForDrawingAsync(int id, HttpContext context, IPublicApiSource source) =>
        await source.LayoutModulesForDrawingAsync(context.User, id) is { } modules ? TypedResults.Ok(modules) : Problem(StatusCodes.Status404NotFound, "NotFound");

    private static async Task<Ok<IReadOnlyList<ModuleOwnerChoice>>> GetModuleOwnersAsync(string? query, string? country, string? scale, HttpContext context, IPublicApiSource source) =>
        TypedResults.Ok(await source.ModuleOwnersAsync(context.User, query, country, scale));

    private static async Task<Ok<IReadOnlyList<ModuleForDrawing>>> GetModulesForDrawingAsync(int? personId, int? groupId, string? scale, HttpContext context, IPublicApiSource source) =>
        TypedResults.Ok(await source.ModulesForDrawingAsync(context.User, personId, groupId, scale));

    /// <summary>A module's auto-draw parameters (<see cref="ModuleForDrawingService.AutoDrawParametersAsync"/>), in Module Draw's format.</summary>
    private static async Task<Results<ContentHttpResult, ProblemHttpResult>> GetAutoDrawParametersAsync(int id, HttpContext context, IPublicApiSource source) =>
        ModuleDrawJson(await source.AutoDrawParametersAsync(context.User, id));

    /// <summary>A module's drawing (<see cref="ModuleForDrawingService.DrawingAsync"/>), in Module Draw's format.</summary>
    private static async Task<Results<ContentHttpResult, ProblemHttpResult>> GetModuleDrawingAsync(int id, HttpContext context, IPublicApiSource source) =>
        ModuleDrawJson(await source.ModuleDrawingAsync(context.User, id));

    private static Results<ContentHttpResult, ProblemHttpResult> ModuleDrawJson((ModuleApiStatus Status, string? Json) result) => result.Status switch
    {
        ModuleApiStatus.Found when result.Json is not null => TypedResults.Text(result.Json, "application/json", Encoding.UTF8),
        ModuleApiStatus.NotAuthorised => Problem(StatusCodes.Status403Forbidden, "NotAuthorized"),
        _ => Problem(StatusCodes.Status404NotFound, "NotFound"),
    };

    /// <summary>A module's SketchUp drawing (<see cref="ModuleForDrawingService.SkpDrawingAsync"/>).</summary>
    private static async Task<Results<FileContentHttpResult, ProblemHttpResult>> GetSkpDrawingAsync(int id, HttpContext context, IPublicApiSource source)
    {
        var (status, content, fileName) = await source.SkpDrawingAsync(context.User, id);
        return status switch
        {
            ModuleApiStatus.Found when content is not null => TypedResults.File(content, "application/octet-stream", fileName),
            ModuleApiStatus.NotAuthorised => Problem(StatusCodes.Status403Forbidden, "NotAuthorized"),
            _ => Problem(StatusCodes.Status404NotFound, "NotFound"),
        };
    }

    /// <summary>Saves a module's drawing from Module Draw (<see cref="DocumentService.SaveModuleDrawingAsync"/>) for the API key's user.</summary>
    private static async Task<Results<Ok<ModuleDrawingSaved>, ProblemHttpResult>> PostModuleDrawingAsync(int id, HttpContext context, IPublicApiSource source)
    {
        var content = await ReadBodyAsync(context.Request, DocumentService.MaxModuleDrawingSize);
        if (content is null) return Problem(StatusCodes.Status413PayloadTooLarge, DocumentService.FileTooLargeMessage);
        var result = await source.SaveModuleDrawingAsync(context.User, id, content);
        return result.Status switch
        {
            ModuleDrawingUploadStatus.Saved => TypedResults.Ok(new ModuleDrawingSaved(id)),
            ModuleDrawingUploadStatus.NotFound => Problem(StatusCodes.Status404NotFound, "NotFound"),
            ModuleDrawingUploadStatus.NotAuthorised => Problem(StatusCodes.Status403Forbidden, "NotAuthorized"),
            ModuleDrawingUploadStatus.TooLarge => Problem(StatusCodes.Status413PayloadTooLarge, result.MessageKey ?? DocumentService.FileTooLargeMessage),
            ModuleDrawingUploadStatus.Conflict => Problem(StatusCodes.Status409Conflict, result.MessageKey ?? "ModuleDrawingIsOlder"),
            _ => Problem(StatusCodes.Status400BadRequest, result.MessageKey ?? "UploadFailed"),
        };
    }

    /// <summary>A problem details answer whose <c>key</c> is the resource key of the reason and whose title is its English text.</summary>
    private static ProblemHttpResult Problem(int statusCode, string key) =>
        TypedResults.Problem(title: key.GetLocalizedString("en"), statusCode: statusCode, extensions: new Dictionary<string, object?> { ["key"] = key });

    /// <summary>The request body, or null when it is longer than <paramref name="maxLength"/>; never read further than that.</summary>
    private static async Task<byte[]?> ReadBodyAsync(HttpRequest request, long maxLength)
    {
        if (request.ContentLength > maxLength) return null;
        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, request.HttpContext.RequestAborted)) > 0)
        {
            if (buffer.Length + read > maxLength) return null;
            buffer.Write(chunk, 0, read);
        }
        return buffer.ToArray();
    }

    /// <summary>
    /// The Module Draw catalogue file (<c>tellurian-drawing</c>, kind <c>Catalogue</c>) with the module standards and end profiles,
    /// in Module Draw's own format and not in <see cref="PublicApiJson"/>. Optional filters: <paramref name="scale"/>, a scale's
    /// short name such as <c>H0</c>, and <paramref name="country"/>, a two-letter code, which leaves out the national standards
    /// of other countries.
    /// </summary>
    private static async Task<ContentHttpResult> GetCatalogueAsync(string? scale, string? country, IPublicApiSource source) =>
        TypedResults.Text(await source.CatalogueAsync(scale, country), "application/json", Encoding.UTF8);
}