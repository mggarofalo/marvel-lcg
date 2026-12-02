using Godot;
using Marvel.Client;
using Marvel.Protocol;
using Marvel.View;

namespace Marvel.Godot;

/// <summary>Owns the host's pending seat invitation: offering it once to the clipboard, watching it, and withdrawing it.</summary>
/// <remarks>The offer stays on the table after the copy, because withdrawing matters most once the
/// one-time secret has left this client. It closes when the service reports the invitation is no
/// longer pending. The protocol answers requests and pushes nothing, so while the offer is open this
/// client reads the pending seats every <see cref="WatchSeconds"/> seconds; that read leaves the
/// table view alone. Our choice: a seat that leaves the pending list without this client's
/// withdrawal is announced as joined, since only its invitation's redemption or the owner's own
/// withdrawal removes it. The player-facing words say what happened at the table — who joined, or
/// that nobody can join with the invitation — and never the protocol's pending or withdraw.</remarks>
internal sealed class HostInvitationOffer
{
    /// <summary>How often an open offer reads the pending seats; a product choice, not a rule.</summary>
    internal const double WatchSeconds = 2.0;

    private readonly Main main;
    private readonly Button copy;
    private readonly Button withdraw;
    private string? invitation;
    private int? seat;
    private string? player;
    private long offer;
    private long withdrawals;

    internal HostInvitationOffer(Main main)
    {
        this.main = main;
        copy = main.invitationCopy;
        withdraw = main.invitationOffer.GetNode<Button>("Margin/Row/WithdrawInvitation");
        withdraw.TooltipText = SetupWording.WithdrawInvitationTooltip;
        copy.Pressed += Copy;
        withdraw.Pressed += Withdraw;
    }

    /// <summary>Offers the first of a freshly opened table's invitations, or hides the offer when there is none.</summary>
    internal void Show(IReadOnlyList<SeatInvitation> invitations)
    {
        Clear();
        if (invitations.Count == 0) return;
        invitation = invitations[0].Invitation;
        seat = invitations[0].Seat;
        copy.Visible = true;
        withdraw.Disabled = false;
        main.invitationOffer.Visible = true;
        TableSidebarContent.ShowInvitation(main, invitations[0].Seat);
        Watch(offer);
    }

    /// <summary>Forgets the secret and the seat and hides the offer.</summary>
    internal void Clear()
    {
        offer++;
        invitation = null;
        seat = null;
        player = null;
        main.invitationOffer.Visible = false;
    }

    /// <summary>Closes the offer once the service no longer lists its seat as pending.</summary>
    /// <remarks>An unknown list, or one read while a withdrawal is in flight, changes nothing. A rendered
    /// table names the offered seat's player, so the notice can say who joined.</remarks>
    internal void Reconcile(IReadOnlyList<int>? pending, WorldDescriptor? world = null)
    {
        if (seat is not { } held) return;
        if (world is not null) player = PendingSituationPresentation.SeatName(world, held);
        if (withdraw.Disabled || pending is null || pending.Contains(held)) return;
        string joined = Player(held);
        Clear();
        main.statusLine.Notify(Joined(joined));
    }

    internal void Copy()
    {
        if (invitation is null) return;
        if (!InvitationClipboard.TryCopy(ref invitation, DisplayServer.ClipboardSet, DisplayServer.ClipboardGet))
        {
            main.statusLine.Notify(StatusMessage.Alert("CLIPBOARD UNAVAILABLE"));
            return;
        }
        copy.Visible = false;
        main.statusLine.Notify(StatusMessage.Notice("INVITATION COPIED"));
    }

    internal async void Withdraw()
    {
        if (seat is not { } pending || withdraw.Disabled) return;
        long requested = offer;
        string named = Player(pending);
        if (main.lifecycle.WithSession((client, session) => client.WithdrawInvitationAsync(session, pending))
            is not { } request) return;
        withdrawals++;
        withdraw.Disabled = true;
        ClientWithdrawalResult result;
        try { result = await request; }
        catch (Exception) { result = new(ClientMutationDisposition.Uncertain, null); }
        // A table opened or lost meanwhile owns the offer now; this answer is about the old one.
        if (!GodotObject.IsInstanceValid(main) || offer != requested) return;
        withdraw.Disabled = false;
        if (Settled(result, named) is { } notice)
        {
            Clear();
            main.statusLine.Notify(notice);
            return;
        }
        main.statusLine.Notify(Unsettled(result));
    }

    // Reads the pending seats while this offer is open. A read that overlaps a withdrawal is
    // discarded, so a seat this client withdrew is never announced as joined.
    private async void Watch(long watched)
    {
        while (Watching(watched))
        {
            await main.ToSignal(main.GetTree().CreateTimer(WatchSeconds), SceneTreeTimer.SignalName.Timeout);
            if (!Watching(watched) || withdraw.Disabled) continue;
            long attempts = withdrawals;
            if (main.lifecycle.WithSession((client, session) => client.ReadPendingInvitationsAsync(session))
                is not { } read) return;
            ClientInvitationsResult result;
            try { result = await read; }
            catch (Exception) { continue; }
            if (Watching(watched) && attempts == withdrawals) Reconcile(result.Pending);
        }
    }

    private bool Watching(long watched) => GodotObject.IsInstanceValid(main) && offer == watched;

    private string Player(int held) => player ?? $"Player {held + 1}";

    /// <summary>The notice that the offered seat's player sat down at the table.</summary>
    internal static StatusMessage Joined(string player) =>
        StatusMessage.Notice($"{player.ToUpperInvariant()} JOINED");

    /// <summary>The notice for a cancel that leaves nobody able to join with the invitation; null when it still might.</summary>
    /// <remarks>Our choice: an invitation that was already gone when the cancel arrived is reported as the
    /// player having joined first, the same reading the open offer gives a seat that leaves the list.</remarks>
    internal static StatusMessage? Settled(ClientWithdrawalResult result, string player) =>
        result.Withdrawn ? StatusMessage.Notice("INVITATION CANCELLED  ·  NOBODY CAN JOIN WITH IT")
        : result.NoLongerPending ? StatusMessage.Notice($"TOO LATE TO CANCEL  ·  {player.ToUpperInvariant()} ALREADY JOINED")
        : null;

    /// <summary>The alert for a cancel that may not have happened, so the offer stays to try again.</summary>
    internal static StatusMessage Unsettled(ClientWithdrawalResult result) => StatusMessage.Alert(result.Disposition switch
    {
        ClientMutationDisposition.NotSent => "INVITATION NOT CANCELLED  ·  THE GAME CAN'T BE REACHED, TRY AGAIN",
        ClientMutationDisposition.Rejected => "INVITATION NOT CANCELLED",
        _ => "NO ANSWER  ·  CANCEL AGAIN TO BE SURE",
    });
}
