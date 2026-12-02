using Marvel.Protocol;
using Marvel.Session;

using static Marvel.Server.EngineHostLifecycle;

namespace Marvel.Server;

/// <summary>Owns the table owner's view and withdrawal of its pending seat invitations.</summary>
internal static class EngineHostInvitations
{
    /// <summary>Answers the owner with no table view; the host adds the pending invitations to every owner's answer.</summary>
    internal static EngineResponse ReadInvitations(this EngineHost host, EngineRequest request)
    {
        if (!EngineOperations.Admits(request))
            return Failed(request, "invalid_request", "invitations accepts only the owner's capability");
        if (!host.authority.TrySession(request, out _, out var access))
            return Failed(request, EngineErrorCodes.SessionNotFound, "the session capability is not valid");
        return access.Owner
            ? AuthorizedSessionProjector.Succeeded(request)
            : Failed(request, "not_table_owner", "only the table's owner can read its invitations");
    }

    /// <summary>Withdraws the pending invitation to the request's seat, durably, before acknowledging.</summary>
    /// <remarks>The engine's choice: a withdrawal carries no expected revision. It changes seat
    /// authority, not the journal a revision versions, and its outcome does not depend on the
    /// table position it was composed against.</remarks>
    internal static EngineResponse Withdraw(this EngineHost host, EngineRequest request, RequestExecution execution)
    {
        if (!EngineOperations.Admits(request))
        {
            return Failed(request, "invalid_request", "withdraw requires a seat and accepts nothing beside it");
        }

        if (!host.authority.TrySession(request, out _, out var access))
        {
            return Failed(request, EngineErrorCodes.SessionNotFound, "the session capability is not valid");
        }

        if (!access.Owner)
        {
            return Failed(request, "not_table_owner", "only the table's owner can withdraw an invitation");
        }

        TableSeats current = host.authority.Seats(access.Session);
        if (current.PendingInvitation(request.Seat!.Value) is not { } invitation)
        {
            return Failed(request, EngineErrorCodes.InvitationNotPending,
                "the table holds no pending invitation to that seat");
        }

        TableSeats seats = current.Withdraw(invitation);
        SessionSave stamped = host.Stamp(access.Session.Save);
        execution.ObservePersistence(() => host.store.Commit(
            new StoredSession(stamped, seats.Stored(access.Session.Game.State.Players))));
        access.Session.Publish(stamped);
        host.authority.Publish(access.Session, seats);
        return AuthorizedSessionProjector.Succeeded(request);
    }
}
