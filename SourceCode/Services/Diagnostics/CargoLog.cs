using Microsoft.Extensions.Logging;

namespace ModulesRegistry.Services.Diagnostics;

/// <summary>
/// Cargo type events, event ids 6000–6999: cargo types added by users through the MCP server, and those refused.
/// </summary>
/// <remarks>
/// The proposed name is logged, an exception to logging only ids: it is the name of goods, at most a few dozen characters, and the
/// log is how added and refused cargo types are reviewed.
/// </remarks>
public static partial class CargoLog
{
    public const int CargoTypeAddedEventId = 6001;
    public const int CargoTypeRefusedEventId = 6002;

    [LoggerMessage(EventId = CargoTypeAddedEventId, Level = LogLevel.Information, Message = "Cargo type {CargoTypeId} '{CargoName}' with NHM code {NhmCode} added by user {UserId}")]
    public static partial void CargoTypeAdded(this ILogger logger, int cargoTypeId, string cargoName, string nhmCode, int userId);

    [LoggerMessage(EventId = CargoTypeRefusedEventId, Level = LogLevel.Warning, Message = "Cargo type '{CargoName}' with NHM code {NhmCode} refused for user {UserId}: {Reasons}")]
    public static partial void CargoTypeRefused(this ILogger logger, string cargoName, string nhmCode, int userId, string reasons);
}