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
/// Synthetic contracts for the discards of a leaving card's attachments while an
/// interrupt waits for a discard from play. See <see cref="WouldBeDiscardedBoard"/>.
/// </summary>
public sealed class WouldBeDiscardedCascadeTests : CoreCardTestBase
{
    private const string Upgrade = "01092";
    // An encounter attachment with Victory 1.
    private const string VictoryAttachment = "32170";
    private const string SideScheme = "01107";
    private const string WebShooter = "01008";

    private static readonly string DiscardThenDraw = Action(
        """{"then":{"effect":{"discard":{"titled":"Mockingbird"}},"then":{"draw":{"player":"you","count":1}}}}""");
    private static readonly string ReturnThenDraw = Action(
        """{"then":{"effect":{"moveCard":{"card":{"titled":"Mockingbird"},"to":"ownerHand"}},"then":{"draw":{"player":"you","count":1}}}}""");
    private static readonly string DamageMinions = Action("""{"dealDamage":{"cards":{"select":{"kind":["minion"]}},"amount":9}}""");
    // Reads the discard of a card on another card, not of an ally or a minion.
    private const string OnlyUpgrades = """{"kind":["support","attachment"]}""";

    private static Card On(World world, string face, Card host, int owner = -1) =>
        world.CreateCard(face, world.AreaOf(DeckType.UpgradesArea, host.Area.PlayArea, host.ObjectId, owner));

