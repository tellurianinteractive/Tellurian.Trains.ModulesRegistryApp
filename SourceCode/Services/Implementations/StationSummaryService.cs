using Microsoft.Extensions.Caching.Memory;
using ModulesRegistry.Resources;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// Stations, external stations, their freight customers and the cargo they send and receive, as plain summaries for other systems,
/// such as the MCP server.
/// </summary>
/// <remarks>
/// Every station is included, as any signed-in user sees them in the app's freight customer list and station information, whatever
/// the visibility of its modules (decided 2026-12-02). Never the module owners or other persons. Texts of the lookup tables
/// (directions, units, operating days, ready times) are in the asked language.
/// </remarks>
public sealed class StationSummaryService(IDbContextFactory<ModulesDbContext> factory, IMemoryCache cache, CargoSummaryService cargoSummaries)
{
    private readonly IDbContextFactory<ModulesDbContext> Factory = factory;
    private readonly IMemoryCache Cache = cache;

    /// <summary>
    /// The freight customers, at stations and when <paramref name="includeExternal"/> at external stations, that send
    /// (<paramref name="sending"/> true) or receive (false) the cargo type <paramref name="cargoTypeId"/>, or the cargo types found with
    /// <paramref name="cargoQuery"/> and <paramref name="nhmCodes"/> (as <see cref="CargoSummaryService.CargoTypesAsync"/>), in
    /// <paramref name="country"/> (a two-letter code), and that existed in <paramref name="year"/>, when given. Each customer has the
    /// cargo that matched. At most <paramref name="limit"/> customers, with the total number found.
    /// </summary>
    public async Task<FreightCustomerSearchResult> FindCargoCustomersAsync(
        int? cargoTypeId = null, string? cargoQuery = null, string? nhmCodes = null, bool? sending = null, string? country = null,
        int? year = null, bool includeExternal = true, string? language = null, int limit = 50)
    {
        var culture = language.FullySupportedOrDefaultCulture();
        IReadOnlyList<int>? cargoIds = cargoTypeId is int id ? [id]
            : cargoQuery.HasValue || nhmCodes.HasValue ? [.. (await cargoSummaries.CargoTypesAsync(cargoQuery, nhmCodes, null, language, int.MaxValue).ConfigureAwait(false)).CargoTypes.Select(c => c.Id)]
            : null;
        if (cargoIds is { Count: 0 }) return new(0, []);
        var isoCode = country?.Trim().ToLowerInvariant().OrNullIfEmpty;

        using var dbContext = Factory.CreateDbContext();
        var flows = StationFlows(dbContext.StationCustomerCargos.AsNoTracking()
            .Where(c => cargoIds == null || cargoIds.Contains(c.CargoId))
            .Where(c => sending == null || c.Direction.IsSupply == sending)
            .Where(c => isoCode == null || c.StationCustomer.Station.Region.Country.IsoCode.ToLower() == isoCode));
        var rows = await flows.ToListAsync().ConfigureAwait(false);
        if (includeExternal)
        {
            var externalFlows = ExternalFlows(dbContext.ExternalStationCustomerCargos.AsNoTracking()
                .Where(c => cargoIds == null || cargoIds.Contains(c.CargoId))
                .Where(c => sending == null || c.Direction.IsSupply == sending)
                .Where(c => isoCode == null || c.ExternalStationCustomer.ExternalStation.Region.Country.IsoCode.ToLower() == isoCode));
            rows.AddRange(await externalFlows.ToListAsync().ConfigureAwait(false));
        }
        var lookups = await LookupsAsync().ConfigureAwait(false);
        var customers = rows
            .Where(r => year is null || IsInPeriod(year.Value, r.Customer.OpenedYear, r.Customer.ClosedYear) && IsInPeriod(year.Value, r.FromYear, r.UptoYear))
            .GroupBy(r => r.Customer)
            .Select(g => Customer(g.Key, g, lookups, culture))
            .OrderBy(c => c.Country is null).ThenBy(c => c.Country, StringComparer.Ordinal).ThenBy(c => c.Station.Name, StringComparer.Create(culture, true)).ThenBy(c => c.Name, StringComparer.Create(culture, true))
            .ToList();
        return new(customers.Count, [.. customers.Take(Math.Max(0, limit))]);
    }

