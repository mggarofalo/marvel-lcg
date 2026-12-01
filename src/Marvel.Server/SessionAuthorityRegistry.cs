using System.Collections.Concurrent;
using System.Security.Cryptography;
using Marvel.Protocol;
using Marvel.Rules.Play;
using Marvel.Session;

namespace Marvel.Server;

/// <summary>Owns the live seat authority of every hosted session, one verifier at a time.</summary>
/// <remarks>Each table's seats change only by publishing a <see cref="TableSeats"/> value
/// whose durable form the host has already committed.</remarks>
internal sealed class SessionAuthorityRegistry(ISessionCapabilityIssuer issuer)
{
    private readonly ConcurrentDictionary<string, SessionAccess> seats = new(StringComparer.Ordinal);

    /// <summary>Entry claims that cannot currently open or attach a table.</summary>
    public HeldEntryClaims Held { get; } = new();

    private readonly SessionCapabilityPool capabilities = new(issuer);

    /// <summary>The authority an entry claim created, whether or not it still grants anything.</summary>
    public bool TryEntry(EntryClaim claim, out SessionAccess access)
    {
        string verifier = EntryReceipts.Verifier(claim);
        access = seats.Values.FirstOrDefault(value => value.Entry?.Verifier == verifier)!;
        return access is not null;
    }

    /// <summary>The live session a request's entry claim, capability or invitation addresses, if any.</summary>
    public HostedSession? SessionFor(EngineRequest request)
    {
        if (EntryReceipts.Valid(request.Entry) && TryEntry(request.Entry!, out var claimed)) return claimed.Session;
        return Granted(request.Capability, request.GameId)?.Session;
    }

    /// <summary>The seat a request's capability or invitation is authorized for, when it names exactly one.</summary>
    public int? AuthorizedSeat(EngineRequest request) =>
        Granted(request.Capability, request.GameId)?.Scope.SoleSeat;

    /// <summary>The revision of the session a request's capability currently holds a seat at.</summary>
    public long? CurrentRevision(EngineRequest request) =>
        Granted(request.Capability, request.GameId) is { Seat.Standing: SeatStanding.Attached } access
            ? access.Session.Revision
            : null;

    public bool TrySession(EngineRequest request, out string capability, out SessionAccess access)
    {
        capability = request.Capability ?? string.Empty;
        access = Granted(capability, request.GameId) is { Seat.Standing: SeatStanding.Attached } found ? found : null!;
        return access is not null;
    }

    /// <summary><paramref name="response"/> with its table's pending invitations, when it answers the table's owner.</summary>
    /// <remarks>An open answers with its new capability; every other table request presents its own.</remarks>
    public EngineResponse WithPendingInvitations(EngineRequest request, EngineResponse response) =>
        Granted(response.Capability ?? request.Capability, response.GameId) is
            { Owner: true, Seat.Standing: SeatStanding.Attached } owner
            ? response with { PendingInvitations = Seats(owner.Session).PendingSeats() }
            : response;

    public bool TryInvitation(string capability, string gameId, out string verifier, out SessionAccess pending)
    {
        verifier = Verifier(capability);
        pending = Granted(capability, gameId) is { Seat.Standing: SeatStanding.Invited } found ? found : null!;
        return pending is not null;
    }

    public string Issue(HashSet<string>? reserved = null) => capabilities.Issue(seats.ContainsKey, reserved);

    /// <summary>The current seats of <paramref name="session"/>.</summary>
    public TableSeats Seats(HostedSession session) => TableSeats.Of(
        seats.Where(pair => ReferenceEquals(pair.Value.Session, session))
            .Select(pair => KeyValuePair.Create(pair.Key, pair.Value.Seat)));

    /// <summary>The durable authority records of <paramref name="session"/>'s current seats.</summary>
    public List<StoredAuthority> Stored(HostedSession session) => Seats(session).Stored(session.Game.State.Players);

    /// <summary>Makes <paramref name="next"/> the live seats of <paramref name="session"/>.</summary>
    public void Publish(HostedSession session, TableSeats next)
    {
        foreach (string verifier in seats
                     .Where(pair => ReferenceEquals(pair.Value.Session, session) && !next.Seats.ContainsKey(pair.Key))
                     .Select(pair => pair.Key).ToList())
            seats.TryRemove(verifier, out _);
        foreach (var (verifier, seat) in next.Seats) seats[verifier] = new SessionAccess(session, seat);
    }

    /// <summary>Removes a closed or withdrawn table and retires its entry claims.</summary>
    public void Remove(HostedSession session)
    {
        Held.Retire(Stored(session));
        foreach (string verifier in seats
                     .Where(pair => ReferenceEquals(pair.Value.Session, session))
                     .Select(pair => pair.Key).ToList())
            seats.TryRemove(verifier, out _);
    }

    /// <summary>Removes every live table among <paramref name="gameIds"/>, returning the ones removed.</summary>
    internal IReadOnlyList<HostedSession> RemoveGames(IReadOnlyList<string> gameIds)
    {
        HostedSession[] removed = [.. seats.Values.Select(item => item.Session).Distinct()
            .Where(session => gameIds.Contains(session.GameId, StringComparer.Ordinal))];
        foreach (HostedSession session in removed) Remove(session);
        return removed;
    }

    public void ValidateForRestore(StoredSession stored, Game game)
    {
        StoredSessionJson.ValidateLoaded(stored);
        var authorityVerifiers = new HashSet<string>(StringComparer.Ordinal);
        var claimVerifiers = new HashSet<string>(StringComparer.Ordinal);
        foreach (StoredAuthority authority in stored.Authorities)
        {
            if (authority.Entry is { } receipt && (!claimVerifiers.Add(receipt.Verifier)
                || Held.IsRetired(receipt.Verifier)
                || seats.Values.Any(access => access.Entry?.Verifier == receipt.Verifier)))
                throw new SessionSaveException("stored entry claim is duplicated");
            if (authority.Seats.Any(seat => seat >= game.State.Players))
                throw new SessionSaveException("stored authority seat is outside its game");
            if (!authorityVerifiers.Add(authority.Verifier) || seats.ContainsKey(authority.Verifier))
                throw new SessionSaveException("stored authority verifier is duplicated");
        }
    }

    public HostedSession PublishRestored(StoredSession stored, Game game)
    {
        var session = new HostedSession(stored.Save.Session.Label, game, stored.Save);
        Publish(session, TableSeats.Restored(stored.Authorities));
        return session;
    }

    public static string Verifier(string capability)
    {
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(capability);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    /// <summary>The authority <paramref name="capability"/> still grants at <paramref name="gameId"/>.</summary>
    /// <remarks>The only lookup by capability, and so the only place a revoked verifier is refused.</remarks>
    private SessionAccess? Granted(string? capability, string gameId) =>
        capability is { Length: > 0 and <= EngineProtocol.MaximumIdentifierLength }
        && seats.TryGetValue(Verifier(capability), out SessionAccess? found)
        && found.Seat.Grants
        && string.Equals(found.Session.GameId, gameId, StringComparison.Ordinal)
            ? found
            : null;
}
