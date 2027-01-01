using Marvel.Tests;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Xunit;

namespace Marvel.Rules.Tests.Play;
public sealed class VillainPhaseBoostIconsAddToTheSchemeValueTests : VillainPhaseTestBase
{
    [Rule("rr:scheme-enemy-activation.step.2.c")]
    [Rule("rr:scheme-enemy-activation.step.3")]
    [Theory]
    // SCH 1, and a boost card worth nothing: the recorded round one, which is
    // why a resolve that ignored boost icons entirely passed every test.
    [InlineData(0, 1)]
    // SCH 1 plus one boost icon: the recorded round two, at 2.
    [InlineData(1, 2)]
    [InlineData(3, 4)]
    public void BoostIconsAddToTheSchemeValue(int boost, int expected)
    {
        // Threat placed is the *modified* SCH, so the two steps have to be
        // read together: a resolve that placed printed SCH would be right
        // whenever the boost card happened to be worth nothing.
        var printed = new Printed().With("villain", ("SCH", "1")).With("scheme", ("EscalationThreat", "0")).With("boost", ("Boost", boost.ToString()));
        var world = Board(printed, players: 1);
        var events = Run(world, printed);
        BoostResolved contribution = Assert.Single(events.OfType<BoostResolved>());
        Assert.False(contribution.Attacking);
        Assert.Equal(boost, contribution.Icons);
        Assert.Equal(expected, contribution.Strength);
        Assert.Equal(expected, world.TheCardIn(DeckType.MainSchemesArea)!.Tokens["k_threat"]);
    }

    [Rule("rr:scheme-enemy-activation.step.2.d")]
    [Rule("rr:scheme-enemy-activation.step.2.a")]
    [Rule("rr:boost-boost-icon.5")]
    [Fact]
    public void TheBoostCardIsDiscardedWhicheverWayItCounts()
    {
        // Step 2a says "flip the boost card faceup." A zero-icon card is still
        // flipped and discarded, so neither operation is conditional on the count.
        var printed = new Printed().With("villain", ("SCH", "1")).With("scheme", ("EscalationThreat", "0"));
        var world = Board(printed, players: 1);
        var events = Run(world, printed);
        Assert.Contains(events.OfType<CardsMoved>(), moved => moved.Verb == "Boost" && moved.To.Zone == nameof(DeckType.EncounterDiscardPile) && moved.Cards.Any(landing => world.Cards[landing.Card].FaceId == "boost"));
        Assert.Contains(events.OfType<CardsFlipped>(), flipped => flipped.Verb == "Boost" && flipped.FaceUp);
    }

    [Rule("rr:villain-phase.step.5")]
    [Fact]
    public void TheFirstPlayerTokenGoesToTheNextSeat()
    {
        // At one player the token returns to the same seat, which is why the
        // recorded game cannot tell a modulo from a no-op.
        var printed = new Printed().With("villain", ("SCH", "0")).With("scheme", ("EscalationThreat", "0"));
        var world = Board(printed, players: 3);
        Assert.Equal(0, world.FirstPlayer);
        Run(world, printed);
        Assert.Equal(1, world.FirstPlayer);
        Run(world, printed);
        Assert.Equal(2, world.FirstPlayer);
        Run(world, printed);
        Assert.Equal(0, world.FirstPlayer);
    }

    [Rule("rr:villain-phase.step.2")]
    [Rule("rr:villain-phase.step.2.a")]
    [Rule("rr:activation.1")]
    [Rule("rr:activation.3")]
    [Fact]
    public void TheVillainActivatesOncePerPlayer()
    {
        // For each player, "the villain activates against the player." Three
        // players therefore means three activations, boost cards, and lots of
        // threat -- not one.
        var printed = new Printed().With("villain", ("SCH", "1")).With("scheme", ("EscalationThreat", "0"));
        var world = Board(printed, players: 3);
        var activations = new ActivationObserver();
        var events = Run(world, printed, activations);
        Assert.Equal([0, 1, 2], activations.Players);
        Assert.Equal(3, world.TheCardIn(DeckType.MainSchemesArea)!.Tokens["k_threat"]);
        Assert.Equal(3, events.OfType<CardsMoved>().Count(moved => moved.Verb == "Boost" && moved.To.Zone == nameof(DeckType.BoostCardsDeck)));
    }