    /// <summary>
    /// The stations whose name or signature contains <paramref name="query"/>, in <paramref name="country"/> (a two-letter code), in a
    /// region whose name contains <paramref name="region"/>, with a primary module in <paramref name="scale"/>, and with the given
    /// features, when given. Ordered by country and name; at most <paramref name="limit"/>, with the total number found.
    /// </summary>
    public async Task<StationSearchResult> SearchStationsAsync(
        string? query = null, string? country = null, string? region = null, string? scale = null, StationFeatureFilter? features = null, int limit = 50)
    {
        features ??= new();
        using var dbContext = Factory.CreateDbContext();
        var stations = await dbContext.Stations.AsNoTracking()
            .Select(s => new
            {
                s.Id,
                s.FullName,
                s.Signature,
                Region = s.Region.LocalName,
                RegionEnglish = s.Region.EnglishName,
                Country = s.Region.Country.IsoCode,
                Scale = s.PrimaryModule.Scale.ShortName,
                Standard = s.PrimaryModule.Standard.ShortName,
                s.IsShadow,
                s.IsTerminus,
                s.IsJunction,
                s.IsHarbour,
                s.IsIndustrialArea,
                s.HasTurntable,
                Tracks = s.StationTracks.Count,
                Customers = s.StationCustomers.Count,
            })
            .ToListAsync().ConfigureAwait(false);
        var found = stations
            .Where(s => query.IsEmpty || Contains(s.FullName, query) || Contains(s.Signature, query))
            .Where(s => country.IsEmpty || country.Trim().Equals(s.Country, StringComparison.OrdinalIgnoreCase))
            .Where(s => region.IsEmpty || Contains(s.Region, region) || Contains(s.RegionEnglish, region))
            .Where(s => scale.IsEmpty || scale.Trim().Equals(s.Scale, StringComparison.OrdinalIgnoreCase))
            .Where(s => features.IsShadow is null || s.IsShadow == features.IsShadow)
            .Where(s => features.IsTerminus is null || s.IsTerminus == features.IsTerminus)
            .Where(s => features.IsJunction is null || s.IsJunction == features.IsJunction)
            .Where(s => features.IsHarbour is null || s.IsHarbour == features.IsHarbour)
            .Where(s => features.IsIndustrialArea is null || s.IsIndustrialArea == features.IsIndustrialArea)
            .Where(s => features.HasTurntable is null || s.HasTurntable == features.HasTurntable)
            .Where(s => features.HasCargoCustomers is null || s.Customers > 0 == features.HasCargoCustomers)
            .OrderBy(s => s.Country is null).ThenBy(s => s.Country, StringComparer.OrdinalIgnoreCase).ThenBy(s => s.FullName, StringComparer.CurrentCultureIgnoreCase)
            .Select(s => new StationSummary(
                s.Id, s.FullName, s.Signature, s.Region, s.Country?.ToUpperInvariant(), s.Scale, s.Standard,
                s.IsShadow, s.IsTerminus, s.IsJunction, s.IsHarbour, s.IsIndustrialArea, s.HasTurntable, s.Tracks, s.Customers))
            .ToList();
        return new(found.Count, [.. found.Take(Math.Max(0, limit))]);
    }

    /// <summary>A station with its tracks, freight customers and their cargo, and its operating instructions; null when there is none.</summary>
    public async Task<StationDetails?> FindStationAsync(int stationId, string? language = null)
    {
        var culture = language.FullySupportedOrDefaultCulture();
        using var dbContext = Factory.CreateDbContext();
        var station = await dbContext.Stations.AsNoTracking()
            .Where(s => s.Id == stationId)
            .Select(s => new
            {
                s.Id,
                s.FullName,
                s.Signature,
                Region = s.Region.LocalName,
                Country = s.Region.Country.IsoCode,
                Scale = s.PrimaryModule.Scale.ShortName,
                Standard = s.PrimaryModule.Standard.ShortName,
                s.IsManned,
                s.IsShadow,
                s.IsTerminus,
                s.IsJunction,
                s.IsHarbour,
                s.IsIndustrialArea,
                s.HasTurntable,
                s.OperationInstructionsMarkdown,
                HasPdfInstruction = s.PdfInstructionId != null,
            })
            .SingleOrDefaultAsync().ConfigureAwait(false);
        if (station is null) return null;
        var tracks = await dbContext.StationTracks.AsNoTracking()
            .Where(t => t.StationId == stationId)
            .OrderBy(t => t.DisplayOrder)
            .ToListAsync().ConfigureAwait(false);
        var customers = await dbContext.StationCustomers.AsNoTracking()
            .Where(sc => sc.StationId == stationId)
            .Select(sc => new CustomerRow(false, sc.Id, sc.CustomerName, sc.OpenedYear, sc.ClosedYear, sc.TrackOrArea, sc.StationId, sc.Station.FullName, sc.Station.Signature, sc.Station.Region.LocalName, sc.Station.Region.Country.IsoCode))
            .ToListAsync().ConfigureAwait(false);
        var flows = await StationFlows(dbContext.StationCustomerCargos.AsNoTracking().Where(c => c.StationCustomer.StationId == stationId)).ToListAsync().ConfigureAwait(false);
        var lookups = await LookupsAsync().ConfigureAwait(false);
        return new(
            station.Id, station.FullName, station.Signature, station.Region, station.Country?.ToUpperInvariant(), station.Scale, station.Standard,
            station.IsManned, station.IsShadow, station.IsTerminus, station.IsJunction, station.IsHarbour, station.IsIndustrialArea, station.HasTurntable,
            [.. tracks.Select(t => Track(t, culture))],
            Customers(customers, flows, lookups, culture),
            station.OperationInstructionsMarkdown.OrNullIfEmpty,
            station.HasPdfInstruction);
    }