    [Fact]
    [Rule("rr:triggering-condition.1")]
    [Rule("rr:leaves-play.2")]
    public void AForcedReplacementOfAHostAnswersItsAttachmentWhileItWaits()
    {
        // rr:leaves-play.2: "Discard each card attached to or tucked under that
        // card." The interrupt that moves the host out of play waits for its
        // attachment's discard, which is a second occurrence, and the same forced
        // ability answers it (rr:triggering-condition.1) before the host moves.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DiscardThenDraw });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);
        var upgrade = On(world, Upgrade, ally, 1);
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.RemovedArea, ally.Area.Type);
        Assert.Equal(DeckType.RemovedArea, upgrade.Area.Type);
        Assert.Equal([upgrade.ObjectId, ally.ObjectId], Departures(events, ally, upgrade));
        Assert.DoesNotContain(events, item => item is CardsMoved { Verb: "Discard" });
        Assert.Equal(hand + 1, world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void AnUnreplacedHostIsPlacedAfterEachAttachmentHasHadItsWindow()
    {
        // ruling:695437af4f9d0092: the attachments are discarded "simultaneously
        // with the card leaving play", so their discards become imminent only when
        // the host's own window has closed with the host still leaving. Engine
        // choice: attachments first, then the host, as an unobserved leaving does.
        var (world, runner) = Board(new() { [Owned] = Watcher("Interrupt", Remove), [ArcReactor] = DiscardThenDraw });
        InPlay(world, Owned, 1);
        var ally = Ally(world, 1);
        var upgrade = On(world, Second, ally);
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = new List<GameEvent>();
        var host = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal([ally.ObjectId], host.ContextCardIds);
        var attached = Assert.IsType<Prompt>(Answer(world, runner, host, Decision.Decline, events));
        Assert.Equal([upgrade.ObjectId], attached.ContextCardIds);
        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);
        Assert.Null(Answer(world, runner, attached, Decision.Decline, events));

        Assert.Equal(DeckType.EncounterDiscardPile, upgrade.Area.Type);
        Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
        Assert.Equal([upgrade.ObjectId, ally.ObjectId], Departures(events, ally, upgrade));
        Assert.Equal(hand + 1, world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void AnAttachmentIsNotOfferedBeforeItsHostIsCertainToLeave()
    {
        // The host's replacement takes it to its owner's hand. The attachment is
        // offered only then, as the host leaves, and may itself be replaced.
        var (world, runner) = Board(new() { [Owned] = Watcher("Interrupt", ToHand), [ArcReactor] = DiscardThenDraw });
        var watcher = InPlay(world, Owned, 1);
        var ally = Ally(world, 1);
        var upgrade = On(world, Upgrade, ally, 1);

        var events = new List<GameEvent>();
        var host = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal([ally.ObjectId], host.ContextCardIds);
        var use = Assert.Single(host.Affordances, offer => offer.AnchorId == watcher.ObjectId);
        var attached = Assert.IsType<Prompt>(Answer(world, runner, host, Decision.Take(use.Id), events));
        Assert.Equal([upgrade.ObjectId], attached.ContextCardIds);
        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);
        var again = Assert.Single(attached.Affordances, offer => offer.AnchorId == watcher.ObjectId);
        Assert.Null(Answer(world, runner, attached, Decision.Take(again.Id), events));

        Assert.Equal(DeckType.HandsArea, upgrade.Area.Type);
        Assert.Equal(DeckType.HandsArea, ally.Area.Type);
        Assert.Equal([upgrade.ObjectId, ally.ObjectId], Departures(events, ally, upgrade));
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void AHostNothingWatchesStillWaitsForItsWatchedAttachment()
    {
        // The interrupt reads upgrades only. The ally's own discard has no window
        // to answer, but its upgrade's discard does, and the ally is placed after it.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", Remove, OnlyUpgrades), [ArcReactor] = DiscardThenDraw,
        });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);
        var upgrade = On(world, Upgrade, ally, 1);
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.RemovedArea, upgrade.Area.Type);
        Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
        Assert.Equal([upgrade.ObjectId, ally.ObjectId], Departures(events, ally, upgrade));
        Assert.Equal(hand + 1, world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void AMoveOutOfPlayWaitsForTheDiscardOfAWatchedAttachment()
    {
        // No discard of the ally is attempted: it returns to a hand. Its upgrade is
        // discarded as it leaves (rr:leaves-play.2), behind its own window, and the
        // instruction then moves the ally and the text after "then" resolves once.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = ReturnThenDraw,
        });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);
        var upgrade = On(world, Upgrade, ally, 1);
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.RemovedArea, upgrade.Area.Type);
        Assert.Equal(DeckType.HandsArea, ally.Area.Type);
        Assert.Equal([upgrade.ObjectId, ally.ObjectId], Departures(events, ally, upgrade));
        Assert.Single(events, item => item is CardsMoved { Verb: "Return" });
        Assert.Equal(hand + 2, world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Rule("rr:discard.3")]
    [Rule("rr:damage.step.8")]
    public void ADefeatedMinionsAttachmentsAreOrderedAndEachIsAnswered(bool reversed)
    {
        // rr:leaves-play.2 discards every attachment by the one leaving, so the
        // owner's ordering for cards discarded together applies (rr:discard.3): the
        // first player orders encounter cards. The defeated minion is placed last.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove, OnlyUpgrades), [ArcReactor] = DamageMinions });
        InPlay(world, First, 0);
        var minion = KangTemporalFixture.Engaged(world, Minion, 1);
        Card[] attached = [On(world, Second, minion), On(world, Second, minion)];

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal(Question.Order, prompt.Asking);
        Assert.Equal(world.FirstPlayer, prompt.Player);
        Assert.Equal(attached.Select(card => card.ObjectId), prompt.ContextCardIds);
        Assert.Equal(DeckType.EngagedEnemiesArea, minion.Area.Type);
        int[] chosen = reversed ? [attached[1].ObjectId, attached[0].ObjectId] : [attached[0].ObjectId, attached[1].ObjectId];
        Assert.Null(Answer(world, runner, prompt, new Decision(Assert.Single(prompt.Affordances).Id, chosen), events));

        Assert.All(attached, card => Assert.Equal(DeckType.RemovedArea, card.Area.Type));
        Assert.Equal(DeckType.EncounterDiscardPile, minion.Area.Type);
        Assert.Equal([.. chosen, minion.ObjectId], Departures(events, [.. attached, minion]));
        Assert.Single(events, item => item is CardsMoved { Verb: "Defeat" } moved && Moves(moved, minion));
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:damage.step.8")]
    public void ADefeatedMinionRedirectedWithItsAttachments()
    {
        // The forced interrupt takes the minion and, while it waits, each attachment.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DamageMinions });
        InPlay(world, First, 0);
        var minion = KangTemporalFixture.Engaged(world, Minion, 1);
        Card[] attached = [On(world, Second, minion), On(world, Second, minion)];

        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal(Question.Order, prompt.Asking);
        int[] chosen = [attached[1].ObjectId, attached[0].ObjectId];
        Assert.Null(Answer(world, runner, prompt, new Decision(Assert.Single(prompt.Affordances).Id, chosen), events));

        Assert.All(attached, card => Assert.Equal(DeckType.RemovedArea, card.Area.Type));
        Assert.Equal(DeckType.RemovedArea, minion.Area.Type);
        Assert.Equal([.. chosen, minion.ObjectId], Departures(events, [.. attached, minion]));
        Assert.DoesNotContain(events, item => item is CardsMoved { Verb: "Defeat" or "Discard" });
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:would.1")]
    public void AnAttachmentThatWatchesItsHostActsOnTheHostsDiscard()
    {
        // The interrupt sits on the attachment and reads its host's discard. The
        // host's window comes first, so the attachment is still there to answer it;
        // it then leaves with the host, and nothing waits for its own discard.
        var (world, runner) = Board(new()
        {
            [Second] = Watcher("ForcedInterrupt",
                """{"moveCard":{"card":"trigger.subject","to":"encounterDeck","position":"shuffled"}}""", "\"attachedTo\""),
            [ArcReactor] = DamageMinions,
        });
        var minion = KangTemporalFixture.Engaged(world, Minion, 1);
        var attached = On(world, Second, minion);

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.EncounterDeck, minion.Area.Type);
        Assert.Equal(DeckType.EncounterDiscardPile, attached.Area.Type);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void ACardBeneathALeavingHostIsNotDiscardedFromPlay()
    {
        // ruling:b8195014e0f961b8: cards beneath a card that leaves play "weren't
        // 'discarded from play'". Nothing answers that discard, and the card goes to
        // its owner's pile while the host is redirected.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DiscardThenDraw });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);
        var beneath = world.CreateCard(Mockingbird, world.Seats[1].Hand);
        BeneathCards.Place(world, beneath, ally, faceUp: true, "test", []);

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.RemovedArea, ally.Area.Type);
        Assert.Equal(DeckType.DiscardPile, beneath.Area.Type);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:victory-x")]
    public void AVictoryAttachmentLeavesForTheVictoryDisplayBeforeItsHostsWindow()
    {
        // rr:victory-x: "place it in the victory display instead of its owner's
        // discard pile". No discard of it is attempted, so nothing answers one; the
        // defeated host's own discard is still answered.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove), [ArcReactor] = DamageMinions });
        InPlay(world, First, 0);
        var minion = KangTemporalFixture.Engaged(world, Minion, 1);
        var victory = On(world, VictoryAttachment, minion);

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.VictoryDisplay, victory.Area.Type);
        Assert.Equal(DeckType.RemovedArea, minion.Area.Type);
        Assert.Equal([victory.ObjectId, minion.ObjectId], Departures(events, victory, minion));
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:interrupt.3.1")]
    public void ALeavingThatCannotWaitRaisesBeforeAnythingMoves()
    {
        // The entry that cannot wait raises for a watched attachment as it does for
        // a watched card, and leaves the board as it found it.
        var (world, _) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove, OnlyUpgrades) });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);
        On(world, Second, ally);
        On(world, Upgrade, ally, 1);
        string before = world.Digest().Canonical();

        var discarded = Assert.Throws<RulesNotImplementedException>(() => Discard.Card(world, ally, "test", []));
        var left = Assert.Throws<RulesNotImplementedException>(() => Discard.Attachments(world, ally, "test", []));

        Assert.Contains("a card attached to it", discarded.Message, StringComparison.Ordinal);
        Assert.Contains("would leave play", left.Message, StringComparison.Ordinal);
        Assert.Equal(before, world.Digest().Canonical());
    }

    [Fact]
    [Rule("rr:triggering-condition.1")]
    public void AHostDiscardedAgainWhileItsAttachmentIsAnsweredGetsNoSecondWindow()
    {
        // The host's window has closed and it waits for its attachment. An interrupt
        // to the attachment's discard discards the host again: one copy's discard is
        // one condition (rr:triggering-condition.1), so it is discarded there and
        // then with what is on it, and the optional interrupt is not offered twice.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", """{"discard":{"titled":"Mockingbird"}}""", OnlyUpgrades),
            [Owned] = Watcher("Interrupt", Remove),
            [ArcReactor] = DiscardThenDraw,
        });
        InPlay(world, First, 0);
        InPlay(world, Owned, 1);
        var ally = Ally(world, 1);
        var attached = On(world, Second, ally);
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = new List<GameEvent>();
        var host = Assert.IsType<Prompt>(Start(world, runner, events));
        Assert.Equal([ally.ObjectId], host.ContextCardIds);
        Assert.Null(Answer(world, runner, host, Decision.Decline, events));

        Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
        Assert.Equal(DeckType.EncounterDiscardPile, attached.Area.Type);
        Assert.Equal([attached.ObjectId, ally.ObjectId], Departures(events, ally, attached));
        Assert.Equal(hand + 1, world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:discard.3")]
    public void ACardThatLeftBeforeTheOrderingStillCompletesItsPartOfTheReceipt()
    {
        // The ordering asks only about cards still about to be discarded. A card of
        // the instruction that is no longer that copy keeps its step, so the receipt
        // the instructing ability waits for is complete once the others are taken.
        var (world, runner) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove) });
        InPlay(world, First, 0);
        Card[] allies = [Ally(world, 1), Ally(world, 1), Ally(world, 1)];
        PendingDiscard[] pendings =
        [
            new(allies[0].ObjectId, allies[0].Incarnation, "test", "Discard", null),
            new(allies[1].ObjectId, allies[1].Incarnation, "test", "Discard", null),
            new(allies[2].ObjectId, allies[2].Incarnation, "test", "Discard", null),
        ];
        var receipt = new EffectCompletion(1, pendings.Length);

        World.MoveToTop(allies[0], world.Seats[1].Hand);
        CardDiscarding.Schedule(world, pendings, receipt, continuation: null);
        var events = new List<GameEvent>();
        var prompt = Assert.IsType<Prompt>(Sequence.Work(world, world.Facts, runner, events));
        var order = Assert.Single(prompt.Affordances);
        Assert.Equal([allies[1].ObjectId, allies[2].ObjectId], order.Targets!.Legal);
        Assert.Null(Answer(world, runner, prompt, new Decision(order.Id, [allies[2].ObjectId, allies[1].ObjectId]), events));

        Assert.True(receipt.IsComplete);
        Assert.Equal(3, receipt.Applied);
        Assert.Equal(DeckType.HandsArea, allies[0].Area.Type);
        Assert.Equal([allies[2].ObjectId, allies[1].ObjectId], Departures(events, allies));
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:discard.3")]
    public void SeveralWatchedSideSchemesDefeatedTogetherRaise()
    {
        // rr:discard.3 names nobody to order cards that reach the pile together.
        // Side schemes defeated by one removal are not yet put to that ordering.
        var (world, _) = Board(new() { [First] = Watcher("ForcedInterrupt", Remove) });
        InPlay(world, First, 0);
        Card[] schemes =
        [
            world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea)),
            world.CreateCard(SideScheme, world.AreaOf(DeckType.SideSchemesArea)),
        ];
        foreach (var scheme in schemes) scheme.PlaceTokens("k_threat", 1);
        var joined = new Marvel.Rules.Timing.Occurrence(1, "WhenActionTriggered");

        var raised = Assert.Throws<RulesNotImplementedException>(() => ThreatBatchRemoval.Remove(
            world, world.ThreatAbilities, [.. schemes.Select(scheme => new ThreatRemovalRequest(scheme, 1, "test", "Thwart") { RecordDefeatOn = joined })], []));

        Assert.Contains("several side schemes defeated together", raised.Message, StringComparison.Ordinal);
    }

    [Fact]
    [Rule("rr:uses-x-type")]
    public void CountersSpentToPreventDamageFromAWatchedUsesCardRaise()
    {
        // rr:uses-x-type discards a card that loses its last counter. Spent inside a
        // damage interrupt, that discard has no way to wait for its own window yet.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", Remove),
            [WebShooter] = """
                [{"trigger":{"event":"WhenDamageWouldBeDealt","damage":"taken","timing":"ForcedInterrupt","target":{"kind":"ally"}},
                  "effect":{"preventDamageWithCounters":{"card":"this","counter":"web"}}}]
                """,
            [ArcReactor] = Action("""{"dealDamage":{"cards":{"select":{"kind":["ally"]}},"amount":1}}"""),
        });
        InPlay(world, First, 0);
        Ally(world, 1);
        InPlay(world, WebShooter, 1).PlaceTokens("c_web", 1);

        var raised = Assert.Throws<RulesNotImplementedException>(() => Start(world, runner, []));

        Assert.Contains("would be discarded from play", raised.Message, StringComparison.Ordinal);
    }

    [Fact]
    [Rule("rr:leaves-play.2")]
    public void ACardStoredBeneathAnotherWaitsForItsWatchedAttachment()
    {
        // Storing a card from play beneath another takes it out of play
        // (rr:in-play-and-out-of-play.10), so its attachment is discarded first,
        // behind its window, and the instruction then stores the card.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", Remove),
            [ArcReactor] = Action("""{"storeBeneath":{"cards":{"select":{"kind":"ally","controller":"you"}},"host":"this","faceUp":"true"}}"""),
        });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);
        var upgrade = On(world, Upgrade, ally, 1);

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.RemovedArea, upgrade.Area.Type);
        Assert.Equal(DeckType.BeneathCardsArea, ally.Area.Type);
        Assert.Equal([upgrade.ObjectId, ally.ObjectId], Departures(events, ally, upgrade));
        Assert.False(world.Agenda.IsBusy);
    }

    [Fact]
    [Rule("rr:triggering-condition.1")]
    public void AHostDiscardedAgainInsideItsOwnWindowWithAWatchedAttachmentRaises()
    {
        // The repeated discard happens there and then and cannot wait for the
        // attachment's window.
        var (world, runner) = Board(new()
        {
            [First] = Watcher("ForcedInterrupt", """{"discard":{"titled":"Mockingbird"}}"""), [ArcReactor] = DiscardThenDraw,
        });
        InPlay(world, First, 0);
        var ally = Ally(world, 1);
        On(world, Second, ally);

        var raised = Assert.Throws<RulesNotImplementedException>(() => Start(world, runner, []));

        Assert.Contains("would leave play", raised.Message, StringComparison.Ordinal);
        Assert.Equal(DeckType.AlliesArea, ally.Area.Type);
    }
}
