using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Xunit;
using static Marvel.Content.Tests.Play.PrintedSetSearchFixture;

namespace Marvel.Content.Tests.Play;

// Independent component review of the selector; no production card admission.
public sealed class PrintedSetSearchReviewTests
{
    [Fact]
    public void LiveSingularAndProjectedQueriesKeepSetAndOtherPrintedCriteria()
    {
        var world = Board();
        var source = world.CreateCard("09006", world.Seats[1].Hand);
        var match = world.CreateCard("09007", Discard(world));
        world.CreateCard("09006", world.Seats[1].Deck);
        world.CreateCard("09012", world.Seats[1].Deck);
        world.CreateCard("01005", Discard(world));
        world.CreateCard("09007", Discard(world, 0));
        // A discard pile is open (rr:discard-pile.2), so a selection reads it; a deck is read by search.
        var selection = Selection("doctor_strange");
        var search = new AbilityEffect.Search(selection.Filter with
        {
            Areas = [AbilitySearchArea.YourDeck, AbilitySearchArea.YourDiscardPile],
        }, null, new AbilityEffect.Sequence([]));
        var context = new AbilityQueryContext(world, source, new Occurrence(1, []),
            1, source.Incarnation, null, null, null, []);
        var evaluator = new AbilitySelectorEvaluation(context);
        var expressions = new AbilityExpressionContext(context,
            ImmutableDictionary<string, long>.Empty, [], "", 0, false, null);
        var admission = new AbilityAdmissionContext(
            AbilityLowering.Book(AbilityCatalog.Parse("{\"cards\":[]}")),
            world.ResourceAbilities, expressions, new(), null);
        var projected = new AreaProjectionState(admission);
        string before = world.Digest().Canonical();
        long random = world.Random.Generator.WordsConsumed;

        Assert.Equal([match], evaluator.Every(selection));
        Assert.Same(match, evaluator.Find(selection));
        Assert.Equal([match], AbilityTakenCardsExecution.Found(search, expressions));
        Assert.Equal([match], AbilityProjectedStateQueries.ProjectedEvery(selection, projected, admission));
        Assert.Same(match, AbilityProjectedStateQueries.ProjectedFind(selection, projected, admission));
        var wrongCase = Selection("Doctor_Strange");
        Assert.Empty(AbilityTakenCardsExecution.Found(search with { For = search.For with { Set = "Doctor_Strange" } }, expressions));
        Assert.Empty(evaluator.Every(wrongCase));
        Assert.Null(evaluator.Find(wrongCase));
        Assert.Empty(AbilityProjectedStateQueries.ProjectedEvery(wrongCase, projected, admission));
        Assert.Null(AbilityProjectedStateQueries.ProjectedFind(wrongCase, projected, admission));
        projected.Departed.Add(match.ObjectId);
        Assert.Empty(AbilityProjectedStateQueries.ProjectedEvery(selection, projected, admission));
        Assert.Same(match, evaluator.Find(selection));
        Assert.Equal(before, world.Digest().Canonical());
        Assert.Equal(random, world.Random.Generator.WordsConsumed);
        Assert.Empty(world.Agenda.Outstanding);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void SearchDescriptionDoesNotRevealHiddenMatchCountOrChangeState(int matches)
    {
        var world = Board();
        var source = world.CreateCard("09006", world.Seats[1].Hand);
        world.CreateCard("01093", world.Seats[1].Hand);
        for (int i = 0; i < matches; i++) world.CreateCard("09007", world.Seats[1].Deck);
        var runner = world.Abilities!;
        string before = world.Digest().Canonical();
        var random = world.Random.Generator.GetState();
        long words = world.Random.Generator.WordsConsumed;

        var action = Assert.Single(runner.Actions(world, 1), action => action.Card == source.ObjectId);
        var offer = runner.Describe(world, action);

        // Wording and privacy of this pre-search offer are engine choices.
        Assert.Equal("Search your deck and discard pile for a card from the Doctor Strange set and add it to your hand",
            offer.DisplayLabel);
        Assert.Equal(offer.DisplayLabel, offer.CommitLabel);
        Assert.Contains("Search your deck and discard pile for a card from the Doctor Strange set: add it to your hand; either way, shuffle your deck", offer.Description);
        Assert.Null(offer.Targets);
        Assert.Equal(before, world.Digest().Canonical());
        Assert.Equal(random.Index, world.Random.Generator.GetState().Index);
        Assert.Equal(random.Words, world.Random.Generator.GetState().Words);
        Assert.Equal(words, world.Random.Generator.WordsConsumed);
        Assert.Empty(world.Agenda.Outstanding);
    }

    [Fact]
    public void WhitespaceSetIsRejectedAtItsExactPath()
    {
        var failure = Assert.Throws<AbilityException>(() => Runner("\"set\":\"\\t\\r\\n\""));
        Assert.Contains("search/for/set", failure.Message);
    }

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("null")]
    public void NonValueSetSyntaxIsRejectedByTheParser(string value)
    {
        var failure = Assert.Throws<AbilityException>(() => Runner("\"set\":" + value));
        Assert.Contains("where a value was expected", failure.Message);
    }

    [Fact]
    public void UnsupportedCardSetAliasIsRejectedInsteadOfSilentlyBroadeningSearch()
    {
        var failure = Assert.Throws<AbilityException>(() => Runner("\"cardSet\":\"doctor_strange\""));
        Assert.Contains("cardSet", failure.Message);
    }

    private static AbilityCardSelection.Filtered Selection(string set)
    {
        var effect = AbilityCatalog.Parse("""
            {"cards":[{"card":"09006","abilities":[{
              "trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "effect":{"moveCard":{"cards":{"select":{"in":"yourDiscardPile","kind":"event","trait":"SPELL",
                "title":"Protective Ward","set":"SET","class":"Hero"}},"to":"ownerHand"}}
            }]}]}
            """.Replace("SET", set, StringComparison.Ordinal)).Abilities[0].Effect;
        return Assert.IsType<AbilityCardSelection.Filtered>(Assert.IsType<AbilityEffect.MoveCard>(AbilityLowering.Effect(
            new AbilityValue.Map(new Dictionary<string, AbilityValue>(StringComparer.Ordinal)
            { [effect.Kind] = effect.Argument }), new AbilityLocation("09006", 0, "effect"))).Cards);
    }
}
