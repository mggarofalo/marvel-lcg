using Marvel.Cards.Dsl;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;
public sealed class ActionAbilityPaymentsAndAuthorizationAPerInstanceMaximumTests
{
    [Rule("rr:max-maximum.5")]
    [Fact]
    public void APerInstanceMaximumIsSharedAcrossCopiesForOneOccurrence()
    {
        var runner = Runner(AuthoredCards.AuntMay, "Response", """{ "draw": { "player": "you", "count": 1 } }""", eventName: "WhenDamageWouldBeDealt", maximum: "Instance");
        Card? first = null;
        Card? second = null;
        var(_, world) = Playing(board =>
        {
            first = InPlay(board, AuthoredCards.AuntMay);
            second = InPlay(board, AuthoredCards.AuntMay);
        }, abilities: runner);
        var occurrence = new Occurrence(91, ["WhenDamageWouldBeDealt"], Player: 0, Target: world.Seats[0].IdentityCard.ObjectId);
        var offered = runner.Waiting(world, occurrence, WindowKind.Response);
        Assert.Equal(2, offered.Count);
        runner.ResolveWindow(world, occurrence, offered.Single(pending => pending.Card == first!.ObjectId), new Decision((offered.Single(pending => pending.Card == first!.ObjectId)).Card, [], []));
        Assert.Empty(runner.Waiting(world, occurrence, WindowKind.Response));
        Assert.Equal(2, runner.Waiting(world, new Occurrence(92, ["WhenDamageWouldBeDealt"], Player: 0, Target: world.Seats[0].IdentityCard.ObjectId), WindowKind.Response).Count);
        Assert.NotNull(second);
    }

