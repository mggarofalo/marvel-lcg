using Marvel.Protocol;
using Marvel.View;
using Xunit;

namespace Marvel.Server.Tests;

/// <summary>A table's owner withdraws one pending seat invitation without closing the table.</summary>
public sealed class WithdrawInvitationTests
{
    private static readonly DatasetGameFactory Factory =
        DatasetGameFactory.Load(Marvel.Tests.RepositoryPaths.Root);

    private static readonly GameSpecification TwoSeats =
        new("rhino", ["spider_man", "captain_marvel"], [], Seed: 7);

    private static readonly GameSpecification ThreeSeats =
        new("rhino", ["spider_man", "captain_marvel", "she_hulk"], [], Seed: 7);

    private static EngineHost Restricted(ISessionStore? store = null) =>
        new(Factory, visibility: new RestrictedVisibilityPolicy(0), store: store);

    private static string InvitationTo(EngineResponse opened, int seat) =>
        Assert.Single(opened.Invitations!, invitation => invitation.Seat == seat).Invitation;

    [Fact]
    public void AWithdrawnInvitationAttachesNowhereAndTheTablePlaysOn()
    {
        EngineHost host = Restricted();
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", TwoSeats));

        EngineResponse withdrawn = host.Exchange(
            EngineRequest.WithdrawInvitation("withdraw", "table", opened.Capability!, 1));
        EngineResponse attach = host.Exchange(EngineRequest.AttachGame("attach", "table", InvitationTo(opened, 1)));
        EngineResponse again = host.Exchange(
            EngineRequest.WithdrawInvitation("again", "table", opened.Capability!, 1));

        Assert.Null(withdrawn.Error);
        Assert.Equal("table", withdrawn.GameId);
        Assert.Equal(EngineErrorCodes.SessionNotFound, attach.Error?.Code);
        Assert.Equal(EngineErrorCodes.InvitationNotPending, again.Error?.Code);
        Assert.Equal(EngineFailureDisposition.Rejected, again.Error?.Disposition);
        EngineResponse owner = host.Exchange(EngineRequest.SyncGame("sync", "table", opened.Capability!));
        Assert.Null(owner.Error);
        Assert.Equal(opened.Revision, owner.Revision);
    }

    [Fact]
    public void WithdrawingOneSeatLeavesTheOtherInvitationsRedeemable()
    {
        EngineHost host = Restricted();
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", ThreeSeats));

        Assert.Null(host.Exchange(EngineRequest.WithdrawInvitation("withdraw", "table", opened.Capability!, 2)).Error);

        Assert.Equal(EngineErrorCodes.SessionNotFound,
            host.Exchange(EngineRequest.AttachGame("third", "table", InvitationTo(opened, 2))).Error?.Code);
        Assert.Null(host.Exchange(EngineRequest.AttachGame("second", "table", InvitationTo(opened, 1))).Error);
    }

    [Fact]
    public void OnlyTheOwnerMayWithdrawAndARedeemedInvitationIsNotPending()
    {
        EngineHost host = Restricted();
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", ThreeSeats));
        EngineResponse seated = host.Exchange(EngineRequest.AttachGame("attach", "table", InvitationTo(opened, 1)));

        EngineResponse byGuest = host.Exchange(
            EngineRequest.WithdrawInvitation("guest", "table", seated.Capability!, 2));
        EngineResponse redeemed = host.Exchange(
            EngineRequest.WithdrawInvitation("redeemed", "table", opened.Capability!, 1));
        EngineResponse ownSeat = host.Exchange(
            EngineRequest.WithdrawInvitation("own", "table", opened.Capability!, 0));
        EngineResponse outside = host.Exchange(
            EngineRequest.WithdrawInvitation("outside", "table", opened.Capability!, 3));

        Assert.Equal("not_table_owner", byGuest.Error?.Code);
        Assert.Equal(EngineErrorCodes.InvitationNotPending, redeemed.Error?.Code);
        Assert.Equal(EngineErrorCodes.InvitationNotPending, ownSeat.Error?.Code);
        Assert.Equal(EngineErrorCodes.InvitationNotPending, outside.Error?.Code);
        Assert.Null(host.Exchange(EngineRequest.SyncGame("seated", "table", seated.Capability!)).Error);
        Assert.Null(host.Exchange(EngineRequest.AttachGame("third", "table", InvitationTo(opened, 2))).Error);
    }

