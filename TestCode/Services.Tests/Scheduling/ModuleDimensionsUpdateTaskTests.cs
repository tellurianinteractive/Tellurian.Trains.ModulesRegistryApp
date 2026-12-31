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
using Module = ModulesRegistry.Data.Module;
using ModuleDrawing = Tellurian.Trains.Models.Drawings.ModuleDrawing;
using PathDrawing = Tellurian.Trains.Models.Drawings.PathDrawing;

namespace ModulesRegistry.Services.Tests.Scheduling;

/// <summary>The dimensions of existing modules taken once from their drawings.</summary>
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

    private static byte[] Drawing(params Pose[] plates) => Encoding.UTF8.GetBytes(new ModuleExporter().Write(new ModuleFileContent
    {
        Module = new DrawnModule
        {
            Name = "Drawn",
            Drawing = new ModuleDrawing
            {
                EndPlates = [.. plates.Select((pose, i) => new Tellurian.Trains.Models.Drawings.ModuleEndPlate { Id = i + 1, Pose = pose, Width = 500 })],
                MainPath = plates.Length > 2 ? PathDrawing.Polyline([new(0, 0), new(1500, 0)]) : null,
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

    [TestMethod]
    public async Task ModulesTakeTheDimensionsOfTheirDrawings()
    {
        Pose west = new(Point.Origin, Angle.Half), east = new(new(3000, 0), Angle.Zero), north = new(new(700, 300), new(90));
        await SeedAsync(1, Drawing(west, east), m => m.Length = 3000); // Cleared by an earlier upload.
        await SeedAsync(2, Drawing(west, east, north), m => { m.Straight = 1500; m.Length = 1500; m.Width = 1100; });
        await SeedAsync(3, [1, 2, 3], m => { m.Straight = 700; m.Length = 700; });
        await _factory.SeedAsync(new Module { Id = 4, FullName = "Without drawing", ScaleId = 1, StandardId = 1, Straight = 900, Length = 900 });

        var summary = await new ModuleDimensionsUpdateTask(_factory, _logger).RunAsync(CancellationToken.None);

        Assert.AreEqual("3 modules with drawings: 2 updated, 1 with dimensions only in the drawing, 1 could not be read", summary);
        Assert.AreEqual(3000, (await _factory.FindAsync<Module>(1))!.Straight);
        var junction = (await _factory.FindAsync<Module>(2))!;
        Assert.IsTrue(junction.HasDimensionsInDrawing());
        Assert.AreEqual(1500, junction.TotalLength());
        Assert.IsNull(junction.Width);
        Assert.AreEqual(700, (await _factory.FindAsync<Module>(3))!.Straight);
        Assert.AreEqual(900, (await _factory.FindAsync<Module>(4))!.Straight);
        var logged = _logger.Collector.GetSnapshot().Where(r => r.Id.Id == ScheduledTaskLog.ModuleDimensionsUpdatedEventId).ToList();
        Assert.HasCount(2, logged);
        Assert.Contains("straight 1500, length 1500, width 1100", logged[1].Message, "The replaced dimensions can be found again.");
    }
}