    /// <summary>
    /// The external stations (real stations outside the layout that cargo comes from and goes to) whose name, signature or international
    /// name contains <paramref name="query"/>, in <paramref name="country"/>, in a region whose name contains <paramref name="region"/>,
    /// and open in <paramref name="year"/>, when given. Ordered by country and name; at most <paramref name="limit"/>, with the total.
    /// </summary>
    public async Task<ExternalStationSearchResult> SearchExternalStationsAsync(string? query = null, string? country = null, string? region = null, int? year = null, int limit = 50)
    {
        using var dbContext = Factory.CreateDbContext();
        var stations = await dbContext.ExternalStations.AsNoTracking()
            .Select(s => new
            {
                s.Id,
                s.FullName,
                s.Signature,
                s.InternationalName,
                Region = s.Region.LocalName,
                RegionEnglish = s.Region.EnglishName,
                Country = s.Region.Country.IsoCode,
                s.OpenedYear,
                s.ClosedYear,
                Customers = s.ExternalStationCustomers.Count,
            })
            .ToListAsync().ConfigureAwait(false);
        var found = stations
            .Where(s => query.IsEmpty || Contains(s.FullName, query) || Contains(s.Signature, query) || Contains(s.InternationalName, query))
            .Where(s => country.IsEmpty || country.Trim().Equals(s.Country, StringComparison.OrdinalIgnoreCase))
            .Where(s => region.IsEmpty || Contains(s.Region, region) || Contains(s.RegionEnglish, region))
            .Where(s => year is null || IsInPeriod(year.Value, s.OpenedYear, s.ClosedYear))
            .OrderBy(s => s.Country is null).ThenBy(s => s.Country, StringComparer.OrdinalIgnoreCase).ThenBy(s => s.FullName, StringComparer.CurrentCultureIgnoreCase)
            .Select(s => new ExternalStationSummary(s.Id, s.FullName, s.Signature, s.InternationalName.OrNullIfEmpty, s.Region, s.Country?.ToUpperInvariant(), s.OpenedYear, s.ClosedYear, s.Customers))
            .ToList();
        return new(found.Count, [.. found.Take(Math.Max(0, limit))]);
    }

    /// <summary>An external station with its note, freight customers and their cargo; null when there is none.</summary>
    public async Task<ExternalStationDetails?> FindExternalStationAsync(int externalStationId, string? language = null)
    {
        var culture = language.FullySupportedOrDefaultCulture();
        using var dbContext = Factory.CreateDbContext();
        var station = await dbContext.ExternalStations.AsNoTracking()
            .Where(s => s.Id == externalStationId)
            .Select(s => new { s.Id, s.FullName, s.Signature, s.InternationalName, Region = s.Region.LocalName, Country = s.Region.Country.IsoCode, s.OpenedYear, s.ClosedYear, s.Note })
            .SingleOrDefaultAsync().ConfigureAwait(false);
        if (station is null) return null;
        var customers = await dbContext.ExternalStationCustomers.AsNoTracking()
            .Where(c => c.ExternalStationId == externalStationId)
            .Select(c => new CustomerRow(true, c.Id, c.CustomerName, c.OpenedYear, c.ClosedYear, null, c.ExternalStationId, c.ExternalStation.FullName, c.ExternalStation.Signature, c.ExternalStation.Region.LocalName, c.ExternalStation.Region.Country.IsoCode))
            .ToListAsync().ConfigureAwait(false);
        var flows = await ExternalFlows(dbContext.ExternalStationCustomerCargos.AsNoTracking().Where(c => c.ExternalStationCustomer.ExternalStationId == externalStationId)).ToListAsync().ConfigureAwait(false);
        var lookups = await LookupsAsync().ConfigureAwait(false);
        return new(
            station.Id, station.FullName, station.Signature, station.InternationalName.OrNullIfEmpty, station.Region, station.Country?.ToUpperInvariant(),
            station.OpenedYear, station.ClosedYear, station.Note.OrNullIfEmpty, Customers(customers, flows, lookups, culture));
    }

