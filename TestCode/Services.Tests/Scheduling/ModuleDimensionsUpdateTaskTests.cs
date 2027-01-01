using Microsoft.Extensions.Logging.Testing;
using ModulesRegistry.Data;
using ModulesRegistry.Services.Diagnostics;
using ModulesRegistry.Services.Scheduling;
using System.Text;
using Tellurian.Trains.Models.Drawings.Geometry;
using Tellurian.Trains.Models.Drawings.Json;
using Tellurian.Trains.Models.Layouts;
using Tellurian.Trains.Models.Layouts.Json;
using DrawnModule = Tellurian.Trains.Models.Drawings.Module;
using FlexTrack = Tellurian.Trains.Models.Drawings.FlexTrack;
using Module = ModulesRegistry.Data.Module;
using ModuleDrawing = Tellurian.Trains.Models.Drawings.ModuleDrawing;
using PathDrawing = Tellurian.Trains.Models.Drawings.PathDrawing;

namespace ModulesRegistry.Services.Tests.Scheduling;

/// <summary>The length of existing modules with dimensions only in their drawings, taken once from the drawings (issue 247).</summary>
[TestClass]
public sealed class ModuleDimensionsUpdateTaskTests
{
    private SqliteDbContextFactory _factory = null!;
    private readonly FakeLogger<ModuleDimensionsUpdateTask> _logger = new();

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(new Data.Scale { Id = 1, ShortName = "H0", Denominator = 87 });
        await _factory.SeedAsync(new Data.ModuleStandard { Id = 1, ShortName = "FREMO", ScaleId = 1, TrackSystem = "Track", PreferredTheme = "Europe" });
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    /// <summary>A module with three end plates and no main path, with a track from the first to the second or none.</summary>
    private static byte[] Junction(double? trackLength) => Encoding.UTF8.GetBytes(new ModuleExporter().Write(new ModuleFileContent
    {
        Module = new DrawnModule
        {
            Name = "Drawn",
            Drawing = new ModuleDrawing
            {
                EndPlates =
                [
                    new() { Id = 1, Pose = new(Point.Origin, Angle.Half), Width = 100 },
                    new() { Id = 2, Pose = new(new(trackLength ?? 1000, 0), Angle.Zero), Width = 100 },
                    new() { Id = 3, Pose = new(new(500, 300), new(90)), Width = 100 },
                ],
                TrackElements = trackLength is double x ? [new FlexTrack { Id = 1, Path = PathDrawing.Polyline([new(0, 0), new(x, 0)]) }] : [],
            },
        },
    }, ExportOptions.Default));

    private async Task SeedAsync(int id, byte[] content, Action<Module> edit)
    {
        await _factory.SeedAsync(new Document { Id = id, FileExtension = "json", ContentType = "application/json", Content = content });
        var module = new Module { Id = id, FullName = $"Module {id}", ScaleId = 1, StandardId = 1, ModuleDrawingId = id };
        edit(module);
        await _factory.SeedAsync(module);
    }

    private async Task<double> LengthAsync(int id) => (await _factory.FindAsync<Module>(id))!.Length;

    [TestMethod]
    public async Task ModulesWithDimensionsOnlyInTheirDrawingsTakeTheLengthAlongTheTracks()
    {
        await SeedAsync(1, Junction(1361.1), m => m.Length = 497);
        await SeedAsync(2, Junction(null), m => m.Length = 497);
        await SeedAsync(3, [1, 2, 3], m => m.Length = 700);
        await SeedAsync(4, Junction(1361.1), m => { m.Straight = 900; m.Length = 900; }); // Edited since.
        await _factory.SeedAsync(new Module { Id = 5, FullName = "Without drawing", ScaleId = 1, StandardId = 1, Length = 800 });

        var summary = await new ModuleDimensionsUpdateTask(_factory, _logger).RunAsync(CancellationToken.None);

        Assert.AreEqual("3 modules with dimensions only in the drawing: 2 updated, 1 without a length, 1 could not be read", summary);
        Assert.AreEqual(1361.1, await LengthAsync(1));
        Assert.AreEqual(0, await LengthAsync(2), "No tracks join the end plates.");
        Assert.AreEqual(700, await LengthAsync(3));
        Assert.AreEqual(900, await LengthAsync(4));
        Assert.AreEqual(800, await LengthAsync(5));
        var logged = _logger.Collector.GetSnapshot().Where(r => r.Id.Id == ScheduledTaskLog.ModuleDimensionsUpdatedEventId).ToList();
        Assert.HasCount(2, logged);
        Assert.Contains("length 497", logged[0].Message, "The replaced length can be found again.");
    }
}
