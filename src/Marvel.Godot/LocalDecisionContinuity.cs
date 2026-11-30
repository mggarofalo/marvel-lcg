using Marvel.Client;
using Marvel.Protocol;
using Marvel.Rules.Prompts;

namespace Marvel.Godot;

/// <summary>Client-owned presentation continuity; never retains an answer across prompts.</summary>
internal sealed class LocalDecisionContinuity
{
    internal bool Active { get; private set; }
    internal bool Committed { get; private set; }
    internal bool Awaiting { get; private set; }
    internal long? AcceptedRevision { get; private set; }
    internal int Source { get; private set; }
    internal int Seat { get; private set; }
    internal long Revision { get; private set; }
    internal string Origin { get; private set; } = string.Empty;

    /// <summary>
    /// Starts a local intention, or keeps the active one when the player re-anchors within the same
    /// nested prompt. Returns whether the source changed, so callers move their anchors only with it.
    /// </summary>
    internal bool Begin(int source, int seat, long revision, string origin, PublicDecisionKind kind)
    {
        if (Active && Seat == seat && Revision == revision && kind != PublicDecisionKind.PlayerAction)
            return false;
        Active = true;
        Committed = false;
        Awaiting = false;
        AcceptedRevision = null;
        Source = source;
        Seat = seat;
        Revision = revision;
        Origin = origin;
        return true;
    }

    internal void Submit() { if (Active) Awaiting = true; }
    internal void Accept(long revision)
    { if (Awaiting && revision == Revision + 1) AcceptedRevision = revision; }
    internal void Reject() { Awaiting = false; AcceptedRevision = null; }

    /// <summary>
    /// The one place a finished operation ends the wait for acceptance: accepted, replaced by an
    /// authoritative table, or proven not committed. An unconfirmed result leaves it awaiting.
    /// </summary>
    internal void Conclude(ClientLifecycleUpdate update, string kind)
    {
        if (update.MutationAccepted && kind == EngineProtocol.Resolve && update.Response is { } accepted)
            Accept(accepted.Revision);
        else if (update.Response is not null
            || update.Progress.Kind is GameProgressKind.DecisionNotSent or GameProgressKind.DecisionRejected)
            Reject();
    }
    internal void Clear() { Active = false; Reject(); }

    internal bool LeaveForTableAction(PublicDecisionKind kind)
    {
        if (kind != PublicDecisionKind.PlayerAction) return false;
        Clear();
        return true;
    }

    internal bool Refresh(int? player, PublicDecisionKind? kind, long revision)
    {
        if (!Active) return false;
        if (revision == Revision && player == Seat) return true;
        bool continuation = Awaiting && AcceptedRevision == revision && revision == Revision + 1 && player == Seat
            && kind is not null and not PublicDecisionKind.PlayerAction;
        Awaiting = false;
        Committed = AcceptedRevision == revision;
        AcceptedRevision = null;
        Revision = revision;
        if (!continuation) Clear();
        return continuation;
    }
}
