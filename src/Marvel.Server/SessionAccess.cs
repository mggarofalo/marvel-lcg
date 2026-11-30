using Marvel.View;

namespace Marvel.Server;

/// <summary>One verifier's live authority at one hosted session.</summary>
internal sealed record SessionAccess(HostedSession Session, SeatAuthority Seat)
{
    public ViewScope Scope => Seat.Scope;

    public bool Owner => Seat.Owner;

    public StoredEntryReceipt? Entry => Seat.Entry;
}