    #region Rows and mapping

    private sealed record CustomerRow(bool IsExternal, int Id, string Name, short? OpenedYear, short? ClosedYear, string? TrackOrArea, int StationId, string StationName, string? Signature, string? Region, string? Country);

    private sealed record FlowRow(
        CustomerRow Customer, int CargoId, int DirectionId, int Quantity, int QuantityUnitId, int PackageUnitId, int OperatingDayId, int? ReadyTimeId,
        string? SpecificWagonClass, string? SpecialCargoName, int? MaxTrainsetLength, string? TrackOrArea, short? FromYear, short? UptoYear);

    private sealed record Lookups(
        IReadOnlyDictionary<int, Cargo> Cargos, IReadOnlyDictionary<int, CargoDirection> Directions, IReadOnlyDictionary<int, CargoQuantityUnit> Units,
        IReadOnlyDictionary<int, CargoPackagingUnit> PackageUnits, IReadOnlyDictionary<int, CargoReadyTime> ReadyTimes, IReadOnlyDictionary<int, OperatingDay> Days);

    private static IQueryable<FlowRow> StationFlows(IQueryable<StationCustomerCargo> cargos) => cargos.Select(c => new FlowRow(
        new CustomerRow(false, c.StationCustomerId, c.StationCustomer.CustomerName, c.StationCustomer.OpenedYear, c.StationCustomer.ClosedYear, c.StationCustomer.TrackOrArea,
            c.StationCustomer.StationId, c.StationCustomer.Station.FullName, c.StationCustomer.Station.Signature, c.StationCustomer.Station.Region.LocalName, c.StationCustomer.Station.Region.Country.IsoCode),
        c.CargoId, c.DirectionId, c.Quantity, c.QuantityUnitId, c.PackageUnitId, c.OperatingDayId, c.ReadyTimeId,
        c.SpecificWagonClass, c.SpecialCargoName, c.MaxTrainsetLength, c.TrackOrArea, c.FromYear, c.UptoYear));

    private static IQueryable<FlowRow> ExternalFlows(IQueryable<ExternalStationCustomerCargo> cargos) => cargos.Select(c => new FlowRow(
        new CustomerRow(true, c.ExternalStationCustomerId, c.ExternalStationCustomer.CustomerName, c.ExternalStationCustomer.OpenedYear, c.ExternalStationCustomer.ClosedYear, null,
            c.ExternalStationCustomer.ExternalStationId, c.ExternalStationCustomer.ExternalStation.FullName, c.ExternalStationCustomer.ExternalStation.Signature,
            c.ExternalStationCustomer.ExternalStation.Region.LocalName, c.ExternalStationCustomer.ExternalStation.Region.Country.IsoCode),
        c.CargoId, c.DirectionId, c.Quantity, c.QuantityUnitId, c.PackageUnitId, c.OperatingDayId, null,
        c.SpecificWagonClass, c.SpecialCargoName, null, null, c.FromYear, c.UptoYear));

    private async Task<Lookups> LookupsAsync() => new(
        (await Cache.GetReferenceDataAsync(ReferenceDataCache.Cargos, Factory, db => db.Cargos).ConfigureAwait(false)).ToDictionary(c => c.Id),
        (await Cache.GetReferenceDataAsync(ReferenceDataCache.CargoDirections, Factory, db => db.CargoDirections).ConfigureAwait(false)).ToDictionary(d => d.Id),
        (await Cache.GetReferenceDataAsync(ReferenceDataCache.CargoUnits, Factory, db => db.CargoUnits).ConfigureAwait(false)).ToDictionary(u => u.Id),
        (await Cache.GetReferenceDataAsync(ReferenceDataCache.CargoPackagingUnits, Factory, db => db.CargoPackagingUnits).ConfigureAwait(false)).ToDictionary(u => u.Id),
        (await Cache.GetReferenceDataAsync(ReferenceDataCache.CargoReadyTimes, Factory, db => db.CargoReadyTimes).ConfigureAwait(false)).ToDictionary(r => r.Id),
        (await Cache.GetReferenceDataAsync(ReferenceDataCache.OperatingDays, Factory, db => db.OperatingDays).ConfigureAwait(false)).ToDictionary(d => d.Id));

