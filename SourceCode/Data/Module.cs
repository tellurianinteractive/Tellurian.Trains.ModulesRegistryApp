#nullable disable

using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using ModulesRegistry.Data.Extensions;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using static ModulesRegistry.Resources.Strings;

namespace ModulesRegistry.Data;
#pragma warning disable IDE0028 // Simplify collection initialization

public partial class Module
{
    public Module()
    {
        ModuleExits = new HashSet<ModuleExit>();
        ModuleOwnerships = new HashSet<ModuleOwnership>();
        IsStandAlone = true;
    }

    public int Id { get; set; }
    public string FullName { get; set; }
    public int ScaleId { get; set; }
    public int StandardId { get; set; }
    public string Theme { get; set; }
    public short? RepresentsFromYear { get; set; }
    public short? RepresentsUptoYear { get; set; }
    public double? Radius { get; set; }
    public double? Angle { get; set; }
    public double? Straight { get; set; }
    public double Length { get; set; }
    public double? Width { get; set; }
    public short NumberOfThroughTracks { get; set; }
    public bool Is2R { get; set; }
    public bool Is3R { get; set; }
    public bool IsTurntable { get; set; }
    public bool IsDuckunder { get; set; }
    public bool IsStandAlone { get; set; }
    public bool IsEndOfLine { get; set; }
    public bool IsEndProfileSwitcher { get; set; }
    public bool IsSignalModule { get; set; }
    public bool IsUnavailable { get; set; }
    public bool HasIntegratedLocoNet { get; set; }
    public int ObjectVisibilityId { get; set; }
    public int FunctionalState { get; set; }
    public int LandscapeState { get; set; }
    public int? DwgDrawingId { get; set; }
    public int? SkpDrawingId { get; set; }
    public int? PdfDocumentationId { get; set; }
    /// <summary>
    /// The module's drawing from Module Draw: a module file (<c>.module.json</c>).
    /// </summary>
    public int? ModuleDrawingId { get; set; }
    public string Note { get; set; }
    public int? StationId { get; set; }
    public int? FremoNumber { get; set; }
    public string PackageLabel { get; set; }
    public string ConfigurationLabel { get; set; }
    public short? NumberOfSections { get; set; }
    public int SignalFeature { get; set; }
    public int OverheadLineFeature { get; set; }
    public short? SpeedLimit { get; set; }
    public int LandscapeSeason { get; set; }
    public int? StoredAtLocalityId { get; set; }
    /// <summary>
    /// The module's theme (<see cref="Data.Theme"/>): what it is built for, used where themes must not be mixed, such as waybills.
    /// From the standard when the module is added.
    /// </summary>
    public int PrimaryThemeId { get; set; } = (int)Data.Theme.Europe;
    /// <summary>
    /// Another theme the module may also be registered at meetings with; nothing else follows from it. Null when there is none.
    /// </summary>
    public int? SecondaryThemeId { get; set; }
    /// <summary>
    /// Start date of the latest meeting the module was registered to; kept when meetings are deleted.
    /// </summary>
    public DateTimeOffset? LastMeetingRegistrationDate { get; set; }

    public virtual Document DwgDrawing { get; set; }
    public virtual Document SkpDrawing { get; set; }
    public virtual Document PdfDocumentation { get; set; }
    public virtual Document ModuleDrawing { get; set; }
    public virtual Scale Scale { get; set; }
    public virtual ModuleStandard Standard { get; set; }
    public virtual Station Station { get; set; }
    public virtual Locality StoredAtLocality { get; set; }
    public virtual ICollection<ModuleExit> ModuleExits { get; set; }
    public virtual ICollection<ModuleOwnership> ModuleOwnerships { get; set; }
    public virtual ICollection<GroupLayoutModule> GroupLayoutModules { get; set; }
}

