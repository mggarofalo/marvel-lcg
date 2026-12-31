using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>A <c>discardUntil</c> whose criteria compare each discarded card with cards named before the first discard.</summary>
public sealed class DiscardUntilRelationTests
{
    private const string SavageLand = "45127", Pterosaur = "45128", Magistrate = "45134", Hydra = "01104";
    private const string SameSetAsSetting = """{"same":{"set":{"select":{"kind":"environment","trait":"SETTING"}}}}""";

    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    [Fact]
    [Rule("rr:encounter-deck.2")]
    [Rule("rr:discard-pile.2")]
    public void DiscardingStopsAtTheFirstCardFromTheSettingsSetAndRevealsIt()
    {
        // 45126: "discards cards from the top of the encounter deck until they discard a card from
        // the same encounter set as the Setting environment and reveals the just-discarded card."
        var (world, source, deck) = Board(setting: true);
        var below = world.CreateCard(Pterosaur, deck);
        var match = world.CreateCard(Pterosaur, deck);
        var genoshan = world.CreateCard(Magistrate, deck);
        var top = world.CreateCard(Hydra, deck);

        var result = AbilityDiscardUntilExecution.Run(Lower(SameSetAsSetting), Context(world, source));

        Assert.Equal(match.ObjectId, result.Reveal!.Card);
        Assert.Equal(DeckType.RevealingArea, match.Area.Type);
        Assert.All(new[] { top, genoshan }, card => Assert.Equal(DeckType.EncounterDiscardPile, card.Area.Type));
        Assert.Equal([below], deck.Cards);
    }

    [Fact]
    [Rule("rr:encounter-deck.1")]
    [Rule("rr:encounter-deck.2")]
    public void WithNoSettingInPlayNoCardMatchesSoTheDeckEmptiesAndTheAbilityIsFulfilled()
    {
        // "discard cards from the encounter deck until the discard condition is met or the
        // encounter deck is empty. If the encounter deck is emptied this way, that card ability is
        // considered to be fulfilled." That a criterion comparing with no card keeps nothing is ours.
        var (world, source, deck) = Board(setting: false);
        var cards = new[] { world.CreateCard(Pterosaur, deck), world.CreateCard(Magistrate, deck), world.CreateCard(Hydra, deck) };
        var context = Context(world, source);

        var result = AbilityDiscardUntilExecution.Run(Lower(SameSetAsSetting), context);

        Assert.Null(result.Reveal);
        Assert.Null(result.Entry);
        Assert.Equal(cards.Select(card => card.ObjectId).Order(), deck.Cards.Select(card => card.ObjectId).Order());
        Assert.Empty(world.AreaOf(DeckType.EncounterDiscardPile).Cards);
        Assert.Single(context.Events, item => item.Verb == "Reset");
        Assert.Equal(1, world.TheCardIn(DeckType.MainSchemesArea)!.Tokens[EncounterDeck.AccelerationToken]);
    }

    [Fact]
    [Rule("rr:encounter-deck.2")]
    public void UnderNotSameAComparisonWithNoCardKeepsEveryCardSoTheFirstDiscardEndsIt()
    {
        // Ours, as in any selection: no card is from the same set as no card.
        var (world, source, deck) = Board(setting: false);
        var below = world.CreateCard(Magistrate, deck);
        var top = world.CreateCard(Hydra, deck);

        var result = AbilityDiscardUntilExecution.Run(
            Lower("""{"notSame":{"set":{"select":{"kind":"environment","trait":"SETTING"}}}}"""), Context(world, source));

        Assert.Equal(top.ObjectId, result.Reveal!.Card);
        Assert.Equal([below], deck.Cards);
        Assert.Empty(world.AreaOf(DeckType.EncounterDiscardPile).Cards);
    }

    [Fact]
    [Rule("rr:encounter-deck.2")]
    public void ACriterionOfTheCardAndARelationMustBothHold()
    {
        // The Savage Land's own set holds a treachery and minions; only a minion of it ends the discard.
        var (world, source, deck) = Board(setting: true);
        world.CreateCard(Hydra, deck);
        var match = world.CreateCard(Pterosaur, deck);
        var treachery = world.CreateCard("45131", deck);
        var genoshan = world.CreateCard(Magistrate, deck);

        var result = AbilityDiscardUntilExecution.Run(
            Lower("""{"kind":"minion","same":{"set":{"select":{"kind":"environment","trait":"SETTING"}}}}"""), Context(world, source));

        Assert.Equal(match.ObjectId, result.Reveal!.Card);
        Assert.All(new[] { treachery, genoshan }, card => Assert.Equal(DeckType.EncounterDiscardPile, card.Area.Type));
    }

    [Theory]
    [InlineData("same", "encounterDiscardPile")]
    [InlineData("notSame", "encounterDiscardPile")]
    [InlineData("same", "yourDiscardPile")]
    public void AReferenceThatReadsADiscardPileIsRefusedBecauseTheDiscardChangesIt(string relation, string pile)
    {
        // Ours: the references are read once, before the first discard, and each discard adds a
        // card to a pile, so such a reference would name different cards at each card.
        var error = Assert.Throws<AbilityException>(() =>
            Lower("{\"" + relation + "\":{\"set\":{\"select\":{\"in\":\"" + pile + "\"}}}}"));
        Assert.Contains("for", error.Message);
        Assert.Contains("discard pile", error.Message);
    }

    [Fact]
    public void ThePhraseNamesTheCardThatEndsTheDiscardAsASelectionWould()
    {
        Assert.Equal(
            "discard cards from the encounter deck until a card from the same set as all SETTING environments is discarded, then reveal it",
            AbilityEffectPhrase.Clause(Lower(SameSetAsSetting)));
    }

    private static (World World, Card Source, Area Deck) Board(bool setting)
    {
        var world = new World(Cards, players: 1);
        world.CreateSeat("player");
        world.CreateCard("01117a", world.AreaOf(DeckType.MainSchemesArea));
        if (setting) world.CreateCard(SavageLand, world.AreaOf(DeckType.EnvironmentArea));
        return (world, world.CreateCard("45126", world.AreaOf(DeckType.RevealingArea)), world.AreaOf(DeckType.EncounterDeck));
    }

    private static AbilityEffect.DiscardUntil Lower(string criteria)
    {
        var effect = AbilityCatalog.Parse("""
            {"cards":[{"card":"45126","abilities":[{
              "trigger":{"event":"WhenCardRevealed","timing":"WhenRevealed","subject":"this"},
              "effect":{"discardUntil":{"from":"encounterDeck","for":CRITERIA,"then":"reveal"}}}]}]}
            """.Replace("CRITERIA", criteria, StringComparison.Ordinal)).Abilities[0].Effect;
        return Assert.IsType<AbilityEffect.DiscardUntil>(AbilityLowering.Effect(
            new AbilityValue.Map(new Dictionary<string, AbilityValue>(StringComparer.Ordinal)
            { [effect.Kind] = effect.Argument }), new AbilityLocation("45126", 0, "effect")));
    }

    private static AbilityDeckAndRevealContext Context(World world, Card source)
    {
        var binding = new AbilityQueryContext(world, source, new Occurrence(0, []), 0,
            source.Incarnation, null, null, null, []);
        var expressions = new AbilityExpressionContext(binding, ImmutableDictionary<string, long>.Empty,
            [], string.Empty, 0, false, null);
        var runner = new AbilityRunner(AbilityCatalog.Parse("""{"cards":[]}"""));
        return new(expressions, "synthetic", [], runner, runner, []);
    }
}
