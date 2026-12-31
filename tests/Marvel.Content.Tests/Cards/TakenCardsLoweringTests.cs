using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Cards;

/// <summary>Lowering of the deck-top and random-card selectors, and where they are accepted.</summary>
public sealed class TakenCardsLoweringTests
{
    private static readonly AbilityLocation Location = new("01005", 0, "effect");

    [Rule("rr:deck")]
    [Fact]
    public void ARevealTakesTheTopOfTheEncounterDeck()
    {
        // rr:deck: "There are four main types of decks"; the encounter deck is one.
        Assert.Equal(Reveal(new AbilityDeck.Encounter()), Lower("""{"reveal":{"topOf":"encounterDeck"}}"""));
    }

    [Rule("rr:deck")]
    [Theory]
    [InlineData("experimentalWeapons", AuxiliaryDeckKind.ExperimentalWeapons)]
    [InlineData("sideSchemes", AuxiliaryDeckKind.SideSchemes)]
    public void ARevealTakesTheTopOfAnAuxiliaryDeck(string deck, AuxiliaryDeckKind kind)
    {
        // rr:deck: "Certain identities or scenarios may add other decks to the game."
        Assert.Equal(Reveal(new AbilityDeck.Auxiliary(kind)),
            Lower("""{"reveal":{"topOf":{"auxiliaryDeck":""" + "\"" + deck + "\"}}}"));
    }

    [Rule("rr:deck")]
    [Fact]
    public void ARevealTakesTheTopOfAVillainsOwnDeck()
    {
        // pack:mc03:additional-setup: "Each villain in The Wrecking Crew has its own encounter deck".
        Assert.Equal(
            Reveal(new AbilityDeck.VillainDeckOf(new AbilityCardSelection.Bound(AbilityCardBinding.Chosen))),
            Lower("""{"reveal":{"topOf":{"villainDeckOf":"chosen"}}}"""));
    }

    [Fact]
    public void ARevealOfAnOrdinarySelectionIsUnchanged()
    {
        Assert.Equal(new AbilityEffect.CardAction(AbilityCardInstruction.Reveal,
                new AbilityCardSelection.Bound(AbilityCardBinding.Chosen)),
            Lower("""{"reveal":"chosen"}"""));
    }