# nullable enable
public static class ModuleExtensions
{
    public static MarkupString Description(this Module me, bool compact = false)
    {
        var text = new StringBuilder(100);
        text.Append(me.Standard is null ? "" : $"{me.Standard.ShortName}");

        if (me.HasDimensionsInDrawing())
        {
            if (me.NumberOfThroughTracks > 0) text.Append(", ").Append(me.NumberOfThroughTracks == 1 ? SingleTrack : me.NumberOfThroughTracks == 2 ? DoubleTrack : $"{me.NumberOfThroughTracks} {ThroughTracks.ToLowerInvariant()}");
            if (me.Length > 0) text.Append($", {me.Length}mm");
            text.Append($", {SeeDrawingForDimensions}");
        }
        else if (me.IsCurve() && me.IsStraight())
        {
            text.Append(", ");
            text.Append(Straight);
            text.Append('/');
            text.Append(Curve);
            text.Append(me.NumberOfThroughTracks == 0 ? "" : me.NumberOfThroughTracks == 1 ? SingleTrack : me.NumberOfThroughTracks == 2 ? DoubleTrack : $"{me.NumberOfThroughTracks} {ThroughTracks.ToLowerInvariant()}");
            text.Append($", {me.TotalLength()}mm");
            if (me.Angle.HasValue) text.Append($" {me.Angle.Value}º");
            if (me.Radius.HasValue) text.Append($" r={me.Radius!.Value}mm");
        }
        else if (me.IsCurve())
        {
            text.Append(", ");
            text.Append(Curve);
            text.Append(", ");
            text.Append(me.NumberOfThroughTracks == 0 ? "" : me.NumberOfThroughTracks == 1 ? SingleTrack : me.NumberOfThroughTracks == 2 ? DoubleTrack : $"{me.NumberOfThroughTracks} {ThroughTracks.ToLowerInvariant()}");
            text.Append($", {me.TotalLength()}mm");
            if (me.Angle.HasValue) text.Append($" {me.Angle.Value}º");
            if (me.Radius.HasValue) text.Append($" r={me.Radius.Value}mm");
        }
        else if (me.IsStraight())
        {
            text.Append(", ");
            text.Append(Straight);
            text.Append(", ");
            text.Append(me.NumberOfThroughTracks == 0 ? "" : me.NumberOfThroughTracks == 1 ? SingleTrack : me.NumberOfThroughTracks == 2 ? DoubleTrack : $"{me.NumberOfThroughTracks} {ThroughTracks.ToLowerInvariant()}");
            text.Append(me.TotalLength() == 0 ? """<span style="color: red">, 0mm</span>""" : $", {me.TotalLength()}mm");
        }
        if (me.Is2R && me.Is3R)
        {
            text.Append(", 2R/3R");
        }
        else if (me.Is3R)
        {
            text.Append(", 3R");
        }
        if (!me.IsStandAlone)
        {
            text.Append(", ");
            text.Append($"""<span style="color: red">{NotStandalone}</span>""");
        }

        if (me.IsOperationsPlace())
        {
            text.Append($""", <span style="font-weight: bold;"">{OperationsPlace}</span>""");
            if (me.Station.StationTracks.Count > 0) text.Append($", {me.NumberOfTimetabledTracks()} {Tracks.ToLowerInvariant()}");
            if (me.Station.HasTurntable) text.Append($", {Turntable}");
            if (me.Station.IsShadow) text.Append($", {ShadowStation}");
            if (me.Station.IsJunction) text.Append($", {Junction}");
        }
        if (me.IsSignalModule)
        {
            text.Append($", {SignalModule}");
        }
        if (me.IsEndProfileSwitcher)
        {
            text.Append($", {EndProfileSwitcher}");
        }
        if (me.IsEndOfLine)
        {
            text.Append($", {EndOfLine}");
        }
        if (me.IsDuckunder)
        {
            text.Append($", {Duckunder}");
        }
        if (!compact && me.Note.HasValue)
        {
            text.Append(", ");
            text.Append(me.Note);
        }
        return new(text.ToString());
    }

    private static bool IsCurve(this Module me) => me.Angle is not null and not 0;
    private static bool IsStraight(this Module me) => me.Angle is null or 0;
    private static bool IsOperationsPlace(this Module me) => me.Station is not null && me.Station.PrimaryModuleId == me.Id;