    [Rule("rr:max-maximum.5")]
    [Theory]
    [InlineData("""{"draw":{"player":"you","count":1}}""", true)]
    [InlineData("""{"seq":[{"draw":{"player":"you","count":1}},{"discard":"this"}]}""", false)]
    public void OnlyOneCopyAnswersEachPlayedEvent(string effect, bool staysInPlay)
    {
        // "'Max 1 per [instance]' restricts the number of times an ability can be triggered by
        // a single instance of a triggering effect across all copies of the card with the
        // maximum. (For example, if an ability has the text '(Max 1 per event.),' only one card
        // with that ability can be triggered per event played.)" The count is of the played
        // event, so it stands when the copy that answered has left play, and the next event
        // played is a new instance.
        var runner = new Marvel.Cards.Run.AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"01007","abilities":[{
              "trigger":{"event":"WhenCardPlayed","timing":"Response","player":"you"},
              "maxPerInstance":1,"effect":EFFECT
            }]},{"card":"05003","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "effect":{"draw":{"player":"you","count":1}}
            }]}]}
            """.Replace("EFFECT", effect, StringComparison.Ordinal)));
        Card[] copies = [];
        Card[] events = [];
        Card[] payments = [];
        var (game, world) = Playing(board =>
        {
            copies = [InPlay(board, "01007"), InPlay(board, "01007"), InPlay(board, "01007")];
            events = [board.CreateCard("05003", board.Seats[0].Hand), board.CreateCard("05003", board.Seats[0].Hand)];
            payments = [board.CreateCard("01088", board.Seats[0].Hand), board.CreateCard("01088", board.Seats[0].Hand)];
        }, abilities: runner);

        for (int played = 0; played < events.Length; played++)
        {
            var action = Assert.Single(game.Pending!.Affordances, offer => offer.AnchorId == events[played].ObjectId);
            game.Resolve(PaidDecision.Take(action, [payments[played].ObjectId]));
            var answering = copies.Where(copy => DeckTypes.IsInPlay(copy.Area.Type)).ToList();
            Assert.Equal(answering.Select(copy => copy.ObjectId).Order(),
                game.Pending!.Affordances.Select(offer => offer.AnchorId).Order());
            Assert.Equal(staysInPlay ? 3 : 3 - played, answering.Count);
            int held = world.Seats[0].Hand.Cards.Count;

            game.Resolve(Decision.Take(game.Pending.Affordances.First(offer => offer.AnchorId == answering[0].ObjectId).Id));

            Assert.Equal(held + 1, world.Seats[0].Hand.Cards.Count);
            Assert.Equal(staysInPlay, DeckTypes.IsInPlay(answering[0].Area.Type));
            Assert.True(game.IsRootPrompt);
        }
    }

    [Rule("rr:max-maximum.6")]
    [Fact]
    public void AMaximumWithinAnAbilityCapsOnlyThatResolution()
    {
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "dealDamage": {
              "cards": "theVillain",
              "amount": { "min": [ 20, 10 ] }
            } }
            """);
        Card? source = null;
        var(_, world) = Playing(board => source = InPlay(board, AuthoredCards.AuntMay), abilities: runner);
        var action = Assert.Single(runner.Actions(world, 0), pending => pending.Card == source!.ObjectId);
        runner.ExecuteAction(world, new PlayerAction(action, [], []));
        Assert.Equal(10, world.TheCardIn(DeckType.VillainArea)!.Damage);
    }

    [Rule("rr:labeled-ability.5")]
    [Rule("rr:labeled-ability.6")]
    [Rule("rr:labeled-ability.6.2")]
    [Fact]
    public void MultiLabeledAbilityCancelsOnceAfterCostsAndBeforeAnyEffect()
    {
        // Crosscounter's attack/defense/thwart labels are one ability. A stun
        // or confusion cancels the whole post-arrow effect, removes every
        // matching status, and leaves the already-paid exhaustion cost paid.
        var runner = Runner("01017", "Action", """{ "draw": { "player": "you", "count": 1 } }""", cost: """{ "exhaust": "this" }""", limit: 1, labels: "[ \"attack\", \"defense\", \"thwart\" ]");
        Card? source = null;
        var(game, world) = Playing(board =>
        {
            source = board.CreateCard("01017", board.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), board.Seats[0].IdentityCard.ObjectId, cardOwner: 0));
            Statuses.Give(board, board.Seats[0].IdentityCard, Statuses.Stunned);
            Statuses.Give(board, board.Seats[0].IdentityCard, Statuses.Confused);
        }, hero: true, abilities: runner);
        int held = world.Seats[0].Hand.Cards.Count;
        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        game.Resolve(Decision.Take(action.Id));
        Assert.False(source!.Ready);
        Assert.Equal(held, world.Seats[0].Hand.Cards.Count);
        Assert.False(Statuses.Has(world, world.Seats[0].IdentityCard, Statuses.Stunned));
        Assert.False(Statuses.Has(world, world.Seats[0].IdentityCard, Statuses.Confused));
    }

    [Rule("rr:labeled-ability.2")]
    [Rule("rr:labeled-ability.6")]
    [Rule("rr:retaliate-x.1")]
    [Fact]
    public void LabeledPowerDoesNotBeginAgainDuringItsEffect()
    {
        // A labeled ability is canceled "when the player initiates" it. The
        // stun gained after initiation therefore remains in play and cannot
        // retroactively cancel the attack child of the already-running ability.
        var runner = Runner("01017", "Action", """
            { "attack": {
              "target": "theVillain",
              "effect": { "seq": [
                { "giveStatus": { "card": "you", "status": "stunned" } },
                { "dealDamage": {
                  "cards": "theVillain", "amount": 1
                } }
              ] }
            } }
            """, labels: "[ \"attack\" ]");
        Card? source = null;
        var(game, world) = Playing(board =>
        {
            source = board.CreateCard("01017", board.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), board.Seats[0].IdentityCard.ObjectId, cardOwner: 0));
            var villain = board.TheCardIn(DeckType.VillainArea)!;
            board.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, Kind: "retaliate", Amount: 1, Card: villain.ObjectId, Affects: villain.ObjectId));
        }, hero: true, abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        game.Resolve(Decision.Take(action.Id));
        Assert.True(Statuses.Has(world, world.Seats[0].IdentityCard, Statuses.Stunned));
        Assert.Equal(1, villain.Damage);
        Assert.Equal(1, world.Seats[0].IdentityCard.Damage);
    }

    [Rule("rr:labeled-ability.1")]
    [Rule("rr:upgrade.4")]
    [Rule("rr:piercing.1")]
    [Fact]
    public void LabeledPerformerSurvivesAChoiceContinuation()
    {
        // An upgrade attached to "another friendly character" attributes its
        // labeled ability to that character. The chosen ally remains the
        // performer after the prompt, so its Piercing discards each Tough card.
        var runner = Runner("01017", "Action", """
            { "chooseCard": {
              "from": { "select": { "kind": ["villain", "minion"] } },
              "effect": { "attack": {
                "target": "chosen",
                "effect": { "dealDamage": {
                  "cards": "chosen", "amount": 1
                } }
              } }
            } }
            """, labels: "[ \"attack\" ]");
        Card? source = null;
        Card? ally = null;
        var(game, world) = Playing(board =>
        {
            ally = board.CreateCard(AuthoredCards.BlackCat, board.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
            source = board.CreateCard("01017", board.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), ally.ObjectId, cardOwner: 0));
            board.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, Kind: Keywords.Piercing, Card: ally.ObjectId, Affects: ally.ObjectId));
        }, hero: true, abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        Statuses.Give(world, villain, Statuses.Tough);
        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        game.Resolve(Decision.Take(action.Id));
        game.Resolve(Decision.Take(villain.ObjectId));
        Assert.False(Statuses.Has(world, villain, Statuses.Tough));
        Assert.Equal(1, villain.Damage);
    }

    [Rule("rr:labeled-ability.2")]
    [Fact]
    public void AttackEnvelopeWithoutAPowerLifecycleFailsBeforeCosts()
    {
        // The whole labeled ability "is considered to be an attack". A raw
        // damage effect has no saveable attack occurrence for interrupts,
        // responses, or Retaliate, so this unsupported shape is refused before
        // its exhaust cost instead of resolving as plausible non-attack damage.
        var runner = Runner("01017", "Action", """{ "dealDamage": { "cards": "theVillain", "amount": 1 } }""", cost: """{ "exhaust": "this" }""", labels: "[ \"attack\" ]");
        Card? source = null;
        var(_, world) = Playing(board => source = board.CreateCard("01017", board.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), board.Seats[0].IdentityCard.ObjectId, cardOwner: 0)), hero: true);
        var forged = new PendingAbility(source!.ObjectId, AbilityType.Action, 0);
        var thrown = Assert.Throws<RulesNotImplementedException>(() => runner.ExecuteAction(world, new PlayerAction(forged, [], [])));
        Assert.Contains("saveable attack power", thrown.Message, StringComparison.Ordinal);
        Assert.True(source.Ready);
        Assert.Equal(0, world.TheCardIn(DeckType.VillainArea)!.Damage);
    }

    [Rule("rr:labeled-ability.2")]
    [Fact]
    public void AutomaticAttackEnvelopeCannotBypassLifecyclePreflight()
    {
        // Automatic entry points use the same envelope gate as Actions. A When
        // Revealed ability with raw attack damage therefore raises before the
        // damage instead of bypassing the attack occurrence and Retaliate.
        var runner = Runner("01017", "WhenRevealed", """{ "dealDamage": { "cards": "theVillain", "amount": 1 } }""", eventName: Steps.CardRevealed, labels: "[ \"attack\" ]");
        Card? source = null;
        var(_, world) = Playing(board => source = board.CreateCard("01017", board.AreaOf(DeckType.RevealingArea)), hero: true);
        var thrown = Assert.Throws<RulesNotImplementedException>(() => runner.ExecuteReveal(world, source!, 0));
        Assert.Contains("saveable attack power", thrown.Message, StringComparison.Ordinal);
        Assert.Equal(0, world.TheCardIn(DeckType.VillainArea)!.Damage);
    }

    [Rule("rr:labeled-ability.2")]
    [Fact]
    public void EveryAttackEnvelopeBranchMustEnterTheLifecycle()
    {
        // An inactive branch cannot lend its attack node to the active branch.
        // Here the hero-form path only draws, so the envelope would not be an
        // attack on that path and is rejected before the exhaust cost.
        var runner = Runner("01017", "Action", """
            { "if": {
              "test": { "inForm": { "player": "you", "form": "hero" } },
              "then": { "draw": { "player": "you", "count": 1 } },
              "else": { "attack": {
                "target": "theVillain",
                "effect": { "dealDamage": {
                  "cards": "theVillain", "amount": 1
                } }
              } }
            } }
            """, cost: """{ "exhaust": "this" }""", labels: "[ \"attack\" ]");
        Card? source = null;
        var(_, world) = Playing(board => source = board.CreateCard("01017", board.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), board.Seats[0].IdentityCard.ObjectId, cardOwner: 0)), hero: true);
        int held = world.Seats[0].Hand.Cards.Count;
        var forged = new PendingAbility(source!.ObjectId, AbilityType.Action, 0);
        Assert.Throws<RulesNotImplementedException>(() => runner.ExecuteAction(world, new PlayerAction(forged, [], [])));
        Assert.True(source.Ready);
        Assert.Equal(held, world.Seats[0].Hand.Cards.Count);
    }
}