    // Customers without cargo are included; each customer's cargo is what the flows have of it.
    private static IReadOnlyList<FreightCustomerSummary> Customers(IEnumerable<CustomerRow> customers, IEnumerable<FlowRow> flows, Lookups lookups, CultureInfo culture)
    {
        var flowsByCustomer = flows.ToLookup(f => f.Customer.Id);
        return [.. customers
            .Select(c => Customer(c, flowsByCustomer[c.Id], lookups, culture))
            .OrderBy(c => c.Name, StringComparer.Create(culture, true))];
    }

    private static FreightCustomerSummary Customer(CustomerRow customer, IEnumerable<FlowRow> flows, Lookups lookups, CultureInfo culture) => new(
        customer.Id,
        customer.Name,
        new(customer.StationId, customer.StationName, customer.Signature, customer.IsExternal),
        customer.Region,
        customer.Country?.ToUpperInvariant(),
        customer.OpenedYear,
        customer.ClosedYear,
        customer.TrackOrArea.OrNullIfEmpty,
        [.. flows.Select(f => Flow(f, lookups, culture)).OrderByDescending(f => f.IsSending).ThenBy(f => f.CargoType, StringComparer.Create(culture, true))]);

    private static CargoFlow Flow(FlowRow flow, Lookups lookups, CultureInfo culture)
    {
        var cargo = lookups.Cargos.GetValueOrDefault(flow.CargoId);
        var direction = lookups.Directions.GetValueOrDefault(flow.DirectionId);
        var unit = lookups.Units.GetValueOrDefault(flow.QuantityUnitId);
        var package = lookups.PackageUnits.GetValueOrDefault(flow.PackageUnitId);
        var readyTime = flow.ReadyTimeId is int readyTimeId ? lookups.ReadyTimes.GetValueOrDefault(readyTimeId) : null;
        var day = lookups.Days.GetValueOrDefault(flow.OperatingDayId);
        return new(
            flow.CargoId,
            cargo?.LocalizedName(culture).Value ?? string.Empty,
            cargo is null || cargo.NhmCode == 0 ? null : cargo.NhmCodeOrEmpty(),
            flow.SpecialCargoName.OrNullIfEmpty,
            Text(direction?.FullName, culture) ?? string.Empty,
            direction?.IsSupply ?? false,
            flow.Quantity,
            Text(flow.Quantity == 1 ? unit?.SingularResourceCode : unit?.PluralResourceCode, culture),
            package is null || package.Id == 0 ? null : Text(package.PluralResourceCode, culture),
            day is null ? null : day.Flag.OperationDays(culture).FullName,
            readyTime is null || readyTime.Id == 0 ? null : Text(readyTime.FullName, culture),
            flow.SpecificWagonClass.OrNullIfEmpty ?? cargo?.DefaultClasses.OrNullIfEmpty,
            flow.MaxTrainsetLength,
            flow.TrackOrArea.OrNullIfEmpty,
            flow.FromYear,
            flow.UptoYear);
    }

    private static StationTrackSummary Track(StationTrack track, CultureInfo culture) => new(
        track.Designation,
        track.DirectionId != (int)StationTrackDirection.NotScheduled,
        Text(((StationTrackDirection)track.DirectionId).ToString(), culture),
        track.MaxTrainLength > 0 ? track.MaxTrainLength : (double?)null,
        track.PlatformLength > 0 ? track.PlatformLength : null,
        track.SpeedLimit > 0 ? track.SpeedLimit : null,
        track.IsSiding,
        track.IsThroughTrack,
        track.UsageNote.OrNullIfEmpty);

    // The text of a resource key in the language; the key itself when it has none.
    private static string? Text(string? key, CultureInfo culture) => key.IsEmpty ? null : AppTexts.Find(key, culture) ?? key;

    // Whether the year is in the period: both years included, a missing year is no limit.
    private static bool IsInPeriod(int year, short? from, short? upto) => (from is null || from <= year) && (upto is null || upto >= year);

