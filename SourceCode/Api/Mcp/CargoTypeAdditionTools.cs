using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Api.Mcp;

/// <summary>
/// The MCP tools for adding a cargo type (<see cref="CargoTypeAdditionService"/>): a check of a proposed name, and the addition, the
/// only tool that writes. It adds as the API key's user.
/// </summary>
[McpServerToolType]
public sealed class CargoTypeAdditionTools(CargoTypeAdditionService additions, IHttpContextAccessor httpContextAccessor)
{
    [McpServerTool(Name = "check_cargo_type_name", Title = "Check a new cargo type's name", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "The first step when a user wants a new cargo type: checks the proposed name in the user's language against the existing cargo " +
        "types. When the name is already an existing cargo type's, tell the user which: the new one can't have that name. When cargo " +
        "types with similar names are returned, ask the user whether one of them is the same goods, and if so, to use it. Otherwise " +
        "propose the name in all nine languages within the returned maximum lengths and an NHM code that fits (find it with " +
        "list_cargo_groups and includeEmpty), let the user confirm or correct them, and then call add_cargo_type.")]
    public Task<CargoNameCheck> CheckCargoTypeNameAsync(
        [Description("The proposed name, such as 'Leksaker'.")] string name,
        [Description("The name's two-letter language code: en, de, da, sv, nb, nl, pl, fr or it.")] string language) =>
        additions.CheckNameAsync(name, language);

    [McpServerTool(Name = "add_cargo_type", Title = "Add a cargo type", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description(
        "Adds a cargo type to the Module Registry, for the user of the API key, after check_cargo_type_name and after the user has " +
        "confirmed the names and the NHM code. It needs the name in all nine languages, each within its maximum length, and an NHM code " +
        "in the NHM classification that fits the goods. It is refused when a name is missing or too long, when an existing cargo type " +
        "has the same name in a language, or similar names in every language, or when the NHM code is missing or unknown; the result " +
        "then explains why, so tell the user. Never call it again with changed names only to get past an existing cargo type.")]
    public Task<CargoTypeAdditionResult> AddCargoTypeAsync(
        [Description("The NHM code that fits the goods, such as 9503 (the chapter and heading digits, up to eight).")] string nhmCode,
        [Description("The name in English.")] string en,
        [Description("The name in German.")] string de,
        [Description("The name in Danish.")] string da,
        [Description("The name in Swedish.")] string sv,
        [Description("The name in Norwegian (bokmål).")] string nb,
        [Description("The name in Dutch.")] string nl,
        [Description("The name in Polish.")] string pl,
        [Description("The name in French.")] string fr,
        [Description("The name in Italian.")] string it,
        [Description("The usual wagon classes, such as 'Gbs' or 'Hbis', at most 10 characters. Optional.")] string? defaultClasses = null,
        [Description("True when the goods are sent as express goods. Default false.")] bool isExpress = false,
        [Description("True when the goods need cooling. Default false.")] bool isCoolingRequired = false) =>
        additions.AddAsync(httpContextAccessor.HttpContext?.User, new NewCargoType(
            nhmCode,
            new Dictionary<string, string?> { ["en"] = en, ["de"] = de, ["da"] = da, ["sv"] = sv, ["nb"] = nb, ["nl"] = nl, ["pl"] = pl, ["fr"] = fr, ["it"] = it },
            defaultClasses, isExpress, isCoolingRequired));
}