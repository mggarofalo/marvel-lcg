using Godot;
using Marvel.Client;
using Marvel.Protocol;

namespace Marvel.Godot;

/// <summary>Owns the host's pending seat invitation: offering it once to the clipboard, watching it, and withdrawing it.</summary>
/// <remarks>The offer stays on the table after the copy, because withdrawing matters most once the
/// one-time secret has left this client. It closes when the service reports the invitation is no
/// longer pending. The protocol answers requests and pushes nothing, so while the offer is open this
/// client reads the pending seats every <see cref="WatchSeconds"/> seconds; that read leaves the
/// table view alone. Our choice: a seat that leaves the pending list without this client's
/// withdrawal is announced as joined, since only its invitation's redemption or the owner's own
/// withdrawal removes it.</remarks>
internal sealed class HostInvitationOffer
{
    /// <summary>How often an open offer reads the pending seats; a product choice, not a rule.</summary>
    internal const double WatchSeconds = 2.0;

    private readonly Main main;
    private readonly Button copy;
    private readonly Button withdraw;
    private string? invitation;
    private int? seat;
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
        main.invitationOffer.Visible = false;
    }

    /// <summary>Closes the offer once the service no longer lists its seat as pending.</summary>
    /// <remarks>An unknown list, or one read while a withdrawal is in flight, changes nothing.</remarks>
    internal void Reconcile(IReadOnlyList<int>? pending)
    {
        if (seat is not { } held || withdraw.Disabled || pending is null || pending.Contains(held)) return;
        Clear();
        main.statusLine.Notify(Joined(held));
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
        if (Settled(result) is { } notice)
        {
            Clear();
            main.statusLine.Notify(notice);
            return;
        }
        main.statusLine.Notify(StatusMessage.Alert(result.Error?.Message is { Length: > 0 } message
            ? message.ToUpperInvariant()
            : "WITHDRAWAL UNCONFIRMED  ·  WITHDRAW AGAIN"));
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

    /// <summary>The notice for a seat whose invitation was redeemed.</summary>
    internal static StatusMessage Joined(int seat) =>
        StatusMessage.Notice($"SEAT {seat + 1} JOINED  ·  INVITATION USED");

    /// <summary>The notice for a result that leaves no pending invitation; null when one may remain.</summary>
    internal static StatusMessage? Settled(ClientWithdrawalResult result) =>
        result.Withdrawn ? StatusMessage.Notice("INVITATION WITHDRAWN  ·  IT CAN NO LONGER JOIN")
        : result.NoLongerPending ? StatusMessage.Notice("INVITATION ALREADY USED OR WITHDRAWN")
        : null;
}
