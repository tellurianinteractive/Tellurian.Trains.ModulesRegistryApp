using System.Net;
using System.Security.Claims;
using Microsoft.Extensions.Caching.Memory;
using ModulesRegistry.Data;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Services.Tests;

/// <summary>
/// Blocking IP addresses after calls with invalid API keys: blocked after two within a week, for a week, kept in the database as a hash,
/// and never for addresses that can be a proxy or many users.
/// </summary>
[TestClass]
public sealed class ApiCallerBlockTests
{
    private static readonly IPAddress Caller = IPAddress.Parse("203.0.113.7");
    private static readonly IPAddress OtherCaller = IPAddress.Parse("198.51.100.20");
    private SqliteDbContextFactory _factory = null!;
    private MemoryCache _cache = null!;
    private readonly UserAddresses _addresses = new();

    private ApiCallerBlockService Service => new(_factory, _factory.Time, _cache, _addresses);

    [TestInitialize]
    public void Initialize()
    {
        _factory = new SqliteDbContextFactory();
        _cache = new MemoryCache(new MemoryCacheOptions());
    }

    [TestCleanup]
    public void Cleanup()
    {
        _cache.Dispose();
        _factory.Dispose();
    }

    [TestMethod]
    public async Task SecondInvalidKeyBlocksForAWeek()
    {
        Assert.IsNull(await Service.RegisterInvalidKeyAsync(Caller));
        Assert.IsNull(await Service.BlockedUntilAsync(Caller));

        var blockedUntil = await Service.RegisterInvalidKeyAsync(Caller);

        var expected = _factory.Time.GetUtcNow() + TimeSpan.FromDays(7);
        Assert.AreEqual(expected, blockedUntil);
        Assert.AreEqual(expected, await Service.BlockedUntilAsync(Caller));
        Assert.IsNull(await Service.BlockedUntilAsync(OtherCaller));
    }

    [TestMethod]
    public async Task BlockEndsAfterAWeek()
    {
        await Service.RegisterInvalidKeyAsync(Caller);
        await Service.RegisterInvalidKeyAsync(Caller);

        _factory.Time.Advance(TimeSpan.FromDays(7) + TimeSpan.FromSeconds(1));

        Assert.IsNull(await Service.BlockedUntilAsync(Caller));
    }

    [TestMethod]
    public async Task InvalidKeyOlderThanAWeekIsForgotten()
    {
        await Service.RegisterInvalidKeyAsync(Caller);
        _factory.Time.Advance(TimeSpan.FromDays(8));

        Assert.IsNull(await Service.RegisterInvalidKeyAsync(Caller));
    }

    [TestMethod]
    public async Task BlockIsKeptInTheDatabase()
    {
        await Service.RegisterInvalidKeyAsync(Caller);
        await Service.RegisterInvalidKeyAsync(Caller);

        // A new cache, as after a restart of the app.
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var actual = await new ApiCallerBlockService(_factory, _factory.Time, cache, _addresses).BlockedUntilAsync(Caller);

        Assert.IsNotNull(actual);
    }

    [TestMethod]
    public async Task BlockIsAnsweredFromMemoryWithoutTheDatabase()
    {
        await Service.RegisterInvalidKeyAsync(Caller);
        var blockedUntil = await Service.RegisterInvalidKeyAsync(Caller);
        await using (var dbContext = _factory.CreateDbContext())
        {
            dbContext.ApiCallerBlocks.RemoveRange(dbContext.ApiCallerBlocks);
            await dbContext.SaveChangesAsync();
        }

        Assert.AreEqual(blockedUntil, await Service.BlockedUntilAsync(Caller), "Kept in memory until the block ends.");
    }

    [TestMethod]
    public async Task OnlyAHashOfTheAddressIsStored()
    {
        await Service.RegisterInvalidKeyAsync(Caller);

        await using var dbContext = _factory.CreateDbContext();
        var row = dbContext.ApiCallerBlocks.Single();
        Assert.AreEqual(64, row.AddressHash.Length);
        Assert.DoesNotContain(Caller.ToString(), row.AddressHash);
    }

    [TestMethod]
    public async Task ExpiredRowsAreDeleted()
    {
        await Service.RegisterInvalidKeyAsync(Caller);
        await Service.RegisterInvalidKeyAsync(Caller);
        _factory.Time.Advance(TimeSpan.FromDays(8));

        await Service.RegisterInvalidKeyAsync(OtherCaller);

        await using var dbContext = _factory.CreateDbContext();
        Assert.AreEqual(1, dbContext.ApiCallerBlocks.Count());
    }