    [Rule("rr:villain-phase.step.2.a")]
    [Rule("rr:player-elimination.5.1")]
    [Fact]
    public void EliminatingAPlayerDoesNotSkipTheNextPlayersVillainActivation()
    {
        // Each player resolves the villain activation in player order. Player
        // zero begins one hit point from defeat; removing that seat changes
        // World.PlayerOrder, but cannot turn player one's continuation into an
        // already-completed activation for player zero.
        var printed = new Printed().With("villain", ("ATK", "1")).With("identity", ("HP", "10"), ("DEF", "0")).With("scheme", ("EscalationThreat", "0")).With("boost", ("Boost", "0"));
        printed.Kinds["identity"] = CardKind.Hero;
        var world = Board(printed, players: 2);
        world.Seats[0].IdentityCard.TakeDamage(9);
        var activations = new ActivationObserver();
        var events = new List<GameEvent>();
        VillainPhase.Schedule(world.Agenda, round: 1);
        var asked = Sequence.Work(world, printed, activations, events);
        for (int answered = 0; asked is not null; answered++)
        {
            Assert.True(answered < 10);
            Sequence.Answer(world, printed, activations, asked, Decision.Decline, events);
            asked = Sequence.Work(world, printed, activations, events);
        }

        Assert.True(world.Seats[0].Eliminated);
        Assert.False(world.Seats[1].Eliminated);
        Assert.Equal([0, 1], activations.Players);
        Assert.Equal(1, world.Seats[1].IdentityCard.Damage);
    }

    // Deliberately uncited: no published rule says a card acquires a token
    // pool. It is an artefact of how the digest serialises a card, kept because
    // the digest is a wire format, and `docs/rules-citations.md` uses it as the
    // example of what an uncited test honestly is.
    [Fact]
    public void TokenPoolsSurviveLeavingPlay()
    {
        // The property the recorded discard pile shows and a synthetic board
        // states directly: a treachery has no `k_threat` key in the encounter
        // deck, has one after passing through the revealing area, and still has
        // one from the discard pile.
        var printed = new Printed().With("villain", ("SCH", "0")).With("scheme", ("EscalationThreat", "0"));
        printed.Kinds["encounter"] = CardKind.Treachery;
        var world = Board(printed, players: 1);
        var card = world.AreaOf(DeckType.EncounterDeck).Cards.Single(c => c.FaceId == "encounter");
        Assert.False(card.HasRegisteredTokens);
        Run(world, printed);
        Assert.True(card.HasRegisteredTokens);
        Assert.Equal(DeckType.EncounterDiscardPile, card.Area.Type);
        Assert.Contains("k_threat", StateFields.Keys(CardKind.Treachery, hasHeldPools: true));
        Assert.DoesNotContain("k_threat", StateFields.Keys(CardKind.Treachery, hasHeldPools: false));
    }

    [Rule("rr:activation.1")]
    [Fact]
    public void AVillainFacingAHeroAttacksRatherThanSchemes()
    {
        // "If the identity of the player resolving the activation is in hero
        // form, the villain initiates an attack against that player's identity.
        // If the identity [...] is in alter-ego form, the villain initiates a
        // scheme." Which face is showing decides, and the two are exclusive:
        // an engine that schemed anyway would place threat the rules do not.
        var printed = new Printed().With("villain", ("SCH", "1"), ("ATK", "2")).With("scheme", ("EscalationThreat", "0")).With("identity", ("HP", "10"), ("DEF", "3"));
        printed.Kinds["identity"] = CardKind.Hero;
        var world = Board(printed, players: 1);
        // Exhausted, so there is nobody who could defend and the attack asks
        // nothing -- `rr:defend-defense.2`, a hero must exhaust to defend.
        world.Seats[0].IdentityCard.Exhaust();
        Run(world, printed);
        Assert.False(world.TheCardIn(DeckType.MainSchemesArea)!.Tokens.ContainsKey("k_threat"));
        Assert.Equal(2, world.Seats[0].IdentityCard.Damage);
    }

