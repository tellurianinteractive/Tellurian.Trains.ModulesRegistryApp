using System.Collections.Concurrent;
using System.Net;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// The addresses that signed-in users have called from, so an administrator can see that a user is blocked from the API and lift the
/// block (<see cref="ApiCallerBlockService.LiftForUserAsync"/>); a block itself is only of an address. A singleton.
/// </summary>
/// <remarks>
/// Only in memory and only as the hashes that <see cref="ApiCallerBlockService"/> uses, the last <see cref="MaximumPerUser"/> of each
/// user: nothing about who uses which address is stored. After a restart, a user is known again when they open a page.
/// </remarks>
public sealed class UserAddresses
{
    public const int MaximumPerUser = 5;
    private readonly ConcurrentDictionary<int, string[]> _hashes = new();

    /// <summary>Remembers that the user called from the address; nothing for a user without id or an address that is never blocked.</summary>
    public void Record(int userId, IPAddress? address)
    {
        if (userId < 1 || ApiCallerBlockService.AddressHash(address) is not { } hash) return;
        _hashes.AddOrUpdate(userId, [hash], (_, known) => known[0] == hash ? known : [hash, .. known.Where(h => h != hash).Take(MaximumPerUser - 1)]);
    }

    /// <summary>The hashes of the user's addresses, the last one first.</summary>
    public IReadOnlyList<string> HashesOf(int userId) => _hashes.GetValueOrDefault(userId) ?? [];
}