    public static Module Clone(this Module me) =>
        new()
        {
            Angle = me.Angle,
            ConfigurationLabel = me.ConfigurationLabel,
            FullName = me.CloneFullName(),
            FunctionalState = me.FunctionalState,
            HasIntegratedLocoNet = me.HasIntegratedLocoNet,
            Is2R = me.Is2R,
            Is3R = me.Is3R,
            IsDuckunder = me.IsDuckunder,
            IsStandAlone = me.IsStandAlone,
            IsEndOfLine = me.IsEndOfLine,
            IsTurntable = me.IsTurntable,
            IsUnavailable = me.IsUnavailable,
            StoredAtLocalityId = me.StoredAtLocalityId,
            LandscapeSeason = me.LandscapeSeason,
            LandscapeState = me.LandscapeState,
            Length = me.Length,
            ModuleExits = me.ModuleExits.Select(it => new ModuleExit
            {
                Direction = it.Direction,
                EndProfileId = it.EndProfileId,
                Label = it.Label
            }).ToArray(),
            ModuleOwnerships = me.ModuleOwnerships.Select(it => new ModuleOwnership
            {
                PersonId = it.PersonId,
                GroupId = it.GroupId,
                OwnedShare = it.OwnedShare
            }).ToArray(),
            Note = me.Note,
            NumberOfSections = me.NumberOfSections,
            NumberOfThroughTracks = me.NumberOfThroughTracks,
            ObjectVisibilityId = me.ObjectVisibilityId,
            OverheadLineFeature = me.OverheadLineFeature,
            PackageLabel = me.PackageLabel,
            Radius = me.Radius,
            RepresentsFromYear = me.RepresentsFromYear,
            RepresentsUptoYear = me.RepresentsUptoYear,
            ScaleId = me.ScaleId,
            SignalFeature = me.SignalFeature,
            SpeedLimit = me.SpeedLimit,
            StandardId = me.StandardId,
            Straight = me.Straight,
            Theme = me.Theme,
            Width = me.Width,
        };

    public static string FullNameAndConfiguration(this Module module) =>
        module.FremoNumber.HasValue && module.IsOperationsPlace() ? $"{module?.FremoName()} {module?.Station.FullName}" :
        module.FremoNumber.HasValue ? module?.FremoName() ?? string.Empty :
        module.ConfigurationLabel.HasValue ? $"{module.FullName} {module.ConfigurationLabel.ToLowerInvariant()}" : module.FullName;
    public static string PackageName(this Module module) => module.PackageLabel.HasValue ? module.PackageLabel : module.FullName;
    public static ModuleOwnership? ModuleOwnership(this Module module, ModuleOwnershipRef ownershipRef) =>
        module.ModuleOwnerships.SingleOrDefault(mo => mo.GroupId == ownershipRef.GroupId || mo.PersonId == ownershipRef.PersonId);

    static string CloneFullName(this Module module)
    {
        var random = new Random();
        var appended = $"-{random.Next(1, 1000)}";
        var totalLength = module.FullName.Length + appended.Length;
        if (totalLength <= 50) return $"{module.FullName}{appended}";
        return $"{module.FullName[..(50 - appended.Length)]}{appended}";
    }

    public static bool IsPrimaryStationModule([NotNullWhen(true)] this Module? me) => me is not null && me.Station is not null && me.Id == me.Station.PrimaryModuleId;
    public static bool HasCargoCustomers([NotNullWhen(true)] this Module? me) => me.IsPrimaryStationModule() && me.Station.HasCargoCustomers;
    public static int NumberOfTimetabledTracks(this Module? me) =>
        me is not null && me.Station is not null ? me.Station.StationTracks.Count(st => st.DirectionId > 0) : 1;
    public static IEnumerable<int> DocumentIds(this Module me)
    {
        if (me.PdfDocumentationId.HasValue) yield return me.PdfDocumentationId.Value;
        if (me.DwgDrawingId.HasValue) yield return me.DwgDrawingId.Value;
        if (me.SkpDrawingId.HasValue) yield return me.SkpDrawingId.Value;
        if (me.ModuleDrawingId.HasValue) yield return me.ModuleDrawingId.Value;
    }

