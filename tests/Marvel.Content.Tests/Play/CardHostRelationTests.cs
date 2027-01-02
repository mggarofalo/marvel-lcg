using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The selector's <c>hosts</c> and <c>notHosts</c> relations, in every reading.</summary>
public sealed class CardHostRelationTests
{
    private const string AnotherCopy = "{\"select\":{\"same\":{\"copy\":\"this\"},\"except\":\"this\"}}";

    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    private static readonly AbilityLocation Location = new("01074", 0, "effect");

    [Rule("rr:attach-to.1")]
    [Theory]
    [InlineData("{\"dealDamage\":{\"cards\":{\"select\":{\"in\":\"yourDiscardPile\",\"notHosts\":\"this\"}},\"amount\":1}}", "select/notHosts")]
    [InlineData("{\"dealDamage\":{\"cards\":{\"select\":{\"notHosts\":{\"select\":{\"in\":\"yourDiscardPile\"}}}},\"amount\":1}}", "select/notHosts/select/in")]
    [InlineData("{\"dealDamage\":{\"cards\":{\"select\":{\"notHosts\":{\"union\":[\"this\",\"chosen\"]}}},\"amount\":1}}", "select/notHosts")]
    [InlineData("{\"dealDamage\":{\"cards\":{\"select\":{\"same\":{\"set\":{\"select\":{\"notHosts\":{\"select\":{}}}}}}},\"amount\":1}}", "select/same/set/select/notHosts")]
    [InlineData("{\"search\":{\"in\":\"yourDeck\",\"for\":{\"notHosts\":\"this\"},\"then\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"yourHand\"}}}}", "notHosts")]
    [InlineData("{\"dealDamage\":{\"cards\":{\"select\":{\"in\":\"yourDiscardPile\",\"hosts\":\"this\"}},\"amount\":1}}", "select/hosts")]
    [InlineData("{\"dealDamage\":{\"cards\":{\"select\":{\"hosts\":{\"select\":{\"in\":\"yourDiscardPile\"}}}},\"amount\":1}}", "select/hosts/select/in")]
    [InlineData("{\"dealDamage\":{\"cards\":{\"select\":{\"hosts\":{\"union\":[\"this\",\"chosen\"]}}},\"amount\":1}}", "select/hosts")]
    [InlineData("{\"search\":{\"in\":\"yourDeck\",\"for\":{\"hosts\":\"this\"},\"then\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"yourHand\"}}}}", "hosts")]
    public void ASelectionOutsidePlayOrAnUnreadableReferenceIsRefusedAtLoad(string effect, string path)
    {
        // "While attached, the attached card remains in play": nothing is attached to a card outside play.
        var failure = Assert.Throws<AbilityException>(() => { SoundnessBook.Program(effect); });

        Assert.Contains(path, failure.Message, StringComparison.Ordinal);
    }

