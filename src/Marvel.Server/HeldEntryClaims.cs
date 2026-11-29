using System.Collections.Concurrent;
using Marvel.Protocol;

namespace Marvel.Server;

/// <summary>Entry claims that cannot open or attach a table: retired ones, and ones awaiting recovery.</summary>
internal sealed class HeldEntryClaims
{
    private readonly ConcurrentDictionary<string, byte> retired = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, byte> uncertain = new(StringComparer.Ordinal);

    /// <summary>Whether the claim's table was closed by its owner.</summary>
    public bool IsRetired(EntryClaim claim) => IsRetired(EntryReceipts.Verifier(claim));

    /// <summary>Whether the claim verifier belongs to a closed table.</summary>
    public bool IsRetired(string verifier) => retired.ContainsKey(verifier);

    /// <summary>Retires every entry receipt among <paramref name="authorities"/>.</summary>
    public void Retire(IEnumerable<StoredAuthority> authorities)
    {
        foreach (StoredEntryReceipt receipt in authorities.Select(item => item.Entry).OfType<StoredEntryReceipt>())
            retired.TryAdd(receipt.Verifier, 0);
    }

    /// <summary>Whether the claim's opening may already be on disk, so it must wait for a restart.</summary>
    public bool RequiresRecovery(EntryClaim claim) => uncertain.ContainsKey(EntryReceipts.Verifier(claim));

    /// <summary>Holds a claim whose opening may have committed until a restart reads the disk.</summary>
    public void RequireRecovery(EntryClaim claim) => uncertain.TryAdd(EntryReceipts.Verifier(claim), 0);
}
