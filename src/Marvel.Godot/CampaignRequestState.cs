using Marvel.Client;
using Marvel.Protocol;

namespace Marvel.Godot;

/// <summary>
/// The campaign panel's one request and the campaign it acts for. A choice is recorded
/// locally before it is sent, so an unanswered choice can be recovered exactly; while one
/// awaits recovery, nothing else may begin. These are client product choices; the tabletop
/// rules do not define campaign transport.
/// </summary>
internal sealed class CampaignRequestState
{
    internal CampaignActivity Activity { get; private set; }

    /// <summary>The campaign the panel acts for, with any exact choice awaiting recovery.</summary>
    internal CampaignConnection? Connection { get; set; }

    internal bool Busy => Activity != CampaignActivity.Idle;

    /// <summary>A recorded choice was not confirmed and must be recovered before anything else.</summary>
    internal bool AwaitingRecovery => Connection?.Pending is not null;

    /// <summary>Whether a new campaign, an import, or another saved campaign may begin.</summary>
    internal bool CanBegin => !Busy && !AwaitingRecovery;

    /// <summary>Whether the recorded choice can be sent again.</summary>
    internal bool CanRecover => !Busy && AwaitingRecovery;

    /// <summary>Whether rename, archive and export may be offered.</summary>
    internal bool CanManage => CanBegin && Connection?.Refused != true;

    /// <summary>Begins acting for a new or another saved campaign, unless a request runs or a choice awaits recovery.</summary>
    internal bool TryAdopt(CampaignConnection campaign)
    {
        if (!CanBegin) return false;
        Connection = campaign;
        return true;
    }

    /// <summary>
    /// Stops acting for the current campaign so a new campaign or import can connect, unless a
    /// request runs or a choice awaits recovery.
    /// </summary>
    internal bool TryRelease()
    {
        if (!CanBegin) return false;
        Connection = null;
        return true;
    }

    /// <summary>Starts a request when none is running.</summary>
    internal bool TryBegin(CampaignActivity activity)
    {
        if (activity == CampaignActivity.Idle) throw new ArgumentOutOfRangeException(nameof(activity));
        if (Busy) return false;
        Activity = activity;
        return true;
    }

    /// <summary>Moves the running request to its next step.</summary>
    internal void Advance(CampaignActivity activity)
    {
        if (!Busy || activity == CampaignActivity.Idle) throw new InvalidOperationException("No campaign request is running.");
        Activity = activity;
    }

    /// <summary>
    /// Records the exact choice for <paramref name="campaign"/> through <paramref name="save"/>,
    /// then acts for that campaign and marks the choice sent. A choice that cannot be recorded
    /// is never sent, never retained for recovery, and leaves the panel acting for the campaign
    /// it acted for before.
    /// </summary>
    /// <returns>Whether the panel now acts for a different campaign than before.</returns>
    internal bool Record(CampaignConnection campaign, EngineRequest request, Action<CampaignConnection> save)
    {
        ArgumentNullException.ThrowIfNull(campaign);
        ArgumentNullException.ThrowIfNull(save);
        bool switching = campaign.LocalId != Connection?.LocalId;
        if (switching && AwaitingRecovery) throw new InvalidOperationException("A recorded choice awaits recovery.");
        Advance(CampaignActivity.RecordingChoice);
        var recorded = campaign with { Pending = request };
        save(recorded);
        Connection = recorded;
        Advance(CampaignActivity.Sending);
        return switching;
    }

    internal void End() => Activity = CampaignActivity.Idle;
}
