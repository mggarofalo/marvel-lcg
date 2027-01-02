using System.Text.Json.Nodes;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// Synthetic contracts for the would-be-discarded interrupt window. Media Coverage
/// (02049), All Tied Up (02048) and a player card (01092) have their abilities
/// replaced by interrupts to a discard from play, and Arc Reactor (01035) has its
/// action replaced by the instruction under test. No printed card is claimed and no played scenario.
/// </summary>
public sealed class WouldBeDiscardedWindowTests : CoreCardTestBase
{
    private const string First = "02049";
    private const string Second = "02048";
    // A player card, so its optional interrupt is its controller's alone.
    private const string Owned = "01092";
    private const string ArcReactor = "01035";
    private const string Mockingbird = "01083";
    private const string Minion = "01101";
    private const string SideScheme = "01107";

    private static string Watcher(string timing, string effect) => $$"""
        [{"trigger":{"event":"WhenCardWouldBeDiscardedFromPlay","timing":"{{timing}}","would":true},
          "effect":{{effect}}}]
        """;

    private const string Remove = """{"moveCard":{"card":"trigger.subject","to":"removedFromGame"}}""";
    private const string ToHand = """{"moveCard":{"card":"trigger.subject","to":"ownerHand"}}""";

    // "Action: Discard Mockingbird. Then draw 1 card."
    private const string DiscardThenDraw = """
        [{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
          "effect":{"then":{"effect":{"discard":{"titled":"Mockingbird"}},"then":{"draw":{"player":"you","count":1}}}}}]
        """;

    // "Action: Deal 9 damage to each minion."
    private const string DamageMinions = """
        [{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
          "effect":{"dealDamage":{"cards":{"select":{"kind":["minion"]}},"amount":9}}}]
        """;

