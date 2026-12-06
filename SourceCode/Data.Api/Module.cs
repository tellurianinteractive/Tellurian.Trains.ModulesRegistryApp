namespace ModulesRegistry.Data.Api;

/// <summary>Whose modules a user may draw for Module Draw: the user, a group, or another person (for administrators).</summary>
/// <param name="Kind"><c>Person</c> or <c>Group</c>.</param>
/// <param name="Id">The person's or group's id.</param>
/// <param name="Name">The name to show.</param>
public record ModuleOwnerChoice(string Kind, int Id, string Name)
{
    public const string Person = nameof(Person);
    public const string Group = nameof(Group);
}

/// <summary>A module that the user may edit, with what Module Draw needs to tell how it can be drawn.</summary>
public record ModuleForDrawing(
    int Id,
    string Name,
    string? ConfigurationLabel,
    string Scale,
    string Standard,
    int NumberOfThroughTracks,
    double Length,
    double? Width,
    double? Straight,
    double? Radius,
    double? Angle,
    int NumberOfExits,
    bool IsStation,
    bool IsDuckunder,
    bool IsEndOfLine,
    bool IsTurntable,
    bool IsEndProfileSwitcher,
    bool IsUnavailable,
    bool HasDrawing,
    bool HasSkpDrawing);

/// <summary>A module's drawing saved in the Registry.</summary>
public record ModuleDrawingSaved(int ModuleId);
