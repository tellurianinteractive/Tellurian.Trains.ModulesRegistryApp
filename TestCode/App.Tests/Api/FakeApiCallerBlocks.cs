using System.Net;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.AppTests.Api;

/// <summary>Blocks an address after two calls without a valid API key, in memory, as <see cref="ApiCallerBlockService"/> does with the database.</summary>
internal sealed class FakeApiCallerBlocks : IApiCallerBlocks
{
    public static readonly DateTimeOffset BlockedUntil = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
    private readonly Dictionary<string, int> _invalidKeys = [];

    public int InvalidKeys => _invalidKeys.Values.Sum();

    /// <summary>False to never block, for tests of something else that make several calls without a valid key.</summary>
    public bool IsEnabled { get; set; } = true;

    public Task<DateTimeOffset?> BlockedUntilAsync(IPAddress? address) =>
        Task.FromResult(IsEnabled && _invalidKeys.GetValueOrDefault(Key(address)) >= ApiCallerBlockService.InvalidKeysBeforeBlock ? BlockedUntil : (DateTimeOffset?)null);

    public Task<DateTimeOffset?> RegisterInvalidKeyAsync(IPAddress? address)
    {
        _invalidKeys[Key(address)] = _invalidKeys.GetValueOrDefault(Key(address)) + 1;
        return BlockedUntilAsync(address);
    }

    public Task LiftAsync(IPAddress? address)
    {
        _invalidKeys.Remove(Key(address));
        return Task.CompletedTask;
    }

    private static string Key(IPAddress? address) => address?.ToString() ?? string.Empty;
}