    private static bool Contains(string? text, string value) => text?.Contains(value.Trim(), StringComparison.OrdinalIgnoreCase) == true;

    #endregion
}

/// <summary>Features a station must have (true) or not have (false); null for no matter.</summary>
public sealed record StationFeatureFilter(
    bool? IsShadow = null, bool? IsTerminus = null, bool? IsJunction = null, bool? IsHarbour = null, bool? IsIndustrialArea = null,
    bool? HasTurntable = null, bool? HasCargoCustomers = null);

/// <summary>A station on the layout or an external station, as a freight customer's station.</summary>
public sealed record StationReference(int Id, string Name, string? Signature, bool IsExternal);

/// <summary>
/// A freight customer at a station or external station, with the region and country of the station, the years it existed (none for no
/// limit), its track or area at the station, and the cargo it sends and receives.
/// </summary>
public sealed record FreightCustomerSummary(
    int Id, string Name, StationReference Station, string? Region, string? Country, short? OpenedYear, short? ClosedYear, string? TrackOrArea,
    IReadOnlyList<CargoFlow> Cargo);

/// <summary>
/// Cargo that a customer sends (<see cref="IsSending"/>) or receives: the cargo type, its NHM code, a special name, the quantity and its
/// unit, the packaging, the days and the time of day it is ready, the wagon class, the longest trainset in metres, the track or area,
/// and the years (none for no limit).
/// </summary>
public sealed record CargoFlow(
    int CargoTypeId, string CargoType, string? NhmCode, string? SpecialCargoName, string Direction, bool IsSending, int Quantity, string? QuantityUnit,
    string? Packaging, string? OperatingDays, string? ReadyTime, string? WagonClass, int? MaxTrainsetLength, string? TrackOrArea, short? FromYear, short? UptoYear);

/// <summary>The freight customers found, at most as many as asked for, and how many were found in all.</summary>
public sealed record FreightCustomerSearchResult(int Total, IReadOnlyList<FreightCustomerSummary> Customers);

/// <summary>A station: region and country, the scale and standard of its primary module, its features, and its number of tracks and freight customers.</summary>
public sealed record StationSummary(
    int Id, string Name, string? Signature, string? Region, string? Country, string? Scale, string? Standard,
    bool IsShadow, bool IsTerminus, bool IsJunction, bool IsHarbour, bool IsIndustrialArea, bool HasTurntable, int Tracks, int FreightCustomers);

/// <summary>The stations found, at most as many as asked for, and how many were found in all.</summary>
public sealed record StationSearchResult(int Total, IReadOnlyList<StationSummary> Stations);

/// <summary>A station track: whether it is in the timetable, its direction, longest train and platform in metres, speed limit in km/h, and use.</summary>
public sealed record StationTrackSummary(
    string Designation, bool IsScheduled, string? Direction, double? MaxTrainLength, double? PlatformLength, short? SpeedLimit, bool IsSiding, bool IsThroughTrack, string? UsageNote);

/// <summary>A station with its tracks, freight customers and operating instructions (Markdown), and whether it has instructions as a PDF.</summary>
public sealed record StationDetails(
    int Id, string Name, string? Signature, string? Region, string? Country, string? Scale, string? Standard,
    bool IsManned, bool IsShadow, bool IsTerminus, bool IsJunction, bool IsHarbour, bool IsIndustrialArea, bool HasTurntable,
    IReadOnlyList<StationTrackSummary> Tracks, IReadOnlyList<FreightCustomerSummary> FreightCustomers, string? OperationInstructions, bool HasPdfInstruction);

/// <summary>An external station: a real station outside the layout, with its region, country, years open (none for no limit) and number of freight customers.</summary>
public sealed record ExternalStationSummary(
    int Id, string Name, string? Signature, string? InternationalName, string? Region, string? Country, short? OpenedYear, short? ClosedYear, int FreightCustomers);

/// <summary>The external stations found, at most as many as asked for, and how many were found in all.</summary>
public sealed record ExternalStationSearchResult(int Total, IReadOnlyList<ExternalStationSummary> ExternalStations);

/// <summary>An external station with its note and freight customers.</summary>
public sealed record ExternalStationDetails(
    int Id, string Name, string? Signature, string? InternationalName, string? Region, string? Country, short? OpenedYear, short? ClosedYear, string? Note,
    IReadOnlyList<FreightCustomerSummary> FreightCustomers);