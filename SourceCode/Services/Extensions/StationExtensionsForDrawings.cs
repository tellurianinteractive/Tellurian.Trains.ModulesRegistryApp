using Tellurian.Trains.Models.Drawings;
using Tellurian.Trains.Models.Layouts;
using DrawnModule = Tellurian.Trains.Models.Drawings.Module;
using DrawnStation = Tellurian.Trains.Models.Layouts.Station;
using DrawnTrack = Tellurian.Trains.Models.Layouts.StationTrack;
using Station = ModulesRegistry.Data.Station;
using StationTrack = ModulesRegistry.Data.StationTrack;

namespace ModulesRegistry.Services.Extensions;

/// <summary>
/// A station and its tracks in the drawing of its module (decided 2026-12-12). The Registry writes them into the module file as the
/// module's operation location and list of tracks; in Module Draw the user assigns the drawn track segments to the tracks, one or
/// several to each, and the Timetable Planner gets the tracks with the layout drawing. Tracks are the same when their designations
/// are, ignoring case.
/// </summary>
/// <remarks>
/// <para>
/// The Registry is authoritative for what the station is called and for a track's direction, platform, speed limit, usage and whether
/// it is a main track or lockable; a speed limit it lacks is taken from the drawing. No track is ever removed, in the drawing or in the
/// Registry.
/// </para>
/// <para>
/// The length that trains can use is often shorter than the drawn track, for clearance or because of where a signal stands. So the
/// Registry's length is written as an entered one (<c>IsLengthEntered</c>), which Module Draw keeps instead of the length it works
/// out, unless the two are the same. It may be longer than the segments assigned to the track so far: it is never shortened here, also
/// not on upload, since Module Draw warns the user, who assigns more segments or enters a shorter length.
/// </para>
/// </remarks>
public static class StationExtensionsForDrawings
{
    private const int MaxDesignationLength = 5;
    private const int MaxUsageNoteLength = 50;

    /// <summary>Lengths in metres that differ less are the same: they are given to the millimetre.</summary>
    private const double LengthTolerance = 0.0005;

    extension(Station station)
    {
        /// <summary>
        /// Writes the station with its tracks into <paramref name="module"/>, the drawn module it is on. A track the drawing lacks is
        /// added without any segments; segments assigned to a track stay assigned to it. The station must be loaded with its tracks.
        /// </summary>
        /// <param name="module">The drawn module.</param>
        /// <param name="countryCode">The two-letter code of the station's country; the drawing's is kept when it isn't known.</param>
        /// <param name="inLayout">The station in a layout, whose name and signature there are used; null outside a layout.</param>
        public void WriteTo(DrawnModule module, string? countryCode, LayoutStation? inLayout = null)
        {
            ArgumentNullException.ThrowIfNull(module);
            var location = module.OperationLocation ?? station.AsOperationLocation();
            location.Name = inLayout?.OtherName.OrNullIfEmpty ?? station.FullName;
            location.Signature = inLayout?.OtherSignature.OrNullIfEmpty ?? station.Signature;
            if (countryCode.HasValue) location.CountryCode = countryCode.ToUpperInvariant();
            location.IsTerminus = station.IsTerminus;
            location.IsHarbour = station.IsHarbour;
            location.IsKeyRequired = station.IsKeyRequired;
            if (station.IsKeyRequired && station.LockKeyName.HasValue) (location.LockKey ??= new()).Name = station.LockKeyName;
            if (location is DrawnStation drawnStation) drawnStation.IsShadow = station.IsShadow;
            location.ExternalReferences = ExternalReferences.WithModuleRegistryId(location.ExternalReferences, ExternalReferences.StationId, station.Id);
            module.OperationLocation ??= location;

            var nextId = module.NextTrackId;
            foreach (var track in station.StationTracks.OrderBy(t => t.DisplayOrder).ThenBy(t => t.Id))
            {
                var drawn = module.Tracks.FirstOrDefault(t => t.Designation.IsSameDesignation(track.Designation));
                if (drawn is null)
                {
                    drawn = new DrawnTrack { Id = nextId++, Designation = track.Designation.Trim(), Station = location };
                    module.Tracks.Add(drawn);
                }
                track.WriteTo(drawn, module.HasSegments(drawn));
            }
        }

        /// <summary>
        /// Takes the tracks of the drawn module <paramref name="module"/> when its drawing is uploaded: a track with segments gives its
        /// length, entered or worked out, and whether it is a through track, and a track the station lacks is added. Nothing is taken from a drawing whose
        /// tracks are all as auto-draw made them: nobody has said which tracks they are. The station must be loaded with its tracks.
        /// </summary>
        public void TakeTracksFrom(DrawnModule module)
        {
            ArgumentNullException.ThrowIfNull(module);
            if (module.HasOnlyAutoDrawnTracks) return;
            foreach (var drawn in module.Tracks.OrderBy(t => t.DisplayOrder))
            {
                var designation = drawn.Designation?.Trim();
                if (designation.IsEmpty || designation.Length > MaxDesignationLength) continue;
                var track = station.StationTracks.FirstOrDefault(t => t.Designation.IsSameDesignation(designation));
                if (track is null)
                {
                    track = drawn.AsStationTrack(designation, station.NextDisplayOrder);
                    station.StationTracks.Add(track);
                }
                var hasSegments = module.HasSegments(drawn);
                if (drawn.Length > 0 && (hasSegments || drawn.IsLengthEntered)) track.MaxTrainLength = drawn.Length;
                if (hasSegments || drawn.IsStubEntered) track.IsThroughTrack = !drawn.IsStub;
                track.SpeedLimit ??= drawn.SpeedLimitOrNull;
            }
        }

