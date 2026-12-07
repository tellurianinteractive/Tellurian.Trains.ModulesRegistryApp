using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Implementations;
using System.Security.Claims;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// The default end profile (decided 2026-12-07): only one end profile of the same scale, width and number of tracks may be the default,
/// and a default needs a width and a number of tracks (<see cref="ModuleEndProfileDefaults"/>, checked by <see cref="ModuleEndProfileService.SaveAsync"/>).
/// </summary>
[TestClass]
public sealed class ModuleEndProfileDefaultTests
{
    private const int H0 = 3, N = 4;
    private const int B96 = 1, F96 = 2, A1 = 3;
    private SqliteDbContextFactory _factory = null!;

    private static ClaimsPrincipal GlobalAdministrator => new(new ClaimsIdentity(
    [
        new Claim(AppClaimTypes.ObjectId, Guid.NewGuid().ToString()),
        new Claim(AppClaimTypes.UserId, "1"),
        new Claim(AppClaimTypes.PersonId, "1"),
        new Claim(AppClaimTypes.CountryId, "1"),
        new Claim(AppClaimTypes.GlobalAdministrator, "true"),
    ], "Test"));

    private static ModuleEndProfile Profile(int id, string designation, bool isDefault = false, int scaleId = H0, int? width = 500, int? tracks = 1) =>
        new() { Id = id, ScaleId = scaleId, Designation = designation, WidthMillimeter = width, NumberOfTracks = tracks, IsDefault = isDefault };

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _factory = new SqliteDbContextFactory();
        await _factory.SeedAsync(new Scale { Id = H0, ShortName = "H0", Denominator = 87 }, new Scale { Id = N, ShortName = "N", Denominator = 160 });
        await _factory.SeedAsync(Profile(B96, "B96", isDefault: true), Profile(F96, "F96"), Profile(A1, "1A00H", tracks: null));
    }

    [TestCleanup]
    public void Cleanup() => _factory.Dispose();

    [TestMethod]
    public void AnotherDefaultOfTheSameScaleWidthAndTracksConflicts()
    {
        var existing = Profile(B96, "B96", isDefault: true);

        Assert.AreSame(existing, Profile(F96, "F96", isDefault: true).ConflictingDefault([existing]));
    }

    [TestMethod]
    public void TheDefaultItselfDoesNotConflict() =>
        Assert.IsNull(Profile(B96, "B96", isDefault: true).ConflictingDefault([Profile(B96, "B96", isDefault: true)]));

    [TestMethod]
    public void AnEndProfileThatIsNotTheDefaultNeverConflicts() =>
        Assert.IsNull(Profile(F96, "F96").ConflictingDefault([Profile(B96, "B96", isDefault: true)]));

    [TestMethod]
    [DataRow(N, 500, 1, DisplayName = "Another scale")]
    [DataRow(H0, 600, 1, DisplayName = "Another width")]
    [DataRow(H0, 500, 2, DisplayName = "Another number of tracks")]
    public void DefaultsOfAnotherKindDoNotConflict(int scaleId, int width, int tracks) =>
        Assert.IsNull(Profile(F96, "F96", isDefault: true, scaleId, width, tracks).ConflictingDefault([Profile(B96, "B96", isDefault: true)]));

    [TestMethod]
    public void ADefaultNeedsAWidthAndANumberOfTracks()
    {
        Assert.IsTrue(Profile(F96, "F96", isDefault: true, width: null).IsDefaultWithoutWidthOrTracks);
        Assert.IsTrue(Profile(F96, "F96", isDefault: true, tracks: null).IsDefaultWithoutWidthOrTracks);
        Assert.IsFalse(Profile(F96, "F96", isDefault: true).IsDefaultWithoutWidthOrTracks);
        Assert.IsFalse(Profile(F96, "F96", width: null, tracks: null).IsDefaultWithoutWidthOrTracks, "Only a default needs them.");
    }

    [TestMethod]
    public async Task ASecondDefaultIsNotSaved()
    {
        var (count, message, _) = await new ModuleEndProfileService(_factory).SaveAsync(GlobalAdministrator, Profile(F96, "F96", isDefault: true));

        Assert.AreEqual(0, count);
        StringAssert.Contains(message, "B96");
        Assert.IsFalse((await _factory.FindAsync<ModuleEndProfile>(F96))!.IsDefault);
    }

    [TestMethod]
    public async Task TheDefaultItselfIsSavedAgain()
    {
        var (count, _, _) = await new ModuleEndProfileService(_factory).SaveAsync(GlobalAdministrator, Profile(B96, "B96 new", isDefault: true));

        Assert.AreEqual(1, count);
        Assert.AreEqual("B96 new", (await _factory.FindAsync<ModuleEndProfile>(B96))!.Designation);
    }

    [TestMethod]
    public async Task TheDefaultMovesWhenTheOldOneIsNoLongerTheDefault()
    {
        var target = new ModuleEndProfileService(_factory);

        Assert.AreEqual(1, (await target.SaveAsync(GlobalAdministrator, Profile(B96, "B96"))).Count);
        Assert.AreEqual(1, (await target.SaveAsync(GlobalAdministrator, Profile(F96, "F96", isDefault: true))).Count);
        Assert.IsTrue((await _factory.FindAsync<ModuleEndProfile>(F96))!.IsDefault);
    }

    [TestMethod]
    public async Task ADefaultOfAnotherWidthIsSaved()
    {
        var (count, _, _) = await new ModuleEndProfileService(_factory).SaveAsync(GlobalAdministrator, Profile(F96, "F96", isDefault: true, width: 600));

        Assert.AreEqual(1, count);
        Assert.IsTrue((await _factory.FindAsync<ModuleEndProfile>(F96))!.IsDefault);
    }

    [TestMethod]
    public async Task ADefaultWithoutNumberOfTracksIsNotSaved()
    {
        var (count, message, _) = await new ModuleEndProfileService(_factory).SaveAsync(GlobalAdministrator, Profile(A1, "1A00H", isDefault: true, width: 600, tracks: 0));

        Assert.AreEqual(0, count, "Zero tracks is none.");
        Assert.AreEqual(ModulesRegistry.Resources.Strings.DefaultEndProfileNeedsWidthAndTracks, message);
        Assert.IsFalse((await _factory.FindAsync<ModuleEndProfile>(A1))!.IsDefault);
    }
}