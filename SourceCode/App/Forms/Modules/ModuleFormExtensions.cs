using ModulesRegistry.Data;

namespace ModulesRegistry.Forms.Modules;

public static class ModuleFormExtensions
{
    extension(Module entity)
    {
        /// <summary>Entity → form data (GET: populate the form).</summary>
        public ModuleFormData AsFormData() => new()
        {
            StandardId = entity.StandardId,
            FullName = entity.FullName ?? string.Empty,
            ConfigurationLabel = entity.ConfigurationLabel,
            PackageLabel = entity.PackageLabel,
            FremoNumber = entity.FremoNumber,
            ObjectVisibilityId = entity.ObjectVisibilityId,
            FunctionalState = entity.FunctionalState,
            LandscapeState = entity.LandscapeState,
            LandscapeSeason = entity.LandscapeSeason,
            SignalFeature = entity.SignalFeature,
            OverheadLineFeature = entity.OverheadLineFeature,
            StationId = entity.StationId,
            StoredAtLocalityId = entity.StoredAtLocalityId,
            Theme = entity.Theme,
            PrimaryThemeId = entity.PrimaryThemeId.IsTheme ? entity.PrimaryThemeId : null,
            SecondaryThemeId = entity.SecondaryThemeId,
            Radius = entity.Radius,
            Angle = entity.Angle,
            Straight = entity.Straight,
            Width = entity.Width,
            IsUnavailable = entity.IsUnavailable,
            IsStandAlone = entity.IsStandAlone,
            IsTurntable = entity.IsTurntable,
            IsDuckunder = entity.IsDuckunder,
            IsSignalModule = entity.IsSignalModule,
            IsEndProfileSwitcher = entity.IsEndProfileSwitcher,
            IsEndOfLine = entity.IsEndOfLine,
            HasIntegratedLocoNet = entity.HasIntegratedLocoNet,
            Is2R = entity.Is2R,
            Is3R = entity.Is3R,
            Note = entity.Note,
            NumberOfSections = entity.NumberOfSections,
            RepresentsFromYear = entity.RepresentsFromYear,
            RepresentsUptoYear = entity.RepresentsUptoYear,
            SpeedLimit = entity.SpeedLimit,
            NumberOfThroughTracks = entity.NumberOfThroughTracks,
        };
    }

    extension(ModuleFormData form)
    {
        /// <summary>
        /// Form data → entity. Edit: <c>form.AsEntity(existing)</c> only touches the fields the form owns; the scale, length, documents,
        /// exits and owners stay (the service sets scale and length). Create: <c>form.AsEntity()</c> starts from a new entity; the owner
        /// is given to the service. Call it only with validated form data.
        /// </summary>
        public Module AsEntity(Module? existing = null)
        {
            var entity = existing ?? new Module();
            entity.StandardId = form.StandardId;
            entity.FullName = form.FullName;
            entity.ConfigurationLabel = form.ConfigurationLabel;
            entity.PackageLabel = form.PackageLabel;
            entity.FremoNumber = form.FremoNumber;
            entity.ObjectVisibilityId = form.ObjectVisibilityId;
            entity.FunctionalState = form.FunctionalState;
            entity.LandscapeState = form.LandscapeState;
            entity.LandscapeSeason = form.LandscapeSeason;
            entity.SignalFeature = form.SignalFeature;
            entity.OverheadLineFeature = form.OverheadLineFeature;
            entity.Theme = form.Theme;
            entity.PrimaryThemeId = form.PrimaryThemeId ?? 0; // The service gives the standard's theme.
            entity.SecondaryThemeId = form.SecondaryThemeId;
            // Not shown in the form, and so not posted, when only the drawing has them.
            if (!entity.HasDimensionsInDrawing())
            {
                entity.Radius = form.Radius;
                entity.Angle = form.Angle;
                entity.Straight = form.Straight;
                entity.Width = form.Width;
            }
            entity.IsUnavailable = form.IsUnavailable;
            entity.IsStandAlone = form.IsStandAlone;
            entity.IsTurntable = form.IsTurntable;
            entity.IsDuckunder = form.IsDuckunder;
            entity.IsSignalModule = form.IsSignalModule;
            entity.IsEndProfileSwitcher = form.IsEndProfileSwitcher;
            entity.IsEndOfLine = form.IsEndOfLine;
            entity.HasIntegratedLocoNet = form.HasIntegratedLocoNet;
            entity.Is2R = form.Is2R;
            entity.Is3R = form.Is3R;
            entity.Note = form.Note;
            entity.StationId = form.StationId is null or 0 ? null : form.StationId;
            entity.StoredAtLocalityId = form.StoredAtLocalityId is null or 0 ? null : form.StoredAtLocalityId;
            entity.NumberOfSections = (short?)form.NumberOfSections;
            entity.RepresentsFromYear = (short?)form.RepresentsFromYear;
            entity.RepresentsUptoYear = (short?)form.RepresentsUptoYear;
            entity.SpeedLimit = (short?)form.SpeedLimit;
            entity.NumberOfThroughTracks = (short)form.NumberOfThroughTracks;
            return entity;
        }
    }
}