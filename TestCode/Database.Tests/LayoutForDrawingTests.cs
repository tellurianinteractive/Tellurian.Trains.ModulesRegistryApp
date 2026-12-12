using System.Security.Claims;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Database.Tests.GoldenMaster;
using ModulesRegistry.Services;
using ModulesRegistry.Services.Implementations;
using Tellurian.Trains.Models.Drawings.Json;

namespace ModulesRegistry.Database.Tests;

/// <summary>
/// The layouts and modules for Module Draw on SQL Server (in Services.Tests on SQLite), since the queries have filters and nested
/// conditions that are translated differently. In the waybill scenario layout 1 has the stations Alby and Berga, and Cederby, whose
/// participant has cancelled.
/// </summary>
[TestClass]
public class LayoutForDrawingTests : DatabaseTest
{
    private const int TheLayout = 1;

    private static ClaimsPrincipal User() => new(new ClaimsIdentity(
        [new Claim(AppClaimTypes.ObjectId, Guid.NewGuid().ToString()), new Claim(AppClaimTypes.UserId, "5"), new Claim(AppClaimTypes.PersonId, "5")], "Test"));

    private sealed class DuringRegistration : ITimeProvider
    {
        public DateTime LocalTime => new(2026, 12, 12, 12, 0, 0);
        public DateTimeOffset Now => new(LocalTime, TimeSpan.Zero);
        public DateOnly Today => DateOnly.FromDateTime(LocalTime);
    }

    [TestMethod]
    public async Task ALayoutIsGivenWithItsModulesStationsAndTracks()
    {
        await WaybillScenario.SeedAsync(Transaction);
        await Transaction.ExecuteScriptAsync("""
            UPDATE Meeting SET StartDate = '2027-01-10', EndDate = '2027-01-12';
            UPDATE Layout SET IsRegistrationPermitted = 1, RegistrationOpeningDate = '2026-12-01', RegistrationClosingDate = '2026-12-31';
            INSERT INTO StationTrack (StationId, Designation, DisplayOrder, IsSiding, IsScheduled, MaxTrainLength) VALUES (1, '1', 1, 0, 1, 2.5);
            """);
        var target = new LayoutForDrawingService(new TransactionDbContextFactory(Transaction), new DuringRegistration());

        Assert.Contains(TheLayout, (await target.LayoutsAsync(User(), "SE", "h0")).Select(l => l.Id));
        Assert.IsEmpty(await target.LayoutsAsync(User(), "xx", null));
        var result = await target.ModulesAsync(User(), TheLayout);

        CollectionAssert.AreEquivalent(new[] { 1, 2 }, result!.Modules.Select(m => m.ModuleId).ToArray());
        var location = new ModuleImporter().Import(result.Modules.Single(m => m.ModuleId == 1).File.GetRawText()).Item.Module.OperationLocation;
        Assert.AreEqual(("Alby", 2.5), (location?.Name, location?.Tracks.Single().Length));
    }
}
