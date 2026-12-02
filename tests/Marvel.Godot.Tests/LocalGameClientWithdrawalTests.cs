using Marvel.Client;
using Marvel.Protocol;
using Marvel.Server;
using Marvel.Tests;
using Marvel.Transport;
using Marvel.View;
using Xunit;

namespace Marvel.Godot.Tests;

/// <summary>A host withdraws a pending seat invitation, and the client reports only what the service established.</summary>
public sealed class LocalGameClientWithdrawalTests : RestrictedMultiplayerJourneyTestBase
{
    private static readonly DatasetGameFactory Factory = DatasetGameFactory.Load(RepositoryPaths.Root);

    private static readonly GameSpecification TwoSeats = new("rhino", ["spider_man", "captain_marvel"], [], Seed: 7);

    private static EngineHost Restricted() => new(Factory, visibility: new RestrictedVisibilityPolicy(0));

    [Fact]
    public async Task AWithdrawnInvitationCanNoLongerJoinInProcess()
    {
        var client = new LocalGameClient(new InProcessTransport(Restricted()));

        await AssertWithdrawalJourney(client, client);
    }

    [Fact(Timeout = 60_000)]
    public async Task AWithdrawnInvitationCanNoLongerJoinOverASocket()
    {
        await using RunningServer server = await RunningServer.StartAsync(Restricted(), port: 0);
        LocalGameClient NewClient() => new(new SocketTransport(server.Endpoint.Address.ToString(), server.Endpoint.Port));

        await AssertWithdrawalJourney(NewClient(), NewClient());
    }

    private static async Task AssertWithdrawalJourney(LocalGameClient host, LocalGameClient guest)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        ClientEntryResult opened = await host.OpenSessionAsync("table", TwoSeats, token);
        Assert.True(opened.Succeeded, opened.Error?.Message);
        SeatInvitation invitation = Assert.Single(opened.Invitations);
        ClientInvitationsResult before = await host.ReadPendingInvitationsAsync(opened.Session!, token);

        ClientWithdrawalResult withdrawn = await host.WithdrawInvitationAsync(opened.Session!, invitation.Seat, token);
        ClientWithdrawalResult again = await host.WithdrawInvitationAsync(opened.Session!, invitation.Seat, token);
        ClientEntryResult attached = await guest.AttachAsync("table", invitation.Invitation, token);

