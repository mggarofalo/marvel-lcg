using System.Collections.Immutable;
using Marvel.View;

namespace Marvel.Server;

/// <summary>Every verifier's authority at one table, and the only transitions between them.</summary>
/// <remarks>
/// A transition returns the table's next seats without publishing them. A host commits
/// <see cref="Stored"/> first and publishes the same value after the commit, so the live
/// and durable authority of a table cannot disagree.
/// <para>The engine's choice: a seat change does not advance the session revision.
/// The revision versions the journal a decision or history edit is composed against
/// (<c>expected_revision</c>), and attaching or leaving leaves that journal unchanged.
/// Advancing it would turn every other seat's in-flight answer stale whenever a seat
/// joined or left. Durable authority generations are ordered by the store's committed
/// manifest, not by the revision.</para>
/// </remarks>
internal sealed class TableSeats
{
    private TableSeats(ImmutableSortedDictionary<string, SeatAuthority> seats) => Seats = seats;

    /// <summary>Each verifier's authority, in ordinal verifier order.</summary>
    public ImmutableSortedDictionary<string, SeatAuthority> Seats { get; }

    /// <summary>A table's seats when it opens: the opener and one invitation per further seat.</summary>
    public static TableSeats Open(
        string opener, SeatAuthority authority, IEnumerable<(string Verifier, ViewScope Scope)> invitations)
    {
        if (!authority.Owner) throw new ArgumentException("a table opens with its owner", nameof(authority));
        var seats = ImmutableSortedDictionary.CreateBuilder<string, SeatAuthority>(StringComparer.Ordinal);
        seats.Add(opener, authority);
        foreach (var (verifier, scope) in invitations) seats.Add(verifier, SeatAuthority.Invitation(scope));
        return new(seats.ToImmutable());
    }

    /// <summary>The seats a durable record describes.</summary>
    public static TableSeats Restored(IEnumerable<StoredAuthority> stored) => new(stored.ToImmutableSortedDictionary(
        authority => authority.Verifier, SeatAuthority.Restored, StringComparer.Ordinal));

    /// <summary>The seats a live registry holds for one table.</summary>
    public static TableSeats Of(IEnumerable<KeyValuePair<string, SeatAuthority>> seats) =>
        new(seats.ToImmutableSortedDictionary(StringComparer.Ordinal));

    /// <summary>The seats after <paramref name="capability"/> redeems <paramref name="invitation"/>.</summary>
    public TableSeats Attach(string invitation, string capability, StoredEntryReceipt entry) =>
        new(Seats.Remove(invitation).Add(capability, Seats[invitation].Redeem(entry)));

    /// <summary>The seats after a non-owning <paramref name="capability"/> leaves the table.</summary>
    public TableSeats Leave(string capability) => Seats[capability].Owner
        ? throw new InvalidOperationException("an owner leaves by retiring the table")
        : new(Seats.SetItem(capability, Seats[capability].Revoke()));

    /// <summary>The verifier of the pending invitation to <paramref name="seat"/>, if the table holds one.</summary>
    /// <remarks>Every invitation authorizes exactly the one seat it was issued for, so a seat has at most one.</remarks>
    public string? PendingInvitation(int seat) => Seats
        .Where(pair => pair.Value.Standing == SeatStanding.Invited && pair.Value.Scope.IsExactly(seat))
        .Select(pair => pair.Key).SingleOrDefault();

    /// <summary>The seats whose invitation is still pending, in seat order.</summary>
    public IReadOnlyList<int> PendingSeats() => [.. Seats.Values
        .Where(seat => seat.Standing == SeatStanding.Invited)
        .Select(seat => seat.Scope.SoleSeat!.Value).Order()];

    /// <summary>The seats after the owner withdraws the pending <paramref name="invitation"/>.</summary>
    /// <remarks>A withdrawn invitation leaves no record, exactly as an owner's close withdraws every one.</remarks>
    public TableSeats Withdraw(string invitation) => Seats[invitation].Standing == SeatStanding.Invited
        ? new(Seats.Remove(invitation))
        : throw new InvalidOperationException("only a pending invitation can be withdrawn");

    /// <summary>The seats of a table its owner closed: every capability revoked, every invitation withdrawn.</summary>
    public TableSeats Retire() => new(Seats
        .Where(pair => pair.Value.Standing != SeatStanding.Invited)
        .ToImmutableSortedDictionary(pair => pair.Key,
            pair => pair.Value.Grants ? pair.Value.Revoke() : pair.Value, StringComparer.Ordinal));

    /// <summary>The durable authority records of these seats.</summary>
    public List<StoredAuthority> Stored(int players) =>
        [.. Seats.Select(pair => pair.Value.Stored(pair.Key, players))];
}