    public static double TotalLength(this Module me)
    {
        double? curveLength = me.Angle.HasValue && me.Radius.HasValue ? Math.Round(Math.PI * me.Angle.Value * me.Radius.Value / 180.0, 0) : null;
        if (curveLength.HasValue && me.Straight.HasValue) return curveLength.Value + me.Straight.Value;
        if (curveLength.HasValue) return curveLength.Value;
        if (me.Straight.HasValue) return me.Straight.Value;
        return me.HasDimensionsInDrawing() ? me.Length : 0.0;
    }

    /// <summary>Whether the module has a straight part or a curve, which give its length.</summary>
    public static bool HasDimensions(this Module me) => me.Straight.HasValue || me.Radius.HasValue && me.Angle.HasValue;

    /// <summary>
    /// Whether the module's dimensions are only in its drawing, since a straight and a curve can't describe it, such as when it has more
    /// than two end plates. Its length is then the drawing's.
    /// </summary>
    public static bool HasDimensionsInDrawing([NotNullWhen(true)] this Module? me) => me is { ModuleDrawingId: not null } && !me.HasDimensions();

}

public static class ModuleThemeExtensions
{
    extension(Module module)
    {
        /// <summary>
        /// Whether the module may be registered to a layout with the theme <paramref name="themeId"/>: its primary or secondary theme.
        /// </summary>
        public bool HasTheme(int themeId) => module.PrimaryThemeId == themeId || module.SecondaryThemeId == themeId;
    }
}

public static class ModuleMeetingRegistrationExtensions
{
    extension(Module module)
    {
        /// <summary>
        /// Remembers the start date of a meeting the module is registered to, when it is later than the one stored, so it is known
        /// when the module was last used also after the meeting is deleted. Returns true when the date changed.
        /// </summary>
        public bool UpdateLastMeetingRegistrationDate(DateTime meetingStartDate)
        {
            var date = meetingStartDate.AsMeetingRegistrationDate;
            if (module.LastMeetingRegistrationDate >= date) return false;
            module.LastMeetingRegistrationDate = date;
            return true;
        }
    }

    extension(DateTime meetingStartDate)
    {
        /// <summary>
        /// The meeting's start date as stored in <see cref="Module.LastMeetingRegistrationDate"/>: midnight with offset zero,
        /// the same value as the one-off script SetLastMeetingRegistrationDate.sql writes.
        /// </summary>
        public DateTimeOffset AsMeetingRegistrationDate => new(DateTime.SpecifyKind(meetingStartDate.Date, DateTimeKind.Unspecified), TimeSpan.Zero);
    }
}

public static class ModuleExtensionsForFremoName
{
    public static string? FremoName(this Module me)
    {
        if (me.FremoNumber.HasValue && me.ModuleOwnerships?.Count > 0)
        {
            if (me.ModuleOwnerships.First().Person?.FremoOwnerSignature is not null)
            {
                return $"{me.ModuleOwnerships.First().Person.FremoOwnerSignature}{me.FremoNumber.Value:000}";
            }
            else if (me.ModuleOwnerships.First().Group is not null)
            {
                return $"{me.ModuleOwnerships.First().Group.ShortName}{me.FremoNumber.Value:000}";
            }
        }
        return null;
    }

    /// <summary>
    /// The module's first owner with a share, the one whose prefix marks it: assistants, who have no share, are not. The owners must be
    /// loaded.
    /// </summary>
    public static ModuleOwnership? PrincipalOwner(this Module me) =>
        me.ModuleOwnerships?.Where(mo => mo.OwnedShare > 0).OrderBy(mo => mo.Id).FirstOrDefault();

    /// <summary>
    /// The letters the module's principal owner marks modules with: a person's FREMO owner signature, or a group's short name; null when
    /// there is none. The owners must be loaded with their person and group.
    /// </summary>
    public static string? OwnerPrefix(this Module me) =>
        me.PrincipalOwner() switch
        {
            { Person: { } person } => person.FremoOwnerSignature.OrNullIfEmpty,
            { Group: { } group } => group.ShortName.OrNullIfEmpty,
            _ => null,
        };

    /// <summary>True when the module's number and prefix are a FREMO module name: its principal owner is a person with a FREMO owner signature.</summary>
    public static bool HasFremoDesignation(this Module me) =>
        me.FremoNumber.HasValue && me.PrincipalOwner()?.Person?.FremoOwnerSignature.OrNullIfEmpty is not null;