    [Fact]
    public void ARevealRefusesTheTopOfYourDeck()
    {
        var error = Assert.Throws<AbilityException>(() => Lower("""{"reveal":{"topOf":"yourDeck"}}"""));
        Assert.Contains("effect/reveal/topOf", error.Message, StringComparison.Ordinal);
        Assert.Contains("a reveal takes the top of an encounter, villain or auxiliary deck", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"topOf":"yourHand"}""", "'yourHand' is not a deck")]
    [InlineData("""{"topOf":{"discardPile":"you"}}""", "'discardPile' is not a deck")]
    [InlineData("""{"topOf":{"auxiliaryDeck":"villains"}}""", "expected experimentalWeapons or sideSchemes")]
    public void AnUnknownDeckIsRejected(string selection, string message)
    {
        var error = Assert.Throws<AbilityException>(() => Lower($$"""{"reveal":{{selection}}}"""));
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    [Rule("rr:removed-from-the-game")]
    [Fact]
    public void AMoveRemovesTheTopOfYourDeckFromTheGame()
    {
        Assert.Equal(new AbilityEffect.MoveCard(new AbilityCardSelection.TopOf(new AbilityDeck.Yours()),
                AbilityMoveDestination.RemovedFromGame, null, false),
            Lower("""{"moveCard":{"card":{"topOf":"yourDeck"},"to":"removedFromGame"}}"""));
    }

    [Rule("rr:deck")]
    [Fact]
    public void AMoveTakesTheTopOfAnAuxiliaryOrAVillainsOwnDeck()
    {
        // rr:deck: "Certain identities or scenarios may add other decks to the game."
        Assert.Equal(new AbilityEffect.MoveCard(new AbilityCardSelection.TopOf(new AbilityDeck.Auxiliary(AuxiliaryDeckKind.SideSchemes)),
                AbilityMoveDestination.EncounterDeck, AbilityDeckPosition.Shuffled, false),
            Lower("""{"moveCard":{"card":{"topOf":{"auxiliaryDeck":"sideSchemes"}},"to":"encounterDeck","position":"shuffled"}}"""));
        Assert.Equal(new AbilityEffect.MoveCard(new AbilityCardSelection.TopOf(
                    new AbilityDeck.VillainDeckOf(new AbilityCardSelection.Bound(AbilityCardBinding.Chosen))),
                AbilityMoveDestination.RemovedFromGame, null, false),
            Lower("""{"moveCard":{"card":{"topOf":{"villainDeckOf":"chosen"}},"to":"removedFromGame"}}"""));
    }

    [Fact]
    public void ACardFromAVillainsOwnDeckIsNotShuffledIntoTheEncounterDeck()
    {
        // Our choice: which encounter deck it would join is not stated.
        var error = Assert.Throws<AbilityException>(() => Lower(
            """{"moveCard":{"card":{"topOf":{"villainDeckOf":"chosen"}},"to":"encounterDeck","position":"shuffled"}}"""));
        Assert.Contains("effect/moveCard/to", error.Message, StringComparison.Ordinal);
        Assert.Contains("a card from a villain's own deck moves only out of the game", error.Message, StringComparison.Ordinal);
    }

    [Rule("rr:discard.1")]
    [Fact]
    public void ADiscardTakesTheTopOfYourDeck()
    {
        // "If a player card is discarded, it is placed faceup on top of the owning player's discard pile."
        Assert.Equal(new AbilityEffect.CardAction(AbilityCardInstruction.Discard, new AbilityCardSelection.TopOf(new AbilityDeck.Yours())),
            Lower("""{"discard":{"topOf":"yourDeck"}}"""));
    }

    [Rule("rr:encounter-deck.2")]
    [Rule("rr:reveal.step.4")]
    [Theory]
    [InlineData("""{"discard":{"topOf":"encounterDeck"}}""", "effect/discard/topOf", "a discard does not take an encounter deck's top, which resets after the discard")]
    [InlineData("""{"discard":{"topOf":{"villainDeckOf":"chosen"}}}""", "effect/discard/topOf", "a discard does not take an encounter deck's top, which resets after the discard")]
    [InlineData("""{"discard":{"topOf":{"auxiliaryDeck":"experimentalWeapons"}}}""", "effect/discard/topOf", "a discard does not take an auxiliary deck's top")]
    [InlineData("""{"reveal":{"atRandom":{"player":"you","count":1}}}""", "effect/reveal/atRandom", "a reveal takes an encounter card, and a hand holds none")]
    public void AnActionRefusesASourceItsRulesForbid(string effect, string at, string message)
    {
        // rr:encounter-deck.2: a discard from the encounter deck continues "until the discard
        // condition is met or the encounter deck is empty"; rr:reveal.step.4 reveals "an encounter card".
        var error = Assert.Throws<AbilityException>(() => Lower(effect));
        Assert.Contains(at, error.Message, StringComparison.Ordinal);
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    [Rule("rr:ownership-and-control")]
    [Theory]
    [InlineData("yourHand", "")]
    [InlineData("ownerHand", "")]
    [InlineData("ownerDiscardPile", "")]
    [InlineData("yourDeck", ""","position":"bottom" """)]
    [InlineData("ownerDeck", ""","position":"shuffled" """)]
    public void AnEncounterDeckTopGoesNowhereAPlayerOwns(string to, string position)
    {
        // "The scenario is considered to be the owner of the encounter deck and each encounter card."
        var error = Assert.Throws<AbilityException>(() =>
            Lower($$$"""{"moveCard":{"card":{"topOf":"encounterDeck"},"to":"{{{to}}}"{{{position}}}}}"""));
        Assert.Contains("effect/moveCard/to", error.Message, StringComparison.Ordinal);
        Assert.Contains("an encounter card does not move into a player's hand, deck or discard pile", error.Message, StringComparison.Ordinal);
    }

    [Rule("rr:move.1")]
    [Theory]
    [InlineData("""{"card":{"topOf":"yourDeck"},"to":"yourDeck","position":"top"}""", "the top card of your deck cannot move to the top of your deck")]
    [InlineData("""{"cards":{"atRandom":{"player":"you","count":1}},"to":"ownerHand"}""", "a random hand card does not move into a hand")]
    [InlineData("""{"cards":{"atRandom":{"player":"each","count":1}},"to":"yourHand"}""", "a random hand card does not move into a hand")]
    public void AHiddenCardIsNotMovedToWhereItAlreadyIs(string fields, string message)
    {
        // "When an element moves, it cannot move to its same (current) placement."
        var error = Assert.Throws<AbilityException>(() => Lower($$$"""{"moveCard":{{{fields}}}}"""));
        Assert.Contains("effect/moveCard/to", error.Message, StringComparison.Ordinal);
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("you", "2")]
    [InlineData("each", "1")]
    [InlineData("firstPlayer", "1")]
    public void ADiscardTakesRandomCardsFromTheNamedPlayersHands(string player, string count)
    {
        var discard = Assert.IsType<AbilityEffect.CardAction>(
            Lower("""{"discard":{"atRandom":{"player":""" + "\"" + player + "\",\"count\":" + count + "}}}"));
        Assert.Equal(AbilityCardInstruction.Discard, discard.Instruction);
        var random = Assert.IsType<AbilityCardSelection.AtRandom>(discard.Selection);
        Assert.Equal(new AbilityNumber.Constant(long.Parse(count, System.Globalization.CultureInfo.InvariantCulture)), random.Count);
        Assert.Equal(player == "each", random.Players is AbilityPlayerSelection.AllPlayers);
    }

    [Fact]
    public void AMoveRemovesRandomCardsFromTheGame()
    {
        Assert.Equal(new AbilityEffect.MoveCard(
                new AbilityCardSelection.AtRandom(
                    new AbilityPlayerSelection.OnePlayer(AbilityPlayer.You), new AbilityNumber.Constant(1)),
                AbilityMoveDestination.RemovedFromGame, null, true),
            Lower("""{"moveCard":{"cards":{"atRandom":{"player":"you","count":1}},"to":"removedFromGame"}}"""));
    }

    [Theory]
    [InlineData("""{"atRandom":{"player":"you"}}""", "missing argument 'count'")]
    [InlineData("""{"atRandom":{"count":1}}""", "missing argument 'player'")]
    [InlineData("""{"atRandom":{"player":"you","count":1,"from":"hand"}}""", "unknown argument 'from'")]
    public void ARandomSelectionNamesItsPlayersAndCount(string selection, string message)
    {
        var error = Assert.Throws<AbilityException>(() => Lower($$"""{"discard":{{selection}}}"""));
        Assert.Contains("effect/discard/atRandom", error.Message, StringComparison.Ordinal);
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"exhaust":{"topOf":"encounterDeck"}}""", "'topOf' is not a card selector")]
    [InlineData("""{"exhaust":{"atRandom":{"player":"you","count":1}}}""", "'atRandom' is not a card selector")]
    [InlineData("""{"heal":{"card":{"topOf":"encounterDeck"},"amount":1}}""", "'topOf' is not a card selector")]
    [InlineData("""{"ready":{"atRandom":{"player":"you","count":1}}}""", "'atRandom' is not a card selector")]
    [InlineData("""{"moveCard":{"cards":{"topOf":"yourDeck"},"to":"removedFromGame"}}""", "'topOf' is not a card selector")]
    [InlineData("""{"moveCard":{"card":{"atRandom":{"player":"you","count":1}},"to":"removedFromGame"}}""", "'atRandom' is not a card selector")]
    public void OnlyTheActionThatTakesTheCardsAcceptsTheSelectors(string effect, string message)
    {
        var error = Assert.Throws<AbilityException>(() => Lower(effect));
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ARandomDiscardCostLowersToTheRandomHandPayment()
    {
        Assert.Equal(2, AbilityCostShape.RandomDiscards(Assert.Single(
            Cost("""{"discard":{"atRandom":{"player":"you","count":2}}}"""))));
    }

    [Theory]
    [InlineData("""{"player":"each","count":1}""")]
    [InlineData("""{"player":"firstPlayer","count":1}""")]
    [InlineData("""{"player":"you","count":0}""")]
    [InlineData("""{"player":"you","count":{"measure":{"of":"discarded"}}}""")]
    public void ARandomDiscardCostTakesAFixedCountFromYourHand(string random)
    {
        var error = Assert.Throws<AbilityException>(() => Cost("""{"discard":{"atRandom":""" + random + "}}"));
        Assert.Contains("cost/discard/atRandom", error.Message, StringComparison.Ordinal);
        Assert.Contains("a random discard cost takes a fixed positive count from your hand", error.Message, StringComparison.Ordinal);
    }

    private static System.Collections.Immutable.ImmutableArray<AbilityEffect> Cost(string cost)
    {
        var parsed = AbilityCatalog.Parse($$$"""
            {"cards":[{"card":"01005","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "cost":{{{cost}}},"effect":{"discard":"this"}
            }]}]}
            """).Abilities[0].Cost!;
        return AbilityLowering.Cost(new AbilityValue.Map(
            new Dictionary<string, AbilityValue>(StringComparer.Ordinal) { [parsed.Kind] = parsed.Argument }),
            new AbilityLocation("01005", 0, "cost"));
    }

    private static AbilityEffect.CardAction Reveal(AbilityDeck deck) =>
        new(AbilityCardInstruction.Reveal, new AbilityCardSelection.TopOf(deck));

    private static AbilityEffect Lower(string effect)
    {
        var parsed = AbilityCatalog.Parse($$$"""
            {"cards":[{"card":"01005","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "effect":{{{effect}}}
            }]}]}
            """).Abilities[0].Effect;
        return AbilityLowering.Effect(new AbilityValue.Map(
            new Dictionary<string, AbilityValue>(StringComparer.Ordinal) { [parsed.Kind] = parsed.Argument }), Location);
    }
}