    [Fact]
    [Rule("rr:interrupt.3.1")]
    [Rule("rr:replacement-effect.1")]
    public void AForcedReplacementMovesTheCardAndTheDiscardDoesNotHappen()
    {
        // rr:interrupt.3.1: a "would" interrupt resolves "before its triggering
        // condition initiates". rr:replacement-effect.1: "the original effect is
        // treated as if it did not occur". ruling:9abcb89111e37613: the discard was
        // still attempted, so the text after "then" resolves.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DiscardThenDraw });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = Act(world, runner);

        Assert.Equal(DeckType.RemovedArea, ally.Area.Type);
        Assert.DoesNotContain(events, item => item is CardsMoved { Verb: "Discard" } moved && Moves(moved, ally));
        Assert.Equal(hand + 1, world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:discard")]
    public void ADiscardNothingWaitsForIsTheSameWithTheConditionInTheBook()
    {
        // Engine choice: the window is a step only when an ability waits. A watcher
        // that is not in play waits for nothing, so the game is the one without it.
        string Play(Dictionary<string, string> rows)
        {
            var (world, runner) = Board(rows);
            world.CreateCard(First, world.AreaOf(DeckType.EncounterDeck));
            var ally = Ally(world, 1);
            var events = Act(world, runner);
            Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
            return string.Join("\n", events.Select(item => System.Text.Json.JsonSerializer.Serialize(item, item.GetType())))
                + world.Digest().Canonical();
        }

        Assert.Equal(
            Play(new() { [ArcReactor] = DiscardThenDraw }),
            Play(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DiscardThenDraw }));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:interrupt.5")]
    public void AnOptionalReplacementIsOfferedAndTheDiscardFollowsADecline(bool take)
    {
        // rr:interrupt.5: an interrupt opportunity is offered and may be passed.
        // Declined, the card is discarded as instructed; taken, it is moved instead.
        var (world, runner) = Board(new() { [Owned] = Watcher("Interrupt", ToHand), [ArcReactor] = DiscardThenDraw });
        var watcher = InPlay(world, Owned, 1);
        var ally = Ally(world, 1);

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal(Question.Opportunity, prompt.Asking);
        Assert.Equal(1, prompt.Player);
        Assert.True(prompt.Cancellable);
        Assert.Equal([ally.ObjectId], prompt.ContextCardIds);
        Assert.Contains("would be discarded", prompt.DisplayQuestion, StringComparison.Ordinal);
        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);
        Sequence.Answer(world, world.Facts, runner, prompt,
            take ? Decision.Take(Assert.Single(prompt.Affordances, item => item.AnchorId == watcher.ObjectId).Id) : Decision.Decline,
            events);
        Assert.Null(Sequence.Work(world, world.Facts, runner, events));

        Assert.Equal(take ? DeckType.HandsArea : DeckType.DiscardPile, ally.Area.Type);
        Assert.Equal(!take, events.Any(item => item is CardsMoved { Verb: "Discard" } moved && Moves(moved, ally)));
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:forced.4")]
    public void AForcedReplacementResolvesFirstAndTheOptionalOneIsNotOffered()
    {
        // rr:forced.4: forced abilities take priority over optional ones to the same
        // condition. Derived, not ruled: once the forced one has moved the card the
        // discard "is no longer imminent" (rr:replacement-effect.1), so the optional
        // interrupt has nothing to answer.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", Remove), [Owned] = Watcher("Interrupt", ToHand),
            [ArcReactor] = DiscardThenDraw,
        });
        InPlay(world, First, 0);
        InPlay(world, Owned, 1);
        var ally = Ally(world, 1);

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.RemovedArea, ally.Area.Type);
    }

    [Theory]
    [InlineData(First, DeckType.RemovedArea)]
    [InlineData(Second, DeckType.HandsArea)]
    [Rule("rr:forced.5")]
    public void TwoForcedReplacementsAreOrderedByTheFirstPlayerAndTheFirstEndsTheWindow(string chosen, DeckType ends)
    {
        // rr:forced.5: "the first player determines the order in which the abilities
        // initiate, regardless of who controls the cards bearing those abilities".
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", Remove), [Second] = Watcher("ForcedInterrupt", ToHand),
            [ArcReactor] = DiscardThenDraw,
        });
        var cards = new Dictionary<string, Card> { [First] = InPlay(world, First, 1), [Second] = InPlay(world, Second, 1) };
        var ally = Ally(world, 1);

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal(Question.Order, prompt.Asking);
        Assert.Equal(world.FirstPlayer, prompt.Player);
        Sequence.Answer(world, world.Facts, runner, prompt,
            Decision.Take(Assert.Single(prompt.Affordances, item => item.AnchorId == cards[chosen].ObjectId).Id), events);
        Assert.Null(Sequence.Work(world, world.Facts, runner, events));

        Assert.Equal(ends, ally.Area.Type);
    }

    [Fact]
    [Rule("rr:triggering-condition.1")]
    public void AnInterruptThatDiscardsTheCardAgainDiscardsItOnceWithNoSecondWindow()
    {
        // Engine choice resting on rr:triggering-condition.1: one copy's discard is
        // one condition. The interrupt's own discard of that copy commits at once,
        // and the step it interrupted then finds the copy gone.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", """{"discard":"trigger.subject"}"""), [ArcReactor] = DiscardThenDraw,
        });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);

        var events = Act(world, runner);

        Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
        Assert.Single(events, item => item is CardsMoved moved && Moves(moved, ally));
    }

    [Fact]
    [Rule("rr:damage.step.8")]
    public void ADefeatedMinionIsRedirectedAndItsDefeatStillHappened()
    {
        // rr:damage.step.8 discards the defeated card; the interrupt replaces that
        // discard. The defeat is recorded at step 7, before the discard is attempted
        // (ruling:91af48d6b34ac91f), so "after [it] is defeated" still resolves.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", Remove),
            [Owned] = """
                [{"trigger":{"event":"WhenCardDefeated","timing":"ForcedResponse"},
                  "effect":{"draw":{"player":"you","count":1}}}]
                """,
            [ArcReactor] = DamageMinions,
        });
        InPlay(world, First, 0);
        InPlay(world, Owned, 1);
        var minion = KangTemporalFixture.Engaged(world, Minion, 1);
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = Act(world, runner);

        Assert.Equal(DeckType.RemovedArea, minion.Area.Type);
        Assert.DoesNotContain(events, item => item is CardsMoved { Verb: "Defeat" });
        Assert.Equal(hand + 1, world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:damage.step.8")]
    public void ADefeatedMinionNothingReplacesIsDiscardedAsADefeat()
    {
        var (world, runner) = Board(new() { [Owned] = Watcher("Interrupt", Remove), [ArcReactor] = DamageMinions });
        InPlay(world, Owned, 1);
        var minion = KangTemporalFixture.Engaged(world, Minion, 1);

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Contains("because it was defeated", prompt.Description, StringComparison.Ordinal);
        Sequence.Answer(world, world.Facts, runner, prompt, Decision.Decline, events);
        Assert.Null(Sequence.Work(world, world.Facts, runner, events));

        Assert.Equal(DeckType.EncounterDiscardPile, minion.Area.Type);
        Assert.Single(events, item => item is CardsMoved { Verb: "Defeat" } moved && Moves(moved, minion));
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:damage.step.8")]
    public void MinionsDefeatedTogetherEachGetTheirOwnWindow()
    {
        // One instruction defeats two minions. Each discard is its own occurrence
        // (rr:triggering-condition.1), and the interrupt answers each.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DamageMinions });
        InPlay(world, First, 0);
        Card[] minions = [KangTemporalFixture.Engaged(world, Minion, 1), KangTemporalFixture.Engaged(world, Minion, 0)];

        var events = Act(world, runner);

        Assert.All(minions, minion => Assert.Equal(DeckType.RemovedArea, minion.Area.Type));
        Assert.DoesNotContain(events, item => item is CardsMoved { Verb: "Defeat" });
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:damage.step.7")]
    public void AMoveAtStepSevenPreEmptsTheWindow()
    {
        // ruling:1cedf0ba6674c7a4: a defeated card its own step-7 ability moves is
        // never discarded, so no discard is attempted and nothing answers one.
        var (world, runner) = Board(new()
        {
            [Minion] = """
                [{"trigger":{"event":"WhenCardDefeated","timing":"ForcedInterrupt","subject":"this"},
                  "effect":{"moveCard":{"card":"this","to":"removedFromGame"}}}]
                """,
            [Owned] = Watcher("ForcedInterrupt", """{"draw":{"player":"you","count":1}}"""),
            [ArcReactor] = DamageMinions,
        });
        InPlay(world, Owned, 1);
        var minion = KangTemporalFixture.Engaged(world, Minion, 1);
        int hand = world.Seats[1].Hand.Cards.Count;

        Act(world, runner);

        Assert.Equal(DeckType.RemovedArea, minion.Area.Type);
        Assert.Equal(hand, world.Seats[1].Hand.Cards.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Rule("rr:defeat.1")]
    public void ADefeatedSideSchemeWaitsForItsWindowOnlyWhenWatched(bool watched)
    {
        // rr:defeat.1 discards a defeated side scheme. Watched, the defeat reports
        // that it is waiting, and the discard follows the window.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove) });
        if (watched) InPlay(world, First, 0);
        var scheme = world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea));

        var events = new List<GameEvent>();
        var outcome = Defeat.Scheme(world, world.Facts, scheme, "test", events,
            recordOn: new Marvel.Rules.Timing.Occurrence(1, "WhenActionTriggered"));

        Assert.Equal(watched ? Damage.Outcome.Suspended : Damage.Outcome.Defeated, outcome);
        Assert.Equal(watched, DeckTypes.IsInPlay(scheme.Area.Type));
        Assert.Null(Sequence.Work(world, world.Facts, runner, events));
        Assert.Equal(watched ? DeckType.RemovedArea : DeckType.EncounterDiscardPile, scheme.Area.Type);
    }

    [Fact]
    [Rule("rr:discard")]
    public void ADiscardFromAHandOrADeckOpensNoWindow()
    {
        // ruling:6c77632d95782198: only a card placed into a discard pile from play
        // meets the condition. The entry that cannot wait does not raise for these.
        var (world, _) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove) });
        InPlay(world, First, 0);
        var inHand = world.CreateCard(Mockingbird, world.Seats[1].Hand);
        var inDeck = world.CreateCard(Mockingbird, world.Seats[1].Deck);
        world.CreateCard(Mockingbird, world.Seats[1].Deck);

        var events = new List<GameEvent>();
        Discard.Card(world, inHand, "test", events);
        Discard.Card(world, inDeck, "test", events);

        Assert.All(new[] { inHand, inDeck }, card => Assert.Equal(DeckType.DiscardPile, card.Area.Type));
    }

    [Fact]
    [Rule("rr:interrupt.3.1")]
    public void ADiscardThatCannotWaitRaisesWhenAnAbilityWaitsForIt()
    {
        // rr:interrupt.3.1 puts the interrupt before the discard. A caller that has
        // no way to wait raises by name and changes nothing.
        var (world, _) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove) });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);
        string before = world.Digest().Canonical();

        var raised = Assert.Throws<RulesNotImplementedException>(() => Discard.Card(world, ally, "test", []));

        Assert.Contains("would be discarded from play", raised.Message, StringComparison.Ordinal);
        Assert.Equal(before, world.Digest().Canonical());
    }

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void AHostWhoseAttachmentsDiscardIsWatchedRaises()
    {
        // rr:leaves-play.2: "Discard each card attached to or tucked under that
        // card." That discard is watched too and the leaving cannot wait for it.
        var (world, runner) = Board(new() { [Owned] = Watcher("Interrupt", ToHand), [ArcReactor] = DiscardThenDraw });
        InPlay(world, Owned, 1);
        var ally = Ally(world, 1);
        world.CreateCard(Second, world.AreaOf(DeckType.UpgradesArea, ally.Area.PlayArea, ally.ObjectId, ally.Area.CardOwner));

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Throws<RulesNotImplementedException>(() =>
        {
            Sequence.Answer(world, world.Facts, runner, prompt, Decision.Decline, events);
            Sequence.Work(world, world.Facts, runner, events);
        });
    }

    [Fact]
    [Rule("rr:replacement-effect.1")]
    public void CancellingTheDiscardRaises()
    {
        // No rule says what a discard replaced in place leaves behind.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", """{"cancelOccurrence":"trigger"}"""), [ArcReactor] = DiscardThenDraw,
        });
        InPlay(world, First, 0);
        Ally(world, 1);

        Assert.Throws<RulesNotImplementedException>(() => Act(world, runner));
    }

    [Theory]
    [InlineData("Response")]
    [InlineData("ForcedResponse")]
    [Rule("rr:interrupt.3.1")]
    public void TheConditionIsReadOnlyWithInterruptTiming(string timing)
    {
        var refused = Assert.Throws<AbilityException>(() => AbilityCatalog.Parse($$"""
            {"cards":[{"card":"{{First}}","abilities":{{Watcher(timing, Remove).Replace("\"would\":true", "\"would\":false", StringComparison.Ordinal)}}}]}
            """));
        Assert.Contains("requires interrupt timing", refused.Message, StringComparison.Ordinal);
    }

    private static bool Moves(CardsMoved moved, Card card) => moved.Cards.Any(landing => landing.Card == card.ObjectId);

    private static List<GameEvent> Act(World world, AbilityRunner runner)
    {
        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));
        return events;
    }

    // Player 1 uses the replaced Arc Reactor action; returns the first prompt, if any.
    private static Prompt? Start(World world, AbilityRunner runner, List<GameEvent> events)
    {
        var reactor = world.CreateCard(ArcReactor, world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(1), cardOwner: 1));
        var action = Assert.Single(runner.Actions(world, 1), ability => ability.Card == reactor.ObjectId);
        ActivityBatches.Append(events, runner.ExecuteAction(world, new PlayerAction(action, [], [])).Events);
        var work = new List<GameEvent>();
        var prompt = Sequence.Work(world, world.Facts, runner, work);
        ActivityBatches.Append(events, work);
        return prompt;
    }

    private static Card Ally(World world, int player) =>
        world.CreateCard(Mockingbird, world.AreaOf(DeckType.AlliesArea, PlayArea.Of(player), cardOwner: player));

    private static Card InPlay(World world, string face, int player) =>
        world.CreateCard(face, world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(player), cardOwner: player));

    private static (World World, AbilityRunner Runner) Board(Dictionary<string, string> rows)
    {
        var book = JsonNode.Parse(File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")))!;
        foreach (var (face, abilities) in rows)
            book["cards"]!.AsArray().Single(card => (string?)card!["card"] == face)!["abilities"] = JsonNode.Parse(abilities);
        var runner = new AbilityRunner(AbilityCatalog.Parse(book.ToJsonString()));
        var (world, _) = KangTemporalFixture.Board(players: 2, encounter: 2);
        world.Abilities = runner;
        return (world, runner);
    }
}