        Assert.True(withdrawn.Withdrawn, withdrawn.Error?.Message);
        Assert.Null(withdrawn.Error);
        Assert.False(again.Withdrawn);
        Assert.True(again.NoLongerPending);
        Assert.False(attached.Succeeded);
        Assert.Equal(ClientErrorCodes.InvitationUnavailable, attached.Error?.Code);
        Assert.True((await host.SynchronizeAsync(opened.Session!, token)).Succeeded);
        Assert.Equal([invitation.Seat], before.Pending);
        Assert.Equal([], (await host.ReadPendingInvitationsAsync(opened.Session!, token)).Pending);
    }

    [Fact(Timeout = 60_000)]
    public async Task TheHostSeesAJoinedSeatLeaveThePendingListOverASocket()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using RunningServer server = await RunningServer.StartAsync(Restricted(), port: 0);
        LocalGameClient NewClient() => new(new SocketTransport(server.Endpoint.Address.ToString(), server.Endpoint.Port));
        LocalGameClient host = NewClient();
        ClientEntryResult opened = await host.OpenSessionAsync("table", TwoSeats, token);
        SeatInvitation invitation = Assert.Single(opened.Invitations);

        ClientEntryResult joined = await NewClient().AttachAsync("table", invitation.Invitation, token);
        ClientInvitationsResult after = await host.ReadPendingInvitationsAsync(opened.Session!, token);
        ClientInvitationsResult guest = await NewClient().ReadPendingInvitationsAsync(joined.Session!, token);

        Assert.True(joined.Succeeded, joined.Error?.Message);
        Assert.Equal([], after.Pending);
        Assert.Null(guest.Pending);
        Assert.Equal("not_table_owner", guest.Error?.Code);
    }

    [Theory]
    [InlineData(new[] { 2, 1 })]
    [InlineData(new[] { 1, 1 })]
    [InlineData(new[] { -1 })]
    public async Task AMalformedPendingListIsNotBelieved(int[] seats)
    {
        var client = new LocalGameClient(new AnsweringTransport(request =>
            new EngineResponse(EngineProtocol.Version, request.RequestId, request.GameId, null, null, [])
            {
                PendingInvitations = seats,
            }));

        ClientInvitationsResult read = await client.ReadPendingInvitationsAsync(
            new ClientSession("table", "capability"), TestContext.Current.CancellationToken);

        Assert.Null(read.Pending);
        Assert.Equal("invalid_response", read.Error?.Code);
    }

    [Fact]
    public async Task AnAnswerWithoutAPendingListIsNotBelieved()
    {
        var client = new LocalGameClient(new AnsweringTransport(request =>
            new EngineResponse(EngineProtocol.Version, request.RequestId, request.GameId, null, null, [])));

        ClientInvitationsResult read = await client.ReadPendingInvitationsAsync(
            new ClientSession("table", "capability"), TestContext.Current.CancellationToken);

        Assert.Null(read.Pending);
        Assert.Equal("invalid_response", read.Error?.Code);
    }

    [Fact]
    public async Task ARefusalIsNotMistakenForAnInvitationNoLongerPending()
    {
        var client = new LocalGameClient(new InProcessTransport(Restricted()));
        ClientEntryResult opened = await client.OpenSessionAsync("table", TwoSeats, TestContext.Current.CancellationToken);

        ClientWithdrawalResult refused = await client.WithdrawInvitationAsync(
            opened.Session! with { Capability = "not-a-capability" }, 1, TestContext.Current.CancellationToken);

        Assert.Equal(ClientMutationDisposition.Rejected, refused.Disposition);
        Assert.False(refused.NoLongerPending);
        Assert.Equal(EngineErrorCodes.SessionNotFound, refused.Error?.Code);
    }

    [Fact]
    public async Task AFailureBeforeSendingIsNotSentAndAFailureAfterwardsIsUncertain()
    {
        var session = new ClientSession("table", "capability");
        var unsent = new LocalGameClient(new ThrowingTransport(new EngineTransportException(false, new IOException())));
        var lost = new LocalGameClient(new ThrowingTransport(new EngineTransportException(true, new IOException())));

        ClientWithdrawalResult notSent = await unsent.WithdrawInvitationAsync(session, 1, TestContext.Current.CancellationToken);
        ClientWithdrawalResult uncertain = await lost.WithdrawInvitationAsync(session, 1, TestContext.Current.CancellationToken);

        Assert.Equal(ClientMutationDisposition.NotSent, notSent.Disposition);
        Assert.Equal(ClientMutationDisposition.Uncertain, uncertain.Disposition);
        Assert.Equal(ClientErrorCodes.TransportUnavailable, uncertain.Error?.Code);
        Assert.False(uncertain.Withdrawn || uncertain.NoLongerPending);
    }

    [Theory]
    [InlineData(EngineFailureDisposition.CommitUncertain, "table")]
    [InlineData(EngineFailureDisposition.Rejected, "another-table")]
    public async Task AnUncertainOrMisaddressedAnswerIsUncertain(EngineFailureDisposition disposition, string gameId)
    {
        var client = new LocalGameClient(new AnsweringTransport(request => new EngineResponse(
            EngineProtocol.Version, request.RequestId, gameId, null, null, [], null,
            new EngineError(EngineErrorCodes.InvitationNotPending, "answer", disposition))));

        ClientWithdrawalResult result = await client.WithdrawInvitationAsync(
            new ClientSession("table", "capability"), 1, TestContext.Current.CancellationToken);

        Assert.Equal(ClientMutationDisposition.Uncertain, result.Disposition);
        Assert.False(result.NoLongerPending);
    }

    private sealed class ThrowingTransport(Exception failure) : IEngineTransport
    {
        public ValueTask<EngineResponse> ExchangeAsync(EngineRequest request, CancellationToken cancellationToken = default) =>
            ValueTask.FromException<EngineResponse>(failure);
    }

    private sealed class AnsweringTransport(Func<EngineRequest, EngineResponse> answer) : IEngineTransport
    {
        public ValueTask<EngineResponse> ExchangeAsync(EngineRequest request, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(answer(request));
    }
}
