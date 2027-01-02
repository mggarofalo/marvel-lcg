using Marvel.Rules;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;
using static Marvel.Content.Tests.Play.WouldBeDiscardedBoard;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// Synthetic contracts for side schemes one removal defeats together while an
/// interrupt waits for a discard from play. See <see cref="WouldBeDiscardedBoard"/>.
/// </summary>
public sealed class WouldBeDiscardedSideSchemeTests : CoreCardTestBase
{
    private const string SideScheme = "01107";
    private const string OtherSideScheme = "01108";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:discard.3")]
    public void TheFirstPlayerOrdersWatchedSideSchemesDefeatedTogether(bool reversed)
    {
        // rr:discard.3: "place those cards in the appropriate discard pile in any
        // order." Owner's choice: the first player orders encounter cards. Schemes
        // one removal defeats together are asked about once, before any is taken.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove) });
        InPlay(world, First, 0);
        Card[] schemes =
        [
            world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea)),
            world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea)),
        ];
        foreach (var scheme in schemes) scheme.PlaceTokens("k_threat", 1);
        var joined = new Marvel.Rules.Timing.Occurrence(1, "WhenActionTriggered");

        var events = new List<GameEvent>();
        ThreatBatchRemoval.Remove(world, world.ThreatAbilities,
            [.. schemes.Select(scheme => new ThreatRemovalRequest(scheme, 1, "test", "Thwart") { RecordDefeatOn = joined })], events);
        var prompt = Assert.IsType<Prompt>(Sequence.Work(world, world.Facts, runner, events));

        Assert.Equal("OrderDiscards", prompt.Trigger);
        Assert.Equal(world.FirstPlayer, prompt.Player);
        Assert.All(schemes, scheme => Assert.Equal(DeckType.SideSchemesArea, scheme.Area.Type));
        int[] chosen = reversed ? [schemes[1].ObjectId, schemes[0].ObjectId] : [schemes[0].ObjectId, schemes[1].ObjectId];
        Assert.Null(Answer(world, runner, prompt, new Decision(Assert.Single(prompt.Affordances).Id, chosen), events));

        Assert.Equal(chosen, Departures(events, schemes));
        Assert.All(schemes, scheme => Assert.Equal(DeckType.RemovedArea, scheme.Area.Type));
        Assert.DoesNotContain(events, item => item is CardsMoved { Verb: "Defeat" });
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:discard.3")]
    public void SideSchemesDefeatedTogetherStayTogetherWhenOnlyOneIsWatched()
    {
        // Engine choice: once an interrupt waits for one of the schemes, each has a
        // step, so the first player orders all of them. The one nothing answers is
        // discarded in its turn.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove, """{"title":"Breakin' & Takin'"}""") });
        InPlay(world, First, 0);
        Card[] schemes =
        [
            world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea)),
            world.CreateCard(OtherSideScheme, world.AreaOf(DeckType.SideSchemesArea)),
        ];
        Assert.NotEqual(world.Facts.Title(SideScheme), world.Facts.Title(OtherSideScheme));
        foreach (var scheme in schemes) scheme.PlaceTokens("k_threat", 1);
        var joined = new Marvel.Rules.Timing.Occurrence(1, "WhenActionTriggered");

        var events = new List<GameEvent>();
        ThreatBatchRemoval.Remove(world, world.ThreatAbilities,
            [.. schemes.Select(scheme => new ThreatRemovalRequest(scheme, 1, "test", "Thwart") { RecordDefeatOn = joined })], events);
        var prompt = Assert.IsType<Prompt>(Sequence.Work(world, world.Facts, runner, events));
        int[] chosen = [schemes[1].ObjectId, schemes[0].ObjectId];
        Assert.Null(Answer(world, runner, prompt, new Decision(Assert.Single(prompt.Affordances).Id, chosen), events));

        Assert.Equal(chosen, Departures(events, schemes));
        Assert.Equal(1, new[] { schemes[0].Area.Type, schemes[1].Area.Type }.Count(type => type == DeckType.RemovedArea));
        Assert.Equal(1, new[] { schemes[0].Area.Type, schemes[1].Area.Type }.Count(DeckTypes.IsDiscardPile));
        Assert.False(world.Agenda.IsBusy);
    }
}
