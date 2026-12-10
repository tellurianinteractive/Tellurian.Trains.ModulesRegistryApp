using Microsoft.Extensions.Caching.Memory;
using ModulesRegistry.Data;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// Stations, external stations, freight customers and their cargo for other systems (the MCP server): finding customers by cargo,
/// direction, country and year, searching stations by features, and every station shown whatever its modules' visibility.
/// </summary>
[TestClass]
public sealed class StationSummaryTests
{
    private const int Sweden = 1, Germany = 2;
    private const int Vaster = 1, Hessen = 2;
    private const int Ytterby = 1, Kungalv = 2, Fulda = 3, Shadow = 4;
    private const int Sawmill = 1, CoalMerchant = 2, Harbour = 3;
    private const int Hamburg = 1, Goteborg = 2;
    private const int Coal = 1, Timber = 2, SawnWood = 3;
    private const int Receive = 1, Send = 2, Wagons = 4, Daily = 8;
    private SqliteDbContextFactory _factory = null!;
    private MemoryCache _cache = null!;

    private StationSummaryService Service => new(_factory, _cache, new CargoSummaryService(_factory, _cache));

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        _cache = new MemoryCache(new MemoryCacheOptions());
        await _factory.SeedAsync(
            new Country { Id = Sweden, EnglishName = "Sweden", IsoCode = "se", DomainSuffix = "se", Languages = "sv" },
            new Country { Id = Germany, EnglishName = "Germany", IsoCode = "de", DomainSuffix = "de", Languages = "de" });
        await _factory.SeedAsync(
            new Region { Id = Vaster, CountryId = Sweden, LocalName = "Väster", EnglishName = "West", ForeColor = "#FFFFFF", BackColor = "#009933" },
            new Region { Id = Hessen, CountryId = Germany, LocalName = "Hessen", EnglishName = "Hesse", ForeColor = "#000000", BackColor = "#FFFFE0" });
        await _factory.SeedAsync(new Scale { Id = 1, ShortName = "H0", Denominator = 87 }, new Scale { Id = 2, ShortName = "N", Denominator = 160 });
        await _factory.SeedAsync(
            new ModuleStandard { Id = 1, ShortName = "FREMO/H0-RE", ScaleId = 1, TrackSystem = "Track", PreferredTheme = "Europe" },
            new ModuleStandard { Id = 2, ShortName = "FREMO/N-RE", ScaleId = 2, TrackSystem = "Track", PreferredTheme = "Europe" });
        await _factory.SeedAsync(
            // The modules are visible only to group members and to their owners; their stations are shown anyway.
            Module(Ytterby, scaleId: 1, ObjectVisibility.GroupMembers),
            Module(Kungalv, scaleId: 2, ObjectVisibility.Private),
            Module(Fulda, scaleId: 1, ObjectVisibility.Public));
        await _factory.SeedAsync(
            new Station { Id = Ytterby, FullName = "Ytterby", Signature = "Yb", RegionId = Vaster, PrimaryModuleId = Ytterby, IsHarbour = true, OperationInstructionsMarkdown = "# Shunting\nAsk the dispatcher." },
            new Station { Id = Kungalv, FullName = "Kungälv", Signature = "Kä", RegionId = Vaster, PrimaryModuleId = Kungalv, IsJunction = true, HasTurntable = true },
            new Station { Id = Fulda, FullName = "Fulda", Signature = "FFU", RegionId = Hessen, PrimaryModuleId = Fulda, IsTerminus = true },
            new Station { Id = Shadow, FullName = "Fiddle yard", Signature = "Fy", IsShadow = true });
        await _factory.SeedAsync(
            new StationTrack { Id = 1, StationId = Ytterby, Designation = "1", DisplayOrder = 1, DirectionId = (int)StationTrackDirection.Bidirectional, MaxTrainLength = 3.5, PlatformLength = 2.0, IsThroughTrack = true },
            new StationTrack { Id = 2, StationId = Ytterby, Designation = "2", DisplayOrder = 2, DirectionId = (int)StationTrackDirection.NotScheduled, MaxTrainLength = 1.2, IsSiding = true, UsageNote = "Loading" });
        await _factory.SeedAsync(
            new CargoDirection { Id = Receive, FullName = "Receive", ShortName = "In" },
            new CargoDirection { Id = Send, FullName = "Send", ShortName = "Out", IsSupply = true });
        await _factory.SeedAsync(new CargoQuantityUnit { Id = Wagons, FullName = "Wagons", Designation = "", SingularResourceCode = "Wagon", PluralResourceCode = "Wagons" });
        await _factory.SeedAsync(
            new CargoPackagingUnit { Id = 0, SingularResourceCode = "NotApplicable", PluralResourceCode = "NotApplicable" },
            new CargoPackagingUnit { Id = 5, SingularResourceCode = "Pallet", PluralResourceCode = "Pallets", PrepositionResourceCode = "On" });
        await _factory.SeedAsync(
            new CargoReadyTime { Id = 0, FullName = "NotApplicable", ShortName = "n/a" },
            new CargoReadyTime { Id = 1, FullName = "In the evening", ShortName = "Evening" });
        await _factory.SeedAsync(new OperatingDay { Id = Daily, Flag = 0x7F, FullName = "Daily", ShortName = "Daily", DisplayOrder = 1 });
        await _factory.SeedAsync(
            new Cargo { Id = Coal, NhmCode = 27010000, EN = "Coal", SV = "Kol", DE = "Kohle" },
            new Cargo { Id = Timber, NhmCode = 44030000, EN = "Timber", SV = "Timmer", DE = "Rundholz", DefaultClasses = "K" },
            new Cargo { Id = SawnWood, NhmCode = 44070000, EN = "Sawn wood", SV = "Sågat virke", DE = "Schnittholz" });
        await _factory.SeedAsync(
            new StationCustomer { Id = Sawmill, StationId = Ytterby, CustomerName = "Ytterby sågverk", TrackOrArea = "Sawmill", OpenedYear = 1950 },
            new StationCustomer { Id = CoalMerchant, StationId = Kungalv, CustomerName = "Kungälv kolhandel", ClosedYear = 1970 },
            new StationCustomer { Id = Harbour, StationId = Ytterby, CustomerName = "Ytterby hamn" });
        await _factory.SeedAsync(
            Flow(1, Sawmill, Timber, Receive, quantity: 2, readyTimeId: 1),
            Flow(2, Sawmill, SawnWood, Send, quantity: 1, packageUnitId: 5, wagonClass: "Hbis", fromYear: 1960),
            Flow(3, CoalMerchant, Coal, Receive, quantity: 3));
        await _factory.SeedAsync(
            new ExternalStation { Id = Hamburg, RegionId = Hessen, FullName = "Hamburg Süd", Signature = "AHS", InternationalName = "Hamburg South", OpenedYear = 1900, Note = "Port railway" },
            new ExternalStation { Id = Goteborg, RegionId = Vaster, FullName = "Göteborg", Signature = "G", ClosedYear = 1990 });
        await _factory.SeedAsync(
            new ExternalStationCustomer { Id = 1, ExternalStationId = Hamburg, CustomerName = "Holzhandel" },
            new ExternalStationCustomer { Id = 2, ExternalStationId = Goteborg, CustomerName = "Kolimport" });
        await _factory.SeedAsync(
            new ExternalStationCustomerCargo { Id = 1, ExternalStationCustomerId = 1, CargoId = Timber, DirectionId = Send, Quantity = 4, QuantityUnitId = Wagons, PackageUnitId = 0, OperatingDayId = Daily },
            new ExternalStationCustomerCargo { Id = 2, ExternalStationCustomerId = 2, CargoId = Coal, DirectionId = Send, Quantity = 2, QuantityUnitId = Wagons, PackageUnitId = 0, OperatingDayId = Daily });
    }

    [TestCleanup]
    public void Cleanup()
    {
        _cache.Dispose();
        _factory.Dispose();
    }

    [TestMethod]
    public async Task CustomersOfACargoTypeAreAtStationsAndExternalStations()
    {
        var actual = await Service.FindCargoCustomersAsync(cargoTypeId: Timber);

        Assert.AreEqual(2, actual.Total);
        Assert.AreEqual("Holzhandel", actual.Customers[0].Name);
        Assert.AreEqual(new StationReference(Hamburg, "Hamburg Süd", "AHS", true), actual.Customers[0].Station);
        Assert.AreEqual("DE", actual.Customers[0].Country);
        Assert.AreEqual("Ytterby sågverk", actual.Customers[1].Name);
        Assert.AreEqual(new StationReference(Ytterby, "Ytterby", "Yb", false), actual.Customers[1].Station);
        Assert.AreEqual("Väster", actual.Customers[1].Region);
    }

    [TestMethod]
    public async Task CustomerHasOnlyTheMatchingCargo()
    {
        var actual = await Service.FindCargoCustomersAsync(cargoTypeId: Timber, includeExternal: false);

        var flow = actual.Customers.Single().Cargo.Single();
        Assert.AreEqual("Timber", flow.CargoType);
        Assert.AreEqual("4403 0000", flow.NhmCode);
        Assert.IsFalse(flow.IsSending);
        Assert.AreEqual(2, flow.Quantity);
        Assert.IsNotNull(flow.QuantityUnit);
        Assert.IsNull(flow.Packaging);
        Assert.IsNotNull(flow.OperatingDays);
        Assert.IsNotNull(flow.ReadyTime);
        Assert.AreEqual("K", flow.WagonClass, "The cargo type's default wagon class when the customer has none.");
    }

    [TestMethod]
    [DataRow("sends", (string[])["Holzhandel"])]
    [DataRow("receives", (string[])["Ytterby sågverk"])]
    public async Task DirectionLimitsTheCustomers(string direction, string[] expected)
    {
        var actual = await Service.FindCargoCustomersAsync(cargoTypeId: Timber, sending: direction == "sends");

        CollectionAssert.AreEqual(expected, actual.Customers.Select(c => c.Name).ToArray());
    }

    [TestMethod]
    public async Task CountryLimitsTheCustomersOrderedByStation()
    {
        var actual = await Service.FindCargoCustomersAsync(cargoTypeId: Coal, country: "SE");

        CollectionAssert.AreEqual((string[])["Kolimport", "Kungälv kolhandel"], actual.Customers.Select(c => c.Name).ToArray());
    }

    [TestMethod]
    public async Task YearLeavesOutClosedCustomersAndCargo()
    {
        Assert.AreEqual("Kolimport", (await Service.FindCargoCustomersAsync(cargoTypeId: Coal, year: 1975)).Customers.Single().Name);
        Assert.AreEqual(0, (await Service.FindCargoCustomersAsync(cargoTypeId: SawnWood, year: 1955)).Total);
    }

    [TestMethod]
    public async Task CargoIsFoundByWordsAndNhmCodes()
    {
        Assert.AreEqual("Ytterby sågverk", (await Service.FindCargoCustomersAsync(cargoQuery: "schnittholz")).Customers.Single().Name);
        Assert.AreEqual(2, (await Service.FindCargoCustomersAsync(nhmCodes: "44")).Total);
        Assert.AreEqual(0, (await Service.FindCargoCustomersAsync(cargoQuery: "bananas")).Total);
    }

    [TestMethod]
    public async Task WithoutCargoAllCustomersWithCargoAreFound()
    {
        var actual = await Service.FindCargoCustomersAsync(limit: 1);

        Assert.AreEqual(4, actual.Total);
        Assert.HasCount(1, actual.Customers);
    }

    [TestMethod]
    public async Task StationsAreOrderedByCountryAndNameWithoutRegionLast()
    {
        var actual = await Service.SearchStationsAsync();

        CollectionAssert.AreEqual((string[])["Fulda", "Kungälv", "Ytterby", "Fiddle yard"], actual.Stations.Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public async Task StationSummaryHasModuleScaleAndCounts()
    {
        var actual = (await Service.SearchStationsAsync()).Stations.Single(s => s.Id == Ytterby);

        Assert.AreEqual(new StationSummary(Ytterby, "Ytterby", "Yb", "Väster", "SE", "H0", "FREMO/H0-RE", false, false, false, true, false, false, 2, 2), actual);
    }

    [TestMethod]
    [DataRow("yb", null, null, null, (string[])["Ytterby"])]
    [DataRow(null, "se", null, null, (string[])["Kungälv", "Ytterby"])]
    [DataRow(null, null, "west", null, (string[])["Kungälv", "Ytterby"])]
    [DataRow(null, null, null, "n", (string[])["Kungälv"])]
    public async Task StationsAreFound(string? query, string? country, string? region, string? scale, string[] expected)
    {
        var actual = await Service.SearchStationsAsync(query, country, region, scale);

        CollectionAssert.AreEqual(expected, actual.Stations.Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public async Task StationsAreFoundByFeatures()
    {
        Assert.AreEqual("Ytterby", (await Service.SearchStationsAsync(features: new(IsHarbour: true))).Stations.Single().Name);
        Assert.AreEqual("Kungälv", (await Service.SearchStationsAsync(features: new(HasTurntable: true, IsJunction: true))).Stations.Single().Name);
        Assert.AreEqual("Fiddle yard", (await Service.SearchStationsAsync(features: new(IsShadow: true))).Stations.Single().Name);
        CollectionAssert.AreEqual((string[])["Fulda", "Fiddle yard"], (await Service.SearchStationsAsync(features: new(HasCargoCustomers: false))).Stations.Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public async Task StationHasItsTracksCustomersAndInstructions()
    {
        var actual = await Service.FindStationAsync(Ytterby);

        Assert.IsNotNull(actual);
        CollectionAssert.AreEqual((string[])["1", "2"], actual.Tracks.Select(t => t.Designation).ToArray());
        Assert.AreEqual(3.5, actual.Tracks[0].MaxTrainLength);
        Assert.AreEqual(2.0, actual.Tracks[0].PlatformLength);
        Assert.IsNull(actual.Tracks[1].PlatformLength);
        Assert.AreEqual("Loading", actual.Tracks[1].UsageNote);
        // Whether a track is scheduled follows its direction (the column IsScheduled is no longer kept up to date).
        Assert.IsTrue(actual.Tracks[0].IsScheduled);
        Assert.IsFalse(actual.Tracks[1].IsScheduled);
        CollectionAssert.AreEqual((string[])["Ytterby hamn", "Ytterby sågverk"], actual.FreightCustomers.Select(c => c.Name).ToArray());
        Assert.IsEmpty(actual.FreightCustomers[0].Cargo);
        CollectionAssert.AreEqual((string[])["Sawn wood", "Timber"], actual.FreightCustomers[1].Cargo.Select(f => f.CargoType).ToArray(), "Sent cargo first.");
        Assert.AreEqual("Hbis", actual.FreightCustomers[1].Cargo[0].WagonClass);
        Assert.IsNotNull(actual.FreightCustomers[1].Cargo[0].Packaging);
        Assert.AreEqual("# Shunting\nAsk the dispatcher.", actual.OperationInstructions);
    }

    [TestMethod]
    public async Task StationIsShownWhateverTheVisibilityOfItsModule()
    {
        // Decided 2026-12-02: as any signed-in user sees it in the app.
        Assert.IsNotNull(await Service.FindStationAsync(Kungalv));
    }

    [TestMethod]
    public async Task UnknownStationIsNull()
    {
        Assert.IsNull(await Service.FindStationAsync(99));
        Assert.IsNull(await Service.FindExternalStationAsync(99));
    }

    [TestMethod]
    [DataRow("south", null, null, (string[])["Hamburg Süd"])]
    [DataRow(null, "SE", null, (string[])["Göteborg"])]
    [DataRow(null, null, 1995, (string[])["Hamburg Süd"])]
    [DataRow(null, null, 1890, (string[])["Göteborg"])]
    public async Task ExternalStationsAreFound(string? query, string? country, int? year, string[] expected)
    {
        var actual = await Service.SearchExternalStationsAsync(query, country, year: year);

        CollectionAssert.AreEqual(expected, actual.ExternalStations.Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public async Task ExternalStationHasItsNoteAndCustomers()
    {
        var actual = await Service.FindExternalStationAsync(Hamburg, "de");

        Assert.IsNotNull(actual);
        Assert.AreEqual("Port railway", actual.Note);
        Assert.AreEqual("Hamburg South", actual.InternationalName);
        Assert.AreEqual("Rundholz", actual.FreightCustomers.Single().Cargo.Single().CargoType);
        Assert.IsTrue(actual.FreightCustomers.Single().Station.IsExternal);
    }

    private static Module Module(int id, int scaleId, ObjectVisibility visibility) => new()
    {
        Id = id, FullName = $"Module {id}", ScaleId = scaleId, StandardId = scaleId, Length = 100, NumberOfThroughTracks = 1, ObjectVisibilityId = (int)visibility,
    };

    private static StationCustomerCargo Flow(int id, int customerId, int cargoId, int directionId, int quantity, int packageUnitId = 0, int readyTimeId = 0, string? wagonClass = null, short? fromYear = null) => new()
    {
        Id = id, StationCustomerId = customerId, CargoId = cargoId, DirectionId = directionId, Quantity = quantity, QuantityUnitId = Wagons,
        PackageUnitId = packageUnitId, OperatingDayId = Daily, ReadyTimeId = readyTimeId, SpecificWagonClass = wagonClass!, FromYear = fromYear,
        TrackOrArea = string.Empty, TrackOrAreaColor = "#ffffff", SpecialCargoName = string.Empty,
    };
}