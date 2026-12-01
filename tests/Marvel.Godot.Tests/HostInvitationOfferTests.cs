using Marvel.Client;
using Marvel.Protocol;
using Xunit;

namespace Marvel.Godot.Tests;

/// <summary>The host's invitation offer closes only when the service establishes the invitation is gone.</summary>
public sealed class HostInvitationOfferTests
{
    [Fact]
    public void AWithdrawnOrNoLongerPendingInvitationClosesTheOffer()
    {
        StatusMessage? withdrawn = HostInvitationOffer.Settled(new(ClientMutationDisposition.Accepted, null));
        StatusMessage? used = HostInvitationOffer.Settled(new(ClientMutationDisposition.Rejected,
            new(EngineErrorCodes.InvitationNotPending, "none pending")));

        Assert.Equal(StatusTone.Ordinary, withdrawn?.Tone);
        Assert.Contains("WITHDRAWN", withdrawn?.Text, StringComparison.Ordinal);
        Assert.Equal(StatusTone.Ordinary, used?.Tone);
        Assert.Contains("ALREADY USED", used?.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ClientMutationDisposition.Uncertain, ClientErrorCodes.TransportUnavailable)]
    [InlineData(ClientMutationDisposition.NotSent, ClientErrorCodes.TransportUnavailable)]
    [InlineData(ClientMutationDisposition.Rejected, "not_table_owner")]
    [InlineData(ClientMutationDisposition.Uncertain, EngineErrorCodes.InvitationNotPending)]
    public void AnUnsettledWithdrawalKeepsTheOfferSoTheHostCanWithdrawAgain(
        ClientMutationDisposition disposition, string code) =>
        Assert.Null(HostInvitationOffer.Settled(new(disposition, new(code, "message"))));

    [Fact]
    public void AJoinedSeatIsNamedByItsPlayerNumber() =>
        Assert.Equal(new StatusMessage("SEAT 2 JOINED  ·  INVITATION USED", StatusTone.Ordinary), HostInvitationOffer.Joined(1));
}
