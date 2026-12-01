using Godot;
using Marvel.Client;
using Marvel.Protocol;

namespace Marvel.Godot;

/// <summary>Owns the host's pending seat invitation: offering it once to the clipboard, and withdrawing it.</summary>
/// <remarks>The offer stays on the table after the copy, because withdrawing matters most once the
/// one-time secret has left this client. It closes when the service confirms the invitation is gone.</remarks>
internal sealed class HostInvitationOffer
{
    private readonly Main main;
    private readonly Button copy;
    private readonly Button withdraw;
    private string? invitation;
    private int? seat;
    private long offer;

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
    }

    /// <summary>Forgets the secret and the seat and hides the offer.</summary>
    internal void Clear()
    {
        offer++;
        invitation = null;
        seat = null;
        main.invitationOffer.Visible = false;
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
        if (main.lifecycle.WithdrawInvitationAsync(pending) is not { } request) return;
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

    /// <summary>The notice for a result that leaves no pending invitation; null when one may remain.</summary>
    internal static StatusMessage? Settled(ClientWithdrawalResult result) =>
        result.Withdrawn ? StatusMessage.Notice("INVITATION WITHDRAWN  ·  IT CAN NO LONGER JOIN")
        : result.NoLongerPending ? StatusMessage.Notice("INVITATION ALREADY USED OR WITHDRAWN")
        : null;
}