    [Fact]
    public void AWithdrawalNeedsAWellFormedSeatAndAValidCapability()
    {
        EngineHost host = Restricted();
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", TwoSeats));
        EngineRequest withdraw = EngineRequest.WithdrawInvitation("withdraw", "table", opened.Capability!, 1);

        Assert.Equal("invalid_request", host.Exchange(withdraw with { Seat = null }).Error?.Code);
        Assert.Equal("invalid_request", host.Exchange(withdraw with { Seat = -1 }).Error?.Code);
        Assert.Equal("invalid_request", host.Exchange(withdraw with { ExpectedRevision = opened.Revision }).Error?.Code);
        Assert.Equal(EngineErrorCodes.SessionNotFound,
            host.Exchange(withdraw with { Capability = InvitationTo(opened, 1) }).Error?.Code);
        Assert.Equal(EngineErrorCodes.SessionNotFound,
            host.Exchange(withdraw with { GameId = "other" }).Error?.Code);
        Assert.Null(host.Exchange(EngineRequest.AttachGame("attach", "table", InvitationTo(opened, 1))).Error);
    }

    [Fact]
    public void AWithdrawalSurvivesRestart()
    {
        var store = new MemorySessionStore();
        EngineHost first = Restricted(store);
        EngineResponse opened = first.Exchange(EngineRequest.OpenGame("open", "table", ThreeSeats));
        Assert.Null(first.Exchange(EngineRequest.WithdrawInvitation("withdraw", "table", opened.Capability!, 1)).Error);

        EngineHost restarted = Restricted(store);

        Assert.Equal(EngineErrorCodes.SessionNotFound,
            restarted.Exchange(EngineRequest.AttachGame("withdrawn", "table", InvitationTo(opened, 1))).Error?.Code);
        Assert.Null(restarted.Exchange(EngineRequest.AttachGame("kept", "table", InvitationTo(opened, 2))).Error);
        Assert.Null(restarted.Exchange(EngineRequest.SyncGame("owner", "table", opened.Capability!)).Error);
    }

    [Fact]
    public void AWithdrawalThatCannotBeSavedLeavesTheInvitationPending()
    {
        var store = new SecondCommitFails(new MemorySessionStore());
        EngineHost host = Restricted(store);
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", TwoSeats));

        EngineResponse failed = host.Exchange(
            EngineRequest.WithdrawInvitation("withdraw", "table", opened.Capability!, 1));

        Assert.Equal(EngineErrorCodes.SaveFailed, failed.Error?.Code);
        Assert.Null(host.Exchange(EngineRequest.AttachGame("attach", "table", InvitationTo(opened, 1))).Error);
    }

    [Fact]
    public void ACampaignTableAnswersAWithdrawalLikeAnyOtherTable()
    {
        var host = new CampaignHost(new SyntheticCampaignFactory(), new MemoryCampaignStore(), new MemorySessionStore());
        var created = host.Exchange(CampaignHostTests.Create());
        var opened = host.Exchange(CampaignHostTests.Command(created, "start", 0) with { Entry = EntryClaim.Create() });

        EngineResponse withdrawn = host.Exchange(
            EngineRequest.WithdrawInvitation("withdraw", opened.GameId, opened.Capability!, 1));

        Assert.Equal(EngineErrorCodes.InvitationNotPending, withdrawn.Error?.Code);
    }

    [Fact]
    public void TheWireCarriesTheWithdrawnSeat()
    {
        EngineRequest request = EngineRequest.WithdrawInvitation("withdraw", "game", "capability", 2);

        EngineRequest again = EngineJson.ReadRequest(EngineJson.Write(request));

        Assert.Equal(EngineProtocol.Withdraw, again.Operation);
        Assert.Equal(2, again.Seat);
        Assert.Equal("capability", again.Capability);
        Assert.Null(again.ExpectedRevision);
        Assert.True(EngineOperations.Admits(again));
        Assert.Contains("\"seat\":2", System.Text.Encoding.UTF8.GetString(EngineJson.Write(request)), StringComparison.Ordinal);
    }

    private sealed class SecondCommitFails(ISessionStore inner) : ISessionStore
    {
        private int commits;
        public IReadOnlyList<StoredSession> Load() => inner.Load();
        public string? Commit(StoredSession session) => ++commits == 2
            ? throw new IOException("simulated interrupted write")
            : inner.Commit(session);
    }
}
