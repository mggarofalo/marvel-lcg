using Marvel.Client;
using Marvel.Protocol;
using Xunit;

namespace Marvel.Godot.Tests;

/// <summary>The host's invitation offer closes only when the service establishes the invitation is gone,
/// and says what happened at the table in the player's words.</summary>
public sealed class HostInvitationOfferTests
{
    [Fact]
    public void ACancelledInvitationTellsTheHostNobodyCanJoinWithIt() =>
        Assert.Equal(new StatusMessage("INVITATION CANCELLED  ·  NOBODY CAN JOIN WITH IT", StatusTone.Ordinary),
            HostInvitationOffer.Settled(new(ClientMutationDisposition.Accepted, null), "Spider-Man"));

    [Fact]
    public void ACancelThatArrivesAfterTheGuestJoinedNamesWhoJoined() =>
        Assert.Equal(new StatusMessage("TOO LATE TO CANCEL  ·  SPIDER-MAN ALREADY JOINED", StatusTone.Ordinary),
            HostInvitationOffer.Settled(new(ClientMutationDisposition.Rejected,
                new(EngineErrorCodes.InvitationNotPending, "none pending")), "Spider-Man"));

    [Theory]
    [InlineData(ClientMutationDisposition.Uncertain, ClientErrorCodes.TransportUnavailable)]
    [InlineData(ClientMutationDisposition.NotSent, ClientErrorCodes.TransportUnavailable)]
    [InlineData(ClientMutationDisposition.Rejected, "not_table_owner")]
    [InlineData(ClientMutationDisposition.Uncertain, EngineErrorCodes.InvitationNotPending)]
    public void AnUnsettledWithdrawalKeepsTheOfferSoTheHostCanWithdrawAgain(
        ClientMutationDisposition disposition, string code) =>
        Assert.Null(HostInvitationOffer.Settled(new(disposition, new(code, "message")), "Spider-Man"));

    [Theory]
    [InlineData(ClientMutationDisposition.NotSent, "INVITATION NOT CANCELLED  ·  THE GAME CAN'T BE REACHED, TRY AGAIN")]
    [InlineData(ClientMutationDisposition.Rejected, "INVITATION NOT CANCELLED")]
    [InlineData(ClientMutationDisposition.Uncertain, "NO ANSWER  ·  CANCEL AGAIN TO BE SURE")]
    public void AnUnsettledCancelAlertsInThePlayersWordsNotTheServicesDiagnostic(
        ClientMutationDisposition disposition, string expected) =>
        Assert.Equal(new StatusMessage(expected, StatusTone.Danger),
            HostInvitationOffer.Unsettled(new(disposition, new("not_table_owner", "only the table's owner can withdraw an invitation"))));

    [Fact]
    public void AJoinedSeatIsAnnouncedOnlyByWhoSatDown() =>
        Assert.Equal(new StatusMessage("SPIDER-MAN JOINED", StatusTone.Ordinary), HostInvitationOffer.Joined("Spider-Man"));
}
