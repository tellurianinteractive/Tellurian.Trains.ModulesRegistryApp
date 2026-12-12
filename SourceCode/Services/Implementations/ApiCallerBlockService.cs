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

    /// <summary>Lifts the block of an address that calls with a valid API key (2026-12-12), and forgets its earlier calls without one.</summary>
    Task LiftAsync(IPAddress? address);
}

/// <summary>
/// After <see cref="InvalidKeysBeforeBlock"/> calls without a valid API key (none or an invalid one) within <see cref="BlockDuration"/>, an IP address is
/// blocked for <see cref="BlockDuration"/> (decided 2026-12-02), kept in the database (<see cref="ApiCallerBlock"/>) so it lasts
/// when the app restarts. A call with a valid key lifts the block, and so can an administrator (2026-12-12).
/// </summary>
/// <remarks>
/// Only a hash of the address is stored. Loopback, private, link-local and shared (carrier-grade NAT) addresses are never blocked:
/// they can be a proxy in front of the app, or many users behind one address, and blocking one would block them all.
/// <para>
/// Whether an address is blocked is kept in memory, so a call with a key seldom reads the database: a blocked address until its block
/// ends, since only <see cref="LiftAsync"/> and <see cref="LiftForUserAsync"/> change it before that, here, and an address that isn't blocked for <see cref="NotBlockedCacheDuration"/>. The app runs
/// as one instance and every block is made here, where it is also put in memory at once, so the memory is never behind the database;
/// after a restart the database is read again. A blocked address's calls without a key don't read or write the database at all.
/// </para>
/// Expired rows are deleted when an invalid key is counted.
/// </remarks>
public sealed class ApiCallerBlockService(IDbContextFactory<ModulesDbContext> factory, TimeProvider timeProvider, IMemoryCache cache, UserAddresses userAddresses) : IApiCallerBlocks
{
    public const int InvalidKeysBeforeBlock = 2;
    public static readonly TimeSpan BlockDuration = TimeSpan.FromDays(7);
    private static readonly TimeSpan NotBlockedCacheDuration = TimeSpan.FromHours(1);
    private const string CacheKeyPrefix = "ApiCallerBlock.";

    private readonly IDbContextFactory<ModulesDbContext> Factory = factory;
    private readonly TimeProvider Time = timeProvider;
    private readonly IMemoryCache Cache = cache;
    private readonly UserAddresses UserAddresses = userAddresses;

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

    public Task LiftAsync(IPAddress? address) => AddressHash(address) is { } hash ? LiftAsync([hash]) : Task.CompletedTask;

    /// <summary>Which of the users are blocked from the API: those who have called from an address that is blocked now (<see cref="UserAddresses"/>).</summary>
    public async Task<IReadOnlySet<int>> BlockedUserIdsAsync(IEnumerable<int> userIds)
    {
        var now = Time.GetUtcNow();
        await using var dbContext = await Factory.CreateDbContextAsync().ConfigureAwait(false);
        // A small table; SQLite can't compare times in a query.
        var blocks = await dbContext.ApiCallerBlocks.AsNoTracking().Where(b => b.BlockedUntil != null).ToListAsync().ConfigureAwait(false);
        var blocked = blocks.Where(b => b.BlockedUntil > now).Select(b => b.AddressHash).ToHashSet();
        return blocked.Count == 0 ? new HashSet<int>() : userIds.Where(id => UserAddresses.HashesOf(id).Any(blocked.Contains)).ToHashSet();
    }

    /// <summary>
    /// Lifts the blocks of the addresses the person's user has called from, by a global administrator or a country administrator in the
    /// person's country, as when unlocking a user who is locked out.
    /// </summary>
    /// <returns>Whether there was anything to lift, and the administrator may.</returns>
    public async Task<bool> LiftForUserAsync(ClaimsPrincipal? principal, Person? person)
    {
        if (person?.User is null || principal.IsReadOnly() || !principal.IsCountryAdministratorInCountry(person.CountryId)) return false;
        return await LiftAsync(UserAddresses.HashesOf(person.User.Id)).ConfigureAwait(false);
    }

    private async Task<bool> LiftAsync(IReadOnlyList<string> hashes)
    {
        if (hashes.Count == 0) return false;
        await using var dbContext = await Factory.CreateDbContextAsync().ConfigureAwait(false);
        var blocks = await dbContext.ApiCallerBlocks.Where(b => hashes.Contains(b.AddressHash)).ToListAsync().ConfigureAwait(false);
        dbContext.ApiCallerBlocks.RemoveRange(blocks);
        try
        {
            await dbContext.SaveChangesAsync().ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Expected, not logged: another call with a valid key from the same address removed the row at the same time.
        }
        foreach (var hash in hashes) Cache.Remove(CacheKeyPrefix + hash);
        return blocks.Count > 0;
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