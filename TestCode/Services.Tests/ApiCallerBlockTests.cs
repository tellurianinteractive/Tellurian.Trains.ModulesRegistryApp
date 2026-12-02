using System.Net;
using Microsoft.Extensions.Caching.Memory;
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

    private ApiCallerBlockService Service => new(_factory, _factory.Time, _cache);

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
        var actual = await new ApiCallerBlockService(_factory, _factory.Time, cache).BlockedUntilAsync(Caller);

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
}