        private short NextDisplayOrder => (short)(station.StationTracks.Select(t => (int)t.DisplayOrder).DefaultIfEmpty().Max() + 1);

        // What the drawing is the source of, once it has the location: its kind, exchange and turntable.
        private OperationLocation AsOperationLocation() =>
            station.IsIndustrialArea ? new IndustrialArea { Id = 1 } :
            new DrawnStation
            {
                Id = 1,
                IsManned = station.IsManned,
                HasTurntable = station.HasTurntable,
                HasPassengerExchange = station.HasPassengerTraffic(),
                HasCargoExchange = station.HasCargoCustomers,
            };
    }

    extension(DrawnModule module)
    {
        /// <summary>Takes away the list of tracks that auto-draw made, so the segments are assigned to no track.</summary>
        public void RemoveTracks()
        {
            module.Tracks = [];
            foreach (var element in module.Drawing.TrackElements) element.StationTrackId = null;
        }

        private bool HasOnlyAutoDrawnTracks => module.Drawing.AutoDraw is not null && module.Drawing.TrackElements.All(e => e.IsGenerated);

        private bool HasSegments(DrawnTrack track) => module.Drawing.TrackElements.Any(e => e.StationTrackId == track.Id && e is not BufferStop);

        // Also above the ids that segments refer to without a track, so none of them becomes assigned to an added track.
        private int NextTrackId => module.Tracks.Select(t => t.Id).Concat(module.Drawing.TrackElements.Select(e => e.StationTrackId ?? 0)).DefaultIfEmpty().Max() + 1;
    }

    extension(StationTrack track)
    {
        private void WriteTo(DrawnTrack drawn, bool hasSegments)
        {
            var direction = (StationTrackDirection)track.DirectionId;
            drawn.DisplayOrder = track.DisplayOrder;
            drawn.IsScheduled = direction != StationTrackDirection.NotScheduled;
            // By name: west is left, seen from the operation place.
            drawn.Direction = direction switch
            {
                StationTrackDirection.EastWest => TrackDirection.RightToLeft,
                StationTrackDirection.WestEast => TrackDirection.LeftToRight,
                StationTrackDirection.Bidirectional => TrackDirection.Both,
                _ => drawn.Direction,
            };
            drawn.IsMain = !track.IsSiding;
            drawn.IsLockable = track.IsLockable;
            drawn.PlatformLength = track.PlatformLength ?? 0;
            drawn.SpeedLimit = track.SpeedLimit;
            drawn.Usage = track.UsageNote ?? string.Empty;
            // The length Module Draw worked out, as it was uploaded, goes on following the drawing; any other is the user's.
            var isWorkedOut = hasSegments && !drawn.IsLengthEntered && Math.Abs(drawn.Length - track.MaxTrainLength) < LengthTolerance;
            if (track.MaxTrainLength > 0 && !isWorkedOut)
            {
                drawn.Length = track.MaxTrainLength;
                drawn.IsLengthEntered = true;
            }
            if (!hasSegments && !drawn.IsStubEntered) drawn.IsStub = !track.IsThroughTrack;
        }
    }

    extension(DrawnTrack drawn)
    {
        private short? SpeedLimitOrNull => drawn.SpeedLimit is > 0 and <= short.MaxValue ? (short)drawn.SpeedLimit.Value : null;

        private StationTrack AsStationTrack(string designation, short displayOrder) => new()
        {
            Designation = designation,
            DisplayOrder = displayOrder,
            DirectionId = (int)(!drawn.IsScheduled ? StationTrackDirection.NotScheduled : drawn.Direction switch
            {
                TrackDirection.RightToLeft => StationTrackDirection.EastWest,
                TrackDirection.LeftToRight => StationTrackDirection.WestEast,
                _ => StationTrackDirection.Bidirectional,
            }),
            IsSiding = !drawn.IsMain,
            IsThroughTrack = !drawn.IsStub,
            IsLockable = drawn.IsLockable,
            MaxTrainLength = Math.Max(0, drawn.Length),
            PlatformLength = drawn.PlatformLength > 0 ? drawn.PlatformLength : null,
            SpeedLimit = drawn.SpeedLimitOrNull,
            UsageNote = drawn.Usage?.Trim().OrNullIfEmpty is { } usage ? usage[..Math.Min(usage.Length, MaxUsageNoteLength)] : null,
        };
    }

    extension(string? designation)
    {
        private bool IsSameDesignation(string? other) => string.Equals(designation?.Trim(), other?.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