    public static bool HasAnyFremoName(this IEnumerable<Module>? modules) =>
        modules?.Any(m => m.FremoNumber.HasValue && m.ModuleOwnerships.Any(mo => (mo.Person?.FremoOwnerSignature.HasValue == true) || (mo.Group?.ShortName.HasValue == true))) == true;
}

public static class ModuleMapping
{
    internal static void MapModule(this ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Module>(entity =>
        {
            entity.ToTable("Module");

            entity.Property(e => e.ConfigurationLabel).HasMaxLength(10);

            entity.Property(e => e.FullName)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(e => e.Note).HasMaxLength(255);

            entity.Property(e => e.NumberOfThroughTracks).HasDefaultValueSql("((1))");

            entity.Property(e => e.PackageLabel).HasMaxLength(10);

            entity.Property(e => e.Theme).HasMaxLength(50);

            entity.HasOne(d => d.DwgDrawing)
                .WithMany()
                .HasForeignKey(d => d.DwgDrawingId);

            entity.HasOne(d => d.SkpDrawing)
                .WithMany()
                .HasForeignKey(d => d.SkpDrawingId);

            entity.HasOne(d => d.PdfDocumentation)
                .WithMany()
                .HasForeignKey(d => d.PdfDocumentationId)
                .OnDelete(DeleteBehavior.ClientCascade);

            entity.HasOne(d => d.Scale)
                .WithMany(p => p.Modules)
                .HasForeignKey(d => d.ScaleId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Station)
                  .WithMany(p => p.Modules)
                  .HasForeignKey(d => d.StationId)
                  .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasMany(d => d.GroupLayoutModules)
                .WithOne(d => d.Module)
                .HasForeignKey(d => d.ModuleId);
            entity.Property(e => e.Is2R).HasDatabaseDefault("1");
            entity.Property(e => e.Is3R).HasDatabaseDefault("0");
            entity.Property(e => e.IsTurntable).HasDatabaseDefault("0");
            entity.Property(e => e.IsDuckunder).HasDatabaseDefault("0");
            entity.Property(e => e.IsStandAlone).HasDatabaseDefault("1");
            entity.Property(e => e.IsEndOfLine).HasDatabaseDefault("0");
            entity.Property(e => e.IsSignalModule).HasDatabaseDefault("0");
            entity.Property(e => e.IsEndProfileSwitcher).HasDatabaseDefault("0");
            entity.Property(e => e.FunctionalState).HasDatabaseDefault("0");
            entity.Property(e => e.LandscapeState).HasDatabaseDefault("0");
            entity.Property(e => e.LandscapeSeason).HasDatabaseDefault("0");
            entity.Property(e => e.SignalFeature).HasDatabaseDefault("0");
            entity.Property(e => e.OverheadLineFeature).HasDatabaseDefault("0");
            entity.Property(e => e.ObjectVisibilityId).HasDatabaseDefault("0");
            entity.Property(e => e.HasIntegratedLocoNet).HasDatabaseDefault("0");
            entity.Property(e => e.IsUnavailable).HasDatabaseDefault("0");
            entity.HasOne(e => e.Standard)
                .WithMany()
                .HasForeignKey(e => e.StandardId)
                .OnDelete(DeleteBehavior.ClientCascade);
            entity.HasIndex(e => e.StationId, "IX_Module_StationId");
            entity.HasOne(e => e.StoredAtLocality)
                .WithMany()
                .HasForeignKey(e => e.StoredAtLocalityId)
                .HasConstraintName("FK_Module_StoredAtLocality")
                .OnDelete(DeleteBehavior.NoAction);
            entity.HasIndex(e => e.StoredAtLocalityId, "IX_Module_StoredAtLocalityId");
            entity.HasOne(e => e.ModuleDrawing)
                .WithMany()
                .HasForeignKey(e => e.ModuleDrawingId)
                .HasConstraintName("FK_Module_ModuleDrawing")
                .OnDelete(DeleteBehavior.NoAction);
            entity.Property(e => e.LastMeetingRegistrationDate);
            entity.Property(e => e.PrimaryThemeId).HasDatabaseDefault("1");
            entity.Property(e => e.SecondaryThemeId);
        });
}



