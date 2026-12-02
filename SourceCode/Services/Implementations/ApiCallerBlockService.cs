using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// Blocks IP addresses that call the endpoints that take API keys (<c>/api</c> and <c>/mcp</c>) without a valid key, none or an invalid one. Separated from
/// <see cref="ApiCallerBlockService"/> so the endpoints can be tested without a database.
/// </summary>
public interface IApiCallerBlocks
{
    /// <summary>Until when the address is blocked; null when it isn't.</summary>
    Task<DateTimeOffset?> BlockedUntilAsync(IPAddress? address);

    /// <summary>Counts a call without a valid API key (none or an invalid one) from the address; until when it is blocked now, null when it isn't.</summary>
    Task<DateTimeOffset?> RegisterInvalidKeyAsync(IPAddress? address);
}

/// <summary>
/// After <see cref="InvalidKeysBeforeBlock"/> calls without a valid API key (none or an invalid one) within <see cref="BlockDuration"/>, an IP address is
/// blocked for <see cref="BlockDuration"/> (decided 2026-12-02), kept in the database (<see cref="ApiCallerBlock"/>) so it lasts
/// when the app restarts.
/// </summary>
/// <remarks>
/// Only a hash of the address is stored. Loopback, private, link-local and shared (carrier-grade NAT) addresses are never blocked:
/// they can be a proxy in front of the app, or many users behind one address, and blocking one would block them all.
/// <para>
/// Whether an address is blocked is kept in memory, so a call with a key seldom reads the database: a blocked address until its block
/// ends, since nothing changes it before that, and an address that isn't blocked for <see cref="NotBlockedCacheDuration"/>. The app runs
/// as one instance and every block is made here, where it is also put in memory at once, so the memory is never behind the database;
/// after a restart the database is read again. A blocked address's calls don't read or write the database at all.
/// </para>
/// Expired rows are deleted when an invalid key is counted.
/// </remarks>
public sealed class ApiCallerBlockService(IDbContextFactory<ModulesDbContext> factory, TimeProvider timeProvider, IMemoryCache cache) : IApiCallerBlocks
{
    public const int InvalidKeysBeforeBlock = 2;
    public static readonly TimeSpan BlockDuration = TimeSpan.FromDays(7);
    private static readonly TimeSpan NotBlockedCacheDuration = TimeSpan.FromHours(1);
    private const string CacheKeyPrefix = "ApiCallerBlock.";

    private readonly IDbContextFactory<ModulesDbContext> Factory = factory;
    private readonly TimeProvider Time = timeProvider;
    private readonly IMemoryCache Cache = cache;

    public async Task<DateTimeOffset?> BlockedUntilAsync(IPAddress? address)
    {
        if (AddressHash(address) is not string hash) return null;
        var blockedUntil = await Cache.GetOrCreateAsync(CacheKeyPrefix + hash, async entry =>
        {
            await using var dbContext = await Factory.CreateDbContextAsync().ConfigureAwait(false);
            var stored = await dbContext.ApiCallerBlocks.AsNoTracking()
                .Where(b => b.AddressHash == hash)
                .Select(b => b.BlockedUntil)
                .SingleOrDefaultAsync().ConfigureAwait(false);
            entry.AbsoluteExpirationRelativeToNow = CacheDuration(stored);
            return stored;
        }).ConfigureAwait(false);
        return blockedUntil > Time.GetUtcNow() ? blockedUntil : null;
    }

    public async Task<DateTimeOffset?> RegisterInvalidKeyAsync(IPAddress? address)
    {
        if (AddressHash(address) is not string hash) return null;
        var now = Time.GetUtcNow();
        var expired = now - BlockDuration;
        await using var dbContext = await Factory.CreateDbContextAsync().ConfigureAwait(false);
        // A small table (only a week of invalid callers), so the expired rows are found in memory; SQLite can't compare times in a query.
        var blocks = await dbContext.ApiCallerBlocks.ToListAsync().ConfigureAwait(false);
        var expiredBlocks = blocks.Where(b => b.BlockedUntil < now || b.BlockedUntil is null && b.FirstFailedAt < expired).ToList();
        dbContext.ApiCallerBlocks.RemoveRange(expiredBlocks);
        var block = blocks.Except(expiredBlocks).SingleOrDefault(b => b.AddressHash == hash);
        if (block is null)
        {
            block = new ApiCallerBlock { AddressHash = hash, FailedCount = 0, FirstFailedAt = now };
            dbContext.ApiCallerBlocks.Add(block);
        }
        block.FailedCount++;
        if (block.FailedCount >= InvalidKeysBeforeBlock) block.BlockedUntil = now + BlockDuration;
        try
        {
            await dbContext.SaveChangesAsync().ConfigureAwait(false);
        }
        catch (DbUpdateException)
        {
            // Another call from the same address added the row at the same time; it is counted there.
            Cache.Remove(CacheKeyPrefix + hash);
            return await BlockedUntilAsync(address).ConfigureAwait(false);
        }
        Cache.Set(CacheKeyPrefix + hash, block.BlockedUntil, CacheDuration(block.BlockedUntil));
        return block.BlockedUntil;
    }

    // A blocked address until its block ends, others for a while (see the remarks of the class).
    private TimeSpan CacheDuration(DateTimeOffset? blockedUntil) =>
        blockedUntil is { } until && until > Time.GetUtcNow() ? until - Time.GetUtcNow() : NotBlockedCacheDuration;

    /// <summary>The hash of an address that can be blocked; null for one that can't (see the remarks of the class).</summary>
    internal static string? AddressHash(IPAddress? address)
    {
        if (address is null) return null;
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (!IsBlockable(address)) return null;
        return Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes($"ModuleRegistry:{address}")));
    }

    private static bool IsBlockable(IPAddress address)
    {
        if (IPAddress.IsLoopback(address)) return false;
        if (address.AddressFamily == AddressFamily.InterNetworkV6)
            return !(address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6UniqueLocal);
        var bytes = address.GetAddressBytes();
        return !(bytes[0] == 10 ||
            bytes[0] == 172 && bytes[1] is >= 16 and <= 31 ||
            bytes[0] == 192 && bytes[1] == 168 ||
            bytes[0] == 169 && bytes[1] == 254 ||
            bytes[0] == 100 && bytes[1] is >= 64 and <= 127 ||
            bytes[0] == 0);
    }
}