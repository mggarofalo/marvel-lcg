using Marvel.Protocol;
using Marvel.View;
using Xunit;

namespace Marvel.Server.Tests;

/// <summary>A table's owner learns which seats' invitations are still pending; nobody else does.</summary>
public sealed class PendingInvitationsTests
{
    private static readonly DatasetGameFactory Factory =
        DatasetGameFactory.Load(Marvel.Tests.RepositoryPaths.Root);

    private static readonly GameSpecification ThreeSeats =
        new("rhino", ["spider_man", "captain_marvel", "she_hulk"], [], Seed: 7);

    private static EngineHost Restricted() => new(Factory, visibility: new RestrictedVisibilityPolicy(0));

    private static string InvitationTo(EngineResponse opened, int seat) =>
        Assert.Single(opened.Invitations!, invitation => invitation.Seat == seat).Invitation;

    private static IReadOnlyList<int>? Pending(EngineHost host, string capability) =>
        host.Exchange(EngineRequest.ReadInvitations("read", "table", capability)).PendingInvitations;

    [Fact]
    public void TheOwnersPendingSeatsShrinkAsSeatsJoinOrAreWithdrawn()
    {
        EngineHost host = Restricted();
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", ThreeSeats));
        Assert.Equal([1, 2], opened.PendingInvitations);
        Assert.Equal([1, 2], Pending(host, opened.Capability!));

        EngineResponse seated = host.Exchange(EngineRequest.AttachGame("attach", "table", InvitationTo(opened, 1)));
        Assert.Equal([2], Pending(host, opened.Capability!));
        Assert.Equal([2], host.Exchange(EngineRequest.SyncGame("sync", "table", opened.Capability!)).PendingInvitations);

        EngineResponse withdrawn = host.Exchange(
            EngineRequest.WithdrawInvitation("withdraw", "table", opened.Capability!, 2));
        Assert.Equal([], withdrawn.PendingInvitations);
        Assert.Equal([], Pending(host, opened.Capability!));
        Assert.Null(seated.PendingInvitations);
    }

    [Fact]
    public void ASeatedGuestIsToldNothingAboutInvitations()
    {
        EngineHost host = Restricted();
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", ThreeSeats));
        EngineResponse seated = host.Exchange(EngineRequest.AttachGame("attach", "table", InvitationTo(opened, 1)));

        EngineResponse read = host.Exchange(EngineRequest.ReadInvitations("read", "table", seated.Capability!));
        EngineResponse synced = host.Exchange(EngineRequest.SyncGame("sync", "table", seated.Capability!));

        Assert.Equal("not_table_owner", read.Error?.Code);
        Assert.Null(read.PendingInvitations);
        Assert.Null(synced.Error);
        Assert.Null(synced.PendingInvitations);
    }

    [Fact]
    public void AnInvitationsReadCarriesNoTableAndNeedsTheOwnersAuthority()
    {
        EngineHost host = Restricted();
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", ThreeSeats));
        EngineRequest read = EngineRequest.ReadInvitations("read", "table", opened.Capability!);

        EngineResponse answered = host.Exchange(read);

        Assert.Null(answered.Error);
        Assert.Null(answered.World);
        Assert.Null(answered.Prompt);
        Assert.Null(answered.Invitations);
        Assert.Equal("invalid_request", host.Exchange(read with { Seat = 1 }).Error?.Code);
        Assert.Equal(EngineErrorCodes.SessionNotFound,
            host.Exchange(read with { Capability = InvitationTo(opened, 1) }).Error?.Code);
        Assert.Null(host.Exchange(read with { Capability = InvitationTo(opened, 1) }).PendingInvitations);
    }

    [Fact]
    public void AnOwnersDecisionCarriesThePendingSeatsAndARefusalDoesNot()
    {
        EngineHost host = Restricted();
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "table", ThreeSeats));
        var keep = Assert.Single(Assert.IsType<Marvel.Rules.Prompts.Prompt>(opened.Prompt).Affordances);

        EngineResponse resolved = host.Exchange(EngineRequest.ResolveGame(
            "keep", "table", opened.Capability!, new Marvel.Rules.Play.Decision(keep.Id, []), opened.Revision));
        EngineResponse stale = host.Exchange(EngineRequest.ResolveGame(
            "stale", "table", opened.Capability!, new Marvel.Rules.Play.Decision(keep.Id, []), opened.Revision));

        Assert.Equal([1, 2], resolved.PendingInvitations);
        Assert.NotNull(stale.Error);
        Assert.Null(stale.PendingInvitations);
    }

    [Fact]
    public void TheWireCarriesThePendingSeats()
    {
        var response = new EngineResponse(EngineProtocol.Version, "read", "table", null, null, [])
        {
            PendingInvitations = [1, 3],
        };

        EngineResponse again = EngineJson.ReadResponse(EngineJson.Write(response));

        Assert.Equal([1, 3], again.PendingInvitations);
        Assert.Equal(EngineProtocol.Invitations,
            EngineJson.ReadRequest(EngineJson.Write(EngineRequest.ReadInvitations("r", "g", "c"))).Operation);
    }
}