    [TestMethod]
    public async Task MappedAddressIsTheSameAsItsIPv4Address()
    {
        await Service.RegisterInvalidKeyAsync(Caller);
        await Service.RegisterInvalidKeyAsync(Caller.MapToIPv6());

        Assert.IsNotNull(await Service.BlockedUntilAsync(Caller));
    }

    [TestMethod]
    [DataRow("127.0.0.1")]
    [DataRow("::1")]
    [DataRow("10.1.2.3")]
    [DataRow("172.16.0.5")]
    [DataRow("192.168.1.10")]
    [DataRow("169.254.10.1")]
    [DataRow("100.64.0.1")]
    [DataRow("fe80::1")]
    [DataRow("fd00::1")]
    public async Task AddressThatCanBeAProxyOrManyUsersIsNeverBlocked(string address)
    {
        var ip = IPAddress.Parse(address);
        for (var i = 0; i < 3; i++) Assert.IsNull(await Service.RegisterInvalidKeyAsync(ip));

        Assert.IsNull(await Service.BlockedUntilAsync(ip));
    }

    [TestMethod]
    public async Task UnknownAddressIsNeverBlocked()
    {
        Assert.IsNull(await Service.RegisterInvalidKeyAsync(null));
        Assert.IsNull(await Service.RegisterInvalidKeyAsync(null));
        Assert.IsNull(await Service.BlockedUntilAsync(null));
    }

    private static readonly Person Member = new() { Id = 5, CountryId = 1, User = new User { Id = 50 } };

    private static ClaimsPrincipal Administrator(string claim, int countryId, bool isReadOnly = false) => new(new ClaimsIdentity(
        [new Claim(AppClaimTypes.UserId, "1"), new Claim(claim, "true"), new Claim(AppClaimTypes.CountryId, countryId.ToString()), .. isReadOnly ? [new Claim(AppClaimTypes.ReadOnly, "true")] : Array.Empty<Claim>()], "Test"));

    private async Task BlockAsync(IPAddress address)
    {
        for (var i = 0; i < 2; i++) await Service.RegisterInvalidKeyAsync(address);
    }

    [TestMethod]
    public async Task LiftingEndsTheBlockAndForgetsTheCalls()
    {
        await BlockAsync(Caller);
        await BlockAsync(OtherCaller);

        await Service.LiftAsync(Caller);

        Assert.IsNull(await Service.BlockedUntilAsync(Caller));
        Assert.IsNotNull(await Service.BlockedUntilAsync(OtherCaller));
        Assert.IsNull(await Service.RegisterInvalidKeyAsync(Caller), "Counted from the start.");
    }

    [TestMethod]
    public async Task AUserIsBlockedWhenAnAddressTheyCallFromIs()
    {
        _addresses.Record(50, Caller);
        _addresses.Record(50, IPAddress.Parse("192.0.2.1"));
        _addresses.Record(51, OtherCaller);
        await BlockAsync(Caller);

        CollectionAssert.AreEqual(new[] { 50 }, (await Service.BlockedUserIdsAsync([50, 51, 52])).ToArray());

        _factory.Time.Advance(TimeSpan.FromDays(8));
        Assert.IsEmpty(await Service.BlockedUserIdsAsync([50]));
    }

    [TestMethod]
    [DataRow(AppClaimTypes.GlobalAdministrator, 2, false, true)]
    [DataRow(AppClaimTypes.CountryAdministrator, 1, false, true)]
    [DataRow(AppClaimTypes.CountryAdministrator, 2, false, false, DisplayName = "Administrator in another country")]
    [DataRow(AppClaimTypes.GlobalAdministrator, 1, true, false, DisplayName = "Read only")]
    [DataRow(AppClaimTypes.PersonId, 1, false, false, DisplayName = "Not an administrator")]
    public async Task OnlyAdministratorsInTheCountryLiftAUsersBlock(string claim, int countryId, bool isReadOnly, bool isLifted)
    {
        _addresses.Record(50, Caller);
        await BlockAsync(Caller);

        Assert.AreEqual(isLifted, await Service.LiftForUserAsync(Administrator(claim, countryId, isReadOnly), Member));

        Assert.AreEqual(isLifted, await Service.BlockedUntilAsync(Caller) is null);
    }

    [TestMethod]
    public void OnlyAUsersLastAddressesAreRemembered()
    {
        for (var i = 1; i <= 7; i++) _addresses.Record(50, IPAddress.Parse($"203.0.113.{i}"));
        _addresses.Record(50, IPAddress.Loopback);

        Assert.HasCount(UserAddresses.MaximumPerUser, _addresses.HashesOf(50));
        Assert.AreEqual(ApiCallerBlockService.AddressHash(IPAddress.Parse("203.0.113.7")), _addresses.HashesOf(50)[0]);
        Assert.IsEmpty(_addresses.HashesOf(51));
    }
}
