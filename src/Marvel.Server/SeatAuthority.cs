using Marvel.Session;
using Marvel.View;

namespace Marvel.Server;

/// <summary>One verifier's authority at a table: the value its live and durable forms both derive from.</summary>
/// <remarks>Only the named transitions create a value, so an owning invitation, an invitation
/// with an entry claim, or a revoked invitation cannot be represented.</remarks>
internal sealed class SeatAuthority
{
    private SeatAuthority(ViewScope scope, SeatStanding standing, bool owner, StoredEntryReceipt? entry)
    {
        Scope = scope;
        Standing = standing;
        Owner = owner;
        Entry = entry;
    }

    /// <summary>The seats this verifier sees and acts for.</summary>
    public ViewScope Scope { get; }

    /// <summary>Whether this verifier is a pending invitation, an attached capability or a revoked one.</summary>
    public SeatStanding Standing { get; }

    /// <summary>Whether this verifier opened the table, so its close retires the table.</summary>
    public bool Owner { get; }

    /// <summary>The protected receipt of the entry request that created this authority.</summary>
    public StoredEntryReceipt? Entry { get; }

    /// <summary>Whether this verifier still grants anything. Every authority read asks this one question.</summary>
    public bool Grants => Standing != SeatStanding.Revoked;

    /// <summary>The opener's authority, created by an open or a campaign import.</summary>
    public static SeatAuthority Opener(ViewScope scope, StoredEntryReceipt? entry) =>
        new(scope, SeatStanding.Attached, owner: true, entry);

    /// <summary>A pending invitation to <paramref name="scope"/>.</summary>
    public static SeatAuthority Invitation(ViewScope scope) =>
        new(scope, SeatStanding.Invited, owner: false, entry: null);

    /// <summary>The capability an attach issues in exchange for this invitation.</summary>
    public SeatAuthority Redeem(StoredEntryReceipt entry) => Standing == SeatStanding.Invited
        ? new(Scope, SeatStanding.Attached, owner: false, entry)
        : throw new InvalidOperationException("only a pending invitation can be redeemed");

    /// <summary>This capability after its holder leaves the table.</summary>
    public SeatAuthority Revoke() => Standing == SeatStanding.Attached
        ? new(Scope, SeatStanding.Revoked, Owner, Entry)
        : throw new InvalidOperationException("only an attached capability can be revoked");

    /// <summary>The durable record of this authority under <paramref name="verifier"/>.</summary>
    public StoredAuthority Stored(string verifier, int players) => new(
        verifier,
        [.. Enumerable.Range(0, players).Where(Scope.Includes)],
        Owner,
        Invitation: Standing == SeatStanding.Invited,
        Entry,
        Revoked: Standing == SeatStanding.Revoked);

    /// <summary>The authority a durable record describes.</summary>
    public static SeatAuthority Restored(StoredAuthority stored)
    {
        var scope = new ViewScope(stored.Seats);
        if (!stored.Invitation)
            return new(scope, stored.Revoked ? SeatStanding.Revoked : SeatStanding.Attached, stored.Owner, stored.Entry);
        return stored is { Owner: false, Entry: null, Revoked: false }
            ? Invitation(scope)
            : throw new SessionSaveException("stored authority is invalid");
    }
}
