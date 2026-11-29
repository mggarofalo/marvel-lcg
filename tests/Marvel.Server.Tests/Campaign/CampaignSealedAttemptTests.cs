using System.Collections.Immutable;
using Marvel.Protocol;
using Marvel.Rules.Campaign;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Xunit;
namespace Marvel.Server.Tests;

/// <summary>An attempt whose result the campaign already recorded accepts no further game decision.</summary>
public sealed class CampaignSealedAttemptTests
{
    // The synthetic inspection reports a loss while the game still asks for a
    // decision. The real engine asks nothing once a game is over, so this
    // fixture is the only way to hold an open prompt on a sealed attempt.
    private static readonly CampaignGameProgress Lost = new([], [], new CampaignAttemptOutcome(
        Won: false,
        [new CampaignSeatOutcome(0, Defeated: true, HeroForm: true, RemainingHitPoints: 0,
            BaseHitPoints: 10, EngagedWithEnemy: false, RescuedAllies: [])],
        ExperimentalWeapons: [], DelayCounters: 0, HydraPrisonInPlay: false, ImprisonedAllyFaces: []));

    [Fact]
    public void AnAttemptStillPlayingMayUndoBackToItsCampaignProof()
    {
        var host = new CampaignHost(new SyntheticCampaignFactory(), new MemoryCampaignStore(), new MemorySessionStore());
        var created = host.Exchange(CampaignHostTests.Create());
        var opened = host.Exchange(CampaignHostTests.Command(created, "start", 0) with { Entry = EntryClaim.Create() });
        var keep = Assert.Single(Assert.IsType<Prompt>(opened.Prompt).Affordances);
        var kept = host.Exchange(EngineRequest.ResolveGame(
            "keep", opened.GameId, opened.Capability!, new Decision(keep.Id, []), opened.Revision));
        Assert.Contains(0, kept.History!.Undo);

        var undone = host.Exchange(EngineRequest.UndoGame("undo", opened.GameId, opened.Capability!, 0, kept.Revision));

        Assert.Null(undone.Error);
        Assert.Equal(0, undone.History!.Cursor);
    }

    [Fact]
    public void ASeatMayStillJoinASealedAttemptToSeeItsTable()
    {
        var factory = new SyntheticCampaignFactory
        {
            Inspection = game => game.Pending?.Player == 1 ? LostTogether : new([], [], null),
        };
        var host = new CampaignHost(factory, new MemoryCampaignStore(), new MemorySessionStore(),
            new Marvel.View.RestrictedVisibilityPolicy(0));
        var created = host.Exchange(CampaignHostTests.Create() with { Campaign = new("create")
        {
            Product = "synthetic", Seed = 42, Heroes = ["spider_man", "captain_marvel"], Decks = [new([]), new([])],
        } });
        Assert.Null(created.Error);
        var opened = host.Exchange(CampaignHostTests.Command(created, "start", 0) with { Entry = EntryClaim.Create() });
        Assert.Null(opened.Error);
        var keep = Assert.Single(Assert.IsType<Prompt>(opened.Prompt).Affordances);
        var kept = host.Exchange(EngineRequest.ResolveGame(
            "keep", opened.GameId, opened.Capability!, new Decision(keep.Id, []), opened.Revision));
        Assert.Null(kept.Error);
        Assert.Equal("campaign_attempt_sealed", host.Exchange(EngineRequest.ResolveGame(
            "after-loss", opened.GameId, opened.Capability!, new Decision(keep.Id, []), kept.Revision)).Error?.Code);

        var attached = host.Exchange(EngineRequest.AttachGame(
            "attach", opened.GameId, Assert.Single(opened.Invitations!).Invitation));

        Assert.Null(attached.Error);
    }

    private static readonly CampaignGameProgress LostTogether = new([], [], new CampaignAttemptOutcome(
        Won: false,
        [Defeated(0), Defeated(1)],
        ExperimentalWeapons: [], DelayCounters: 0, HydraPrisonInPlay: false, ImprisonedAllyFaces: []));

    private static CampaignSeatOutcome Defeated(int seat) => new(seat, Defeated: true, HeroForm: true,
        RemainingHitPoints: 0, BaseHitPoints: 10, EngagedWithEnemy: false, RescuedAllies: []);

    [Fact]
    public void ASealedAttemptRefusesADecisionAndStillShowsItsTable()
    {
        var factory = new SyntheticCampaignFactory
        {
            Inspection = game => game.Phase == GamePhase.PlayerTurn ? Lost : new([], [], null),
        };
        var host = new CampaignHost(factory, new MemoryCampaignStore(), new MemorySessionStore());
        var created = host.Exchange(CampaignHostTests.Create());
        var opened = host.Exchange(CampaignHostTests.Command(created, "start", 0) with { Entry = EntryClaim.Create() });
        Assert.Null(opened.Error);
        var keep = Assert.Single(Assert.IsType<Prompt>(opened.Prompt).Affordances);
        var kept = host.Exchange(EngineRequest.ResolveGame(
            "keep", opened.GameId, opened.Capability!, new Decision(keep.Id, []), opened.Revision));
        Assert.Null(kept.Error);
        Affordance changeForm = Assert.Single(Assert.IsType<Prompt>(kept.Prompt).Affordances,
            option => option.Verb == Game.ChangeForm);

        var refused = host.Exchange(EngineRequest.ResolveGame(
            "change-form", opened.GameId, opened.Capability!, new Decision(changeForm.Id, []), kept.Revision));

        Assert.Equal("campaign_attempt_sealed", refused.Error?.Code);
        Assert.Equal(EngineFailureDisposition.Rejected, refused.Error?.Disposition);
        var synced = host.Exchange(EngineRequest.SyncGame("sync", opened.GameId, opened.Capability!));
        Assert.Null(synced.Error);
        Assert.Equal(kept.Revision, synced.Revision);
        Assert.Null(host.Exchange(EngineRequest.CloseGame(
            "leave", opened.GameId, opened.Capability!, synced.Revision)).Error);
    }
}