    [Rule("rr:villain-phase.step.2.b")]
    [Rule("rr:minion.3")]
    [Rule("rr:activation.2")]
    [Fact]
    public void EachEngagedMinionActivatesAfterTheVillain()
    {
        // "The villain activates against the player", then "each minion engaged
        // with the player activates against them". Skipping the minion silently
        // is the dangerous failure: the board is right about everything except
        // the damage nobody took.
        //
        // Alter-ego form, so both enemies scheme and the threat placed is the
        // sum of their SCH -- which separates "the villain activated" from
        // "everything engaged activated" in one number.
        var printed = new Printed().With("villain", ("SCH", "2")).With("minion", ("SCH", "3")).With("scheme", ("EscalationThreat", "0")).With("boost", ("Boost", "0"));
        var world = Board(printed, players: 1);
        world.CreateCard("minion", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        Run(world, printed);
        Assert.Equal(5, world.TheCardIn(DeckType.MainSchemesArea)!.Tokens["k_threat"]);
    }

    [Rule("rr:villain-phase.step.2.b")]
    [Rule("rr:minion.3")]
    [Fact]
    public void TheEngagedPlayerOrdersTheirMinionActivations()
    {
        // "In the order of the engaged player's choice." Different printed
        // scheme values make both minions observable, while the completion
        // ledger holds the chosen order rather than an object-id fallback.
        var printed = new Printed().With("villain", ("SCH", "0")).With("first", ("SCH", "1")).With("second", ("SCH", "2")).With("scheme", ("EscalationThreat", "0")).With("boost", ("Boost", "0"));
        var world = Board(printed, players: 1);
        var first = world.CreateCard("first", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var second = world.CreateCard("second", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var observer = new EnemyOrderObserver();
        var events = new List<GameEvent>();
        VillainPhase.Schedule(world.Agenda, round: 1);
        var asked = Sequence.Work(world, printed, observer, events);
        Assert.NotNull(asked);
        Assert.Equal(Question.Order, asked.Asking);
        Assert.Equal(0, asked.Player);
        Assert.Equal(PublicDecisionKind.MinionActivationOrder, asked.PublicKind);
        Assert.Equal("Choose the next minion to activate", asked.DisplayQuestion);
        Assert.Contains("has finished activating", asked.Description);
        Assert.Contains("Each attacks in hero form or schemes in alter-ego form", asked.Description);
        Assert.Equal([first.ObjectId, second.ObjectId], asked.ContextCardIds);
        Affordance next = Assert.Single(asked.Affordances, offer => offer.AnchorId == second.ObjectId);
        Assert.Equal(AffordanceAnchorKind.Card, next.AnchorKind);
        Assert.Null(next.Targets);
        Assert.Equal("Activate second next", next.CommitLabel);
        Sequence.Answer(world, printed, observer, asked, Decision.Take(next.Id), events);
        Sequence.Finish(world, printed, observer, events);
        Assert.Equal(["villain", "second", "first"], observer.Enemies);
        Assert.Equal(3, world.TheCardIn(DeckType.MainSchemesArea)!.Tokens["k_threat"]);
    }

    [Rule("rr:minion.4")]
    [Fact]
    public void AMinionEngagedDuringActivationsJoinsTheCurrentProcedure()
    {
        // "If a minion engages a player during the resolution of the engaged
        // minions' activations, that minion also activates during this step."
        // The villain's completion creates the minion here so a planner that
        // snapshots the area before the villain activates misses its SCH 3.
        var printed = new Printed().With("villain", ("SCH", "2")).With("arriving", ("SCH", "3")).With("scheme", ("EscalationThreat", "0")).With("boost", ("Boost", "0"));
        var world = Board(printed, players: 1);
        var abilities = new EngageAfterVillain(world.TheCardIn(DeckType.VillainArea)!.ObjectId);
        Run(world, printed, abilities);
        Assert.Equal(5, world.TheCardIn(DeckType.MainSchemesArea)!.Tokens["k_threat"]);
        Assert.Equal(["villain", "arriving"], abilities.Completed);
    }

    [Rule("rr:activation.6")]
    [Fact]
    public void AMinionLeavingPlayCancelsTheRestOfItsSchemeBeforeMoreWindowsOpen()
    {
        // "If an activating minion leaves play, that minion's activation ends
        // immediately and no further steps of that activation resolve." The
        // boost and threat steps have their own windows, so skipping only their
        // Apply bodies would still expose triggering conditions that never occur.
        var printed = new Printed().With("villain", ("SCH", "0")).With("minion", ("SCH", "3")).With("scheme", ("EscalationThreat", "0")).With("boost", ("Boost", "0"));
        var world = Board(printed, players: 1);
        var minion = world.CreateCard("minion", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        world.Agenda.Abandon();
        world.Agenda.Add(new PhaseStep(new EnemySchemeOperation(), Round: 1, Number: 2, Subject: minion.ObjectId, Seat: 0));
        var abilities = new BoostWindowOffer(minion.ObjectId);
        var events = new List<GameEvent>();
        var asked = Sequence.Work(world, printed, abilities, events)!;
        Assert.Equal(Question.Opportunity, asked.Asking);
        CardPlacement.Arrange(minion, world.AreaOf(DeckType.EncounterDiscardPile));
        Sequence.Answer(world, printed, abilities, asked, Decision.Decline, events);
        Sequence.Finish(world, printed, abilities, events);
        Assert.Equal(0, world.TheCardIn(DeckType.MainSchemesArea)!.Tokens.GetValueOrDefault("k_threat"));
        Assert.False(abilities.SawBoostFlipped);
        Assert.False(abilities.SawThreat);
        Assert.True(abilities.SawSchemeEnds);
        Assert.Null(world.Activation);
    }

    [Rule("rr:reveal.3")]
    [Rule("rr:engage")]
    [Rule("rr:minion.1")]
    [Fact]
    public void ARevealedMinionEntersPlayEngagedRatherThanBeingDiscarded()
    {
        // `rr:minion.1`: "If a minion enters play, it remains in play" until
        // an effect makes it leave. `rr:reveal.3`: "it enters play in the play area of the player
        // revealing it. **It is considered to engage that player.**" Before
        // this, every revealed minion went straight to the discard pile -- the
        // encounter deck was a pile of treacheries however it was built.
        var printed = new Printed().With("villain", ("SCH", "0")).With("scheme", ("EscalationThreat", "0")).With("boost", ("Boost", "0"));
        var world = Board(printed, players: 1);
        // The board's deck is [encounter, boost] with the boost on top, and the
        // villain's activation takes the top card. Putting the minion under the
        // boost is what makes it the card that gets *dealt*.
        var deck = world.AreaOf(DeckType.EncounterDeck);
        var boost = deck.Cards[^1];
        world.CreateCard("minion", deck);
        World.MoveToTop(boost, deck);
        Run(world, printed);
        var engaged = world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0));
        Assert.Equal(["minion"], engaged.Cards.Select(card => card.FaceId));
    }

    [Rule("rr:main-scheme-main-scheme-deck.2")]
    [Theory]
    // The recorded game reaches 8 threat against a target of 7, so *greater*
    // and *at least* both complete the scheme there and the boundary is
    // untested by it: a resolve that required strictly greater produces every
    // recorded digest and ends the game one round late.
    [InlineData(2, 2, true)]
    [InlineData(2, 3, false)]
    [InlineData(3, 2, true)]
    public void AMainSchemeCompletesAtItsTargetAndNotOnlyPastIt(int escalation, int target, bool completes)
    {
        var printed = new Printed().With("villain", ("SCH", "0")).With("scheme", ("EscalationThreat", escalation.ToString()), ("TargetThreat", target.ToString()));
        var world = Board(printed, players: 1);
        Run(world, printed);
        Assert.Equal(completes, world.IsOver);
    }
}
