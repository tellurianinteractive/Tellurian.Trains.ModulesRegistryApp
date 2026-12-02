using Microsoft.EntityFrameworkCore;

namespace ModulesRegistry.Data;

/// <summary>
/// Calls without a valid API key (none or an invalid one) from an IP address, and until when the address is blocked from the endpoints that take API keys
/// (<c>/api</c> and <c>/mcp</c>), written by <c>ApiCallerBlockService</c>.
/// </summary>
/// <remarks>
/// Only a hash of the address is kept. The key is the hash, not an integer, so the rows aren't in the change log: they are
/// security bookkeeping about anonymous callers, not data that users change. Rows are deleted when they have expired.
/// </remarks>
public sealed class ApiCallerBlock
{
    /// <summary>The SHA-256 hash of the IP address, as 64 hexadecimal digits.</summary>
    public required string AddressHash { get; set; }
    public int FailedCount { get; set; }
    public DateTimeOffset FirstFailedAt { get; set; }
    public DateTimeOffset? BlockedUntil { get; set; }
}

public static class ApiCallerBlockExtensions
{
    public const int AddressHashLength = 64;

    extension(ModelBuilder builder)
    {
        internal void MapApiCallerBlock() =>
            builder.Entity<ApiCallerBlock>(entity =>
            {
                entity.ToTable("ApiCallerBlock");
                entity.HasKey(b => b.AddressHash).HasName("PK_ApiCallerBlock");
                entity.Property(b => b.AddressHash).HasMaxLength(AddressHashLength).IsFixedLength().IsUnicode(false).IsRequired();
            });
    }
}