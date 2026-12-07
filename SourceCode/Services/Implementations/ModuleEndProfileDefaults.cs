namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// The default end profile (decided 2026-12-07): apps such as Module Draw's SketchUp converter choose it when several end profiles of the
/// same scale, plate width and number of tracks fit a module end equally well. Only one end profile of the same scale, width and number
/// of tracks may be the default, and a default needs a width and a number of tracks. Checked when an end profile is saved
/// (<see cref="ModuleEndProfileService.SaveAsync"/>).
/// </summary>
public static class ModuleEndProfileDefaults
{
    extension(ModuleEndProfile profile)
    {
        /// <summary>True when <paramref name="other"/> is another end profile of the same scale, width and number of tracks.</summary>
        public bool IsSameKindAs(ModuleEndProfile other) =>
            other.Id != profile.Id &&
            other.ScaleId == profile.ScaleId &&
            other.WidthMillimeter == profile.WidthMillimeter &&
            other.NumberOfTracks == profile.NumberOfTracks;

        /// <summary>True when the end profile is the default but lacks its width or its number of tracks.</summary>
        public bool IsDefaultWithoutWidthOrTracks =>
            profile.IsDefault && (profile.WidthMillimeter is null || profile.NumberOfTracks is null);

        /// <summary>
        /// The other default among <paramref name="others"/> with the same scale, width and number of tracks, when the end profile is the
        /// default too; otherwise null. The end profile itself, as saved before, is never in conflict with itself.
        /// </summary>
        public ModuleEndProfile? ConflictingDefault(IEnumerable<ModuleEndProfile> others) =>
            profile.IsDefault ? others.FirstOrDefault(other => other.IsDefault && profile.IsSameKindAs(other)) : null;
    }
}