    [Rule("rr:attach-to")]
    [Rule("rr:copy")]
    [Fact]
    public void ACardIsKeptWhenNoReferencedCardIsAttachedToIt()
    {
        // 01074: "Attach to an ally... Max 1 per ally" reads as an ally without another copy attached.
        var (world, source, cat, hawkeye) = Board();
        var copy = world.CreateCard("01074", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), host: cat.ObjectId));
        var unoccupied = Select("{\"kind\":\"ally\",\"notHosts\":" + AnotherCopy + "}");

        Assert.Equal([hawkeye], Evaluate(world, source).Every(unoccupied));

        // The source is not "another copy", so the ally it is attached to stays eligible.
        World.MoveToTop(source, world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), host: hawkeye.ObjectId));
        Assert.Equal([hawkeye], Evaluate(world, source).Every(unoccupied));
        Assert.Equal([cat], Evaluate(world, source).Every(Select("{\"kind\":\"ally\",\"notHosts\":\"this\"}")));

        // With no card named, every card is kept.
        World.MoveToTop(copy, world.Seats[0].Hand);
        Assert.Equal([cat, hawkeye], Evaluate(world, source).Every(unoccupied));
    }

    [Rule("rr:attach-to")]
    [Fact]
    public void ACardIsKeptWhenAReferencedCardIsAttachedToIt()
    {
        // "placed beneath and slightly overlapped by" the element it is attached to: that element hosts it.
        var (world, source, cat, hawkeye) = Board();
        var copy = world.CreateCard("01074", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), host: cat.ObjectId));
        var occupied = Select("{\"kind\":\"ally\",\"hosts\":" + AnotherCopy + "}");

        Assert.Equal([cat], Evaluate(world, source).Every(occupied));

        // The source in hand is attached to nothing; attached, it is the card "this" names.
        Assert.Empty(Evaluate(world, source).Every(Select("{\"kind\":\"ally\",\"hosts\":\"this\"}")));
        World.MoveToTop(source, world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), host: hawkeye.ObjectId));
        Assert.Equal([hawkeye], Evaluate(world, source).Every(Select("{\"kind\":\"ally\",\"hosts\":\"this\"}")));

        // With no card named, no card is kept.
        World.MoveToTop(copy, world.Seats[0].Hand);
        Assert.Empty(Evaluate(world, source).Every(occupied));
    }

    [Rule("rr:tuck.1")]
    [Fact]
    public void ACardStoredBeneathAnotherIsNotAttachedToIt()
    {
        // "Tucked cards are not considered attached to the card they are tucked under."
        var (world, source, cat, hawkeye) = Board();
        var copy = world.CreateCard("01074", world.Seats[0].Hand);
        BeneathCards.Place(world, copy, cat, faceUp: true, "test", []);
        var context = new AbilityQueryContext(world, source, new Occurrence(1, []), 0, source.Incarnation,
            new AbilityCardReference(copy, copy.Area.Id, copy.Incarnation), null, null, []);
        var withoutIt = new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.Ally])
        {
            Relations = [new(AbilityCardRelationKind.NotHosts, new AbilityCardSelection.Bound(AbilityCardBinding.Chosen))],
        });

        var withIt = new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.Ally])
        {
            Relations = [new(AbilityCardRelationKind.Hosts, new AbilityCardSelection.Bound(AbilityCardBinding.Chosen))],
        });

        Assert.Equal(cat.ObjectId, copy.Area.Host);
        Assert.Equal([cat, hawkeye], new AbilitySelectorEvaluation(context).Every(withoutIt));
        Assert.Empty(new AbilitySelectorEvaluation(context).Every(withIt));
    }

    [Rule("rr:attach-to.1")]
    [Fact]
    public void AProjectedBoardReadsTheHostItHoldsForEachReferencedCard()
    {
        var (world, source, cat, hawkeye) = Board();
        var copy = world.CreateCard("01074", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), host: cat.ObjectId));
        var context = Admission(world, source);
        var state = new AreaProjectionState(context);
        var unoccupied = Select("{\"kind\":\"ally\",\"notHosts\":" + AnotherCopy + "}");
        var occupied = Select("{\"kind\":\"ally\",\"hosts\":" + AnotherCopy + "}");

        Assert.Equal([hawkeye], AbilityProjectedStateQueries.ProjectedEvery(unoccupied, state, context));
        Assert.Equal([cat], AbilityProjectedStateQueries.ProjectedEvery(occupied, state, context));

        // A projected step moves the copy to the other ally.
        state.Hosts[copy.ObjectId] = hawkeye.ObjectId;
        Assert.Equal([cat], AbilityProjectedStateQueries.ProjectedEvery(unoccupied, state, context));
        Assert.Equal([hawkeye], AbilityProjectedStateQueries.ProjectedEvery(occupied, state, context));

        // "If the element leaves play, the attachment is discarded": a copy that left hosts nothing.
        state.Departed.Add(copy.ObjectId);
        Assert.Equal([cat, hawkeye], AbilityProjectedStateQueries.ProjectedEvery(unoccupied, state, context));
        Assert.Empty(AbilityProjectedStateQueries.ProjectedEvery(occupied, state, context));
        Assert.Equal([hawkeye], Evaluate(world, source).Every(unoccupied));
    }

    [Fact]
    public void AProjectedBoardRaisesForAReferencedCardItPutIntoPlayWithoutAHost()
    {
        // The projection records that a card entered play but not where: the choice to raise is ours.
        var (world, source, _, _) = Board();
        var copy = world.CreateCard("01074", world.Seats[0].Hand);
        var context = Admission(world, source);
        var state = new AreaProjectionState(context);
        state.Entered.Add(copy.ObjectId);
        var byName = new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.Ally])
        {
            Relations = [new(AbilityCardRelationKind.NotHosts, new AbilityCardSelection.Bound(AbilityCardBinding.Chosen))],
        });
        var chosen = context.WithQuery(context.Query with { ChosenBinding = new AbilityCardReference(copy, copy.Area.Id, copy.Incarnation) });

        Assert.Throws<RulesNotImplementedException>(() => AbilityProjectedStateQueries.ProjectedEvery(byName, state, chosen));
    }

    [Rule("rr:attach-to.1")]
    [Theory]
    [InlineData(null, false)]
    [InlineData("""{"exhaust":"this"}""", false)]
    [InlineData("""{"attach":{"cards":{"select":{"in":"yourHand"}},"to":"this"}}""", true)]
    public void ATraceReadsTheBoardsHostsLessWhatItDiscardedAndRaisesOnceAStepMayAttachACard(string? prior, bool raises)
    {
        var (world, source, cat, hawkeye) = Board();
        var copy = world.CreateCard("01074", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), host: cat.ObjectId));
        var context = Admission(world, source);
        if (prior is not null)
            context = context.WithReachability(context.Reachability with
            {
                PriorSteps = [SoundnessBook.Program(prior).On(SoundnessBook.Mover).Single().Effect],
            });
        var scope = new AbilityAdmission.AbilityAdmissionScope(context);
        var unoccupied = Select("{\"kind\":\"ally\",\"notHosts\":" + AnotherCopy + "}");
        var occupied = Select("{\"kind\":\"ally\",\"hosts\":" + AnotherCopy + "}");
        var still = new AbilitySelectorTraceContext(-1, scope, [], [], [], []);
        var discarded = new AbilitySelectorTraceContext(-1, scope, [copy.ObjectId], [], [], []);

        if (raises)
        {
            Assert.Throws<RulesNotImplementedException>(() => AbilitySelectorTrace.TraceSelectorMatches(unoccupied, cat, still));
            Assert.Throws<RulesNotImplementedException>(() => AbilitySelectorTrace.TraceSelectorMatches(occupied, cat, still));
            // The step may have attached the first other copy, so no copy on the board proves nothing.
            World.MoveToTop(copy, world.Seats[0].Hand);
            Assert.Throws<RulesNotImplementedException>(() => AbilitySelectorTrace.TraceSelectorMatches(unoccupied, cat, still));
            return;
        }
        Assert.False(AbilitySelectorTrace.TraceSelectorMatches(unoccupied, cat, still));
        Assert.True(AbilitySelectorTrace.TraceSelectorMatches(unoccupied, hawkeye, still));
        Assert.True(AbilitySelectorTrace.TraceSelectorMatches(unoccupied, cat, discarded));
        Assert.True(AbilitySelectorTrace.TraceSelectorMatches(occupied, cat, still));
        Assert.False(AbilitySelectorTrace.TraceSelectorMatches(occupied, hawkeye, still));
        Assert.False(AbilitySelectorTrace.TraceSelectorMatches(occupied, cat, discarded));
    }

    [Theory]
    [InlineData("{\"kind\":\"ally\",\"notHosts\":" + AnotherCopy + "}", "an ally without another copy attached in play")]
    [InlineData("{\"kind\":\"minion\",\"notHosts\":\"this\"}", "a minion with none of this card attached in play")]
    [InlineData("{\"kind\":\"ally\",\"hosts\":" + AnotherCopy + "}", "an ally with another copy attached in play")]
    [InlineData("{\"kind\":\"minion\",\"hosts\":\"this\"}", "a minion with this card attached in play")]
    public void ADescriptionStatesTheRelationFromItsRecord(string filter, string candidate) =>
        Assert.Equal(candidate, AbilityCardFilterPhrases.Candidate(Select(filter).Filter));

    [Fact]
    public void AnAnalysisReadsTheRelationAsOneThatCanChange()
    {
        var unoccupied = Select("{\"kind\":\"ally\",\"notHosts\":" + AnotherCopy + "}");

        Assert.Equal(AbilityCardRelationKind.NotHosts, Assert.Single(unoccupied.Filter.Relations).Kind);
        Assert.True(AbilityCardFilterChanges.MembershipCanChange(unoccupied.Filter));
        Assert.False(AbilityCardFilterChanges.ChangesOnlyWithCardsInPlay(unoccupied.Filter));
        Assert.True(AbilityProjection.SelectorMembershipCanChange(unoccupied));
    }

    private static AbilitySelectorEvaluation Evaluate(World world, Card source) =>
        new(new AbilityQueryContext(world, source, new Occurrence(1, []), 0, source.Incarnation, null, null, null, []));

    private static AbilityAdmissionContext Admission(World world, Card source) =>
        new(AuthoredCards.Program, world.ResourceAbilities,
            new AbilityExpressionContext(new AbilityQueryContext(world, source, new Occurrence(1, []), 0, source.Incarnation, null, null, null, []),
                ImmutableDictionary<string, long>.Empty, [], "", 0, false, null), new(), null);

    private static AbilityCardSelection.Filtered Select(string filter) =>
        (AbilityCardSelection.Filtered)AbilityLowering.Cards(
            Program("{\"heal\":{\"cards\":{\"select\":" + filter + "},\"amount\":1}}").Abilities[0].Effect.Require("cards"), Location);

    private static AbilityBook Program(string effect) => AbilityCatalog.Parse(
        $$"""
        { "cards": [ { "card": "01074", "abilities": [ {
          "trigger": { "event": "WhenActionTriggered", "timing": "Action", "subject": "this" },
          "effect": {{effect}}
        } ] } ] }
        """);

    private static (World World, Card Source, Card Cat, Card Hawkeye) Board()
    {
        var world = new World(Cards, 2);
        for (int i = 0; i < 2; i++)
        {
            var seat = world.CreateSeat($"p{i}");
            seat.IdentityCard = world.CreateCard(i == 0 ? "01001a" : "01010a", seat.Hero);
        }
        var allies = world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0);
        var cat = world.CreateCard("01002", allies);
        var hawkeye = world.CreateCard("01066", allies);
        return (world, world.CreateCard("01074", world.Seats[0].Hand), cat, hawkeye);
    }
}
