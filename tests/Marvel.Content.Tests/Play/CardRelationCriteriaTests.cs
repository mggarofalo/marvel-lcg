using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The selector's relations to referenced cards, <c>same</c> and <c>notSame</c>, in every reading.</summary>
public sealed class CardRelationCriteriaTests
{
    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    private static readonly AbilityLocation Location = new("01005", 0, "effect");

    [Theory]
    [InlineData("{\"select\":{\"same\":{}}}", "select/same")]
    [InlineData("{\"select\":{\"notSame\":{}}}", "select/notSame")]
    [InlineData("{\"select\":{\"same\":\"this\"}}", "select/same")]
    [InlineData("{\"select\":{\"same\":{\"trait\":\"this\"}}}", "select/same/trait")]
    [InlineData("{\"select\":{\"same\":{\"set\":\"rhino\"}}}", "select/same/set")]
    [InlineData("{\"select\":{\"same\":{\"set\":{\"union\":[\"this\",\"you\"]}}}}", "select/same/set")]
    [InlineData("{\"select\":{\"same\":{\"copy\":{\"query\":\"enemies\"}}}}", "select/same/copy")]
    [InlineData("{\"select\":{\"same\":{\"copy\":{\"maxBy\":{\"of\":{\"select\":{}},\"by\":\"health\",\"printed\":\"true\"}}}}}", "select/same/copy")]
    [InlineData("{\"select\":{\"notSame\":{\"copy\":{\"select\":{\"same\":{\"set\":{\"select\":{}}}}}}}}", "select/notSame/copy/select/same/set")]
    [InlineData("{\"select\":{\"same\":{\"set\":{\"select\":{\"in\":\"yourHand\"}}}}}", "select/same/set/select/in")]
    [InlineData("{\"select\":{\"same\":{\"set\":{\"select\":{\"in\":\"scenarioSetAside\"}}}}}", "select/same/set/select/in")]
    [InlineData("{\"select\":{\"same\":{\"set\":{\"select\":{\"in\":\"statusCards\"}}}}}", "select/same/set/select/in")]
    [InlineData("{\"select\":{\"same\":{\"set\":{\"select\":{\"in\":\"encounterDeck\"}}}}}", "select/same/set/select/in")]
    [InlineData("{\"select\":{\"except\":{\"select\":{}}}}", "select/except")]
    [InlineData("{\"select\":{\"notCopyOf\":\"revealed\"}}", "select/notCopyOf")]
    public void ARelationTheSelectorCannotEvaluateIsRefusedAtLoad(string json, string path)
    {
        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Cards(Selector(json), Location));

        Assert.Contains(path, failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{\"same\":{\"set\":\"this\"}}")]
    [InlineData("{\"notSame\":{\"copy\":\"this\"}}")]
    public void ATriggerRoleAndAnActivitySourceTakeNoRelation(string criteria)
    {
        // The occurrence holds no fact for a relation, and an activity's card is read wherever it is.
        var value = ((AbilityValue.Map)Selector("{\"select\":" + criteria + "}")).Entry("select")!;

        Assert.Throws<AbilityException>(() => { AbilityCardFilterLowering.Role(value, Location); });
        Assert.Throws<AbilityException>(() => { AbilityCardFilterLowering.Source(value, Location); });
    }

    [Fact]
    public void EachKeyLowersToOneRelationOverItsReference()
    {
        var filter = Lower("{\"kind\":\"ally\",\"same\":{\"copy\":\"chosen\",\"set\":\"exhausted\"},"
            + "\"notSame\":{\"set\":\"theVillain\",\"copy\":{\"select\":{\"kind\":\"minion\",\"notSame\":{\"copy\":\"this\"}}}}}");

        Assert.Equal(
            [AbilityCardRelationKind.SameSet, AbilityCardRelationKind.SameCopy, AbilityCardRelationKind.NotSameSet, AbilityCardRelationKind.NotSameCopy],
            filter.Relations.Select(relation => relation.Kind));
        Assert.IsType<AbilityCardSelection.Receipt>(filter.Relations[0].Reference);
        Assert.Equal(new AbilityCardSelection.Bound(AbilityCardBinding.Chosen), filter.Relations[1].Reference);
        Assert.Equal(new AbilityCardSelection.Query(AbilityCardQuery.Villain), filter.Relations[2].Reference);
        var nested = Assert.IsType<AbilityCardSelection.Filtered>(filter.Relations[3].Reference).Filter;
        Assert.Equal([CardKind.Minion], nested.Kinds);
        Assert.Equal(new AbilityCardRelation(AbilityCardRelationKind.NotSameCopy, new AbilityCardSelection.Bound(AbilityCardBinding.This)),
            Assert.Single(nested.Relations));
        Assert.True(filter.ReadsRelation);
        Assert.False(filter.KeepsEveryCard);
    }

    [Rule("rr:encounter-set")]
    [Rule("rr:identity-specific-card.2")]
    [Fact]
    public void SameSetKeepsCardsPrintedInTheSetOfAReferencedCard()
    {
        // rr:identity-specific-card.2: an identity's accompanying cards "share a set icon with
        // that identity". rr:encounter-set: "An encounter set is a grouping of encounter cards."
        var (world, source) = Board();
        var cat = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var fury = world.CreateCard("01084", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var daggers = world.CreateCard("01046", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var minion = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var villain = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        var related = Related(AbilityCardRelationKind.SameSet, new AbilityCardSelection.Bound(AbilityCardBinding.This));
        var unrelated = Related(AbilityCardRelationKind.NotSameSet, new AbilityCardSelection.Bound(AbilityCardBinding.This));

        // Aunt May, the source, is printed in the Spider-Man set: so are his identity and Black Cat.
        Assert.Equal([world.Seats[0].IdentityCard, source, cat], Evaluate(world, source).Every(related));
        Assert.Equal([world.Seats[1].IdentityCard, fury, daggers, minion, villain],
            [.. Evaluate(world, source).Every(unrelated).OrderBy(card => card.ObjectId)]);
        Assert.Equal([minion], Evaluate(world, source).Every(Select(new AbilityCardFilter([CardKind.Minion])
        {
            Relations = [new(AbilityCardRelationKind.SameSet, new AbilityCardSelection.Query(AbilityCardQuery.Villain))],
        })));
    }

    [Rule("rr:encounter-set")]
    [Fact]
    public void ACardPrintedInNoSetSharesASetWithNoCard()
    {
        // Nick Fury and Avengers Mansion print no set: neither is in the other's, nor in its own. Ours.
        var (world, _) = Board();
        var fury = world.CreateCard("01084", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var mansion = world.CreateCard("01091", world.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0));

        Assert.Empty(Evaluate(world, fury).Every(Related(AbilityCardRelationKind.SameSet, new AbilityCardSelection.Bound(AbilityCardBinding.This))));
        Assert.Contains(mansion, Evaluate(world, fury).Every(Related(AbilityCardRelationKind.NotSameSet, new AbilityCardSelection.Bound(AbilityCardBinding.This))));
        Assert.Contains(fury, Evaluate(world, fury).Every(Related(AbilityCardRelationKind.NotSameSet, new AbilityCardSelection.Bound(AbilityCardBinding.This))));
    }

    [Rule("rr:copy")]
    [Fact]
    public void ACopySharesTitleAndSubtitleAndACardIsACopyOfItself()
    {
        // rr:copy: "A second copy of a card is any other card that shares the same title and
        // subtitle (if any)". Black Cat (Felicia Hardy) and the minion Black Cat, with no subtitle, differ.
        var (world, _) = Board();
        var felicia = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var second = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(1), cardOwner: 1));
        var untitled = world.CreateCard("60169", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(1)));
        AbilityCardSelection.Filtered Allies(AbilityCardRelationKind kind) => Select(new AbilityCardFilter([CardKind.Ally, CardKind.Minion])
        {
            Relations = [new(kind, new AbilityCardSelection.Bound(AbilityCardBinding.This))],
        });

        Assert.Equal([felicia, second], Evaluate(world, felicia).Every(Allies(AbilityCardRelationKind.SameCopy)));
        Assert.Equal([untitled], Evaluate(world, felicia).Every(Allies(AbilityCardRelationKind.NotSameCopy)));
        // "Another copy" leaves the card itself out with except.
        Assert.Equal([second], Evaluate(world, felicia).Every(Select(new AbilityCardFilter([CardKind.Ally])
        {
            Except = new AbilityCardSelection.Bound(AbilityCardBinding.This),
            Relations = [new(AbilityCardRelationKind.SameCopy, new AbilityCardSelection.Bound(AbilityCardBinding.This))],
        })));
    }

    [Rule("rr:encounter-set")]
    [Fact]
    public void ARelationHoldsWithAnyOfSeveralReferencedCardsAndAnEmptyReferenceKeepsNoneOrAll()
    {
        var (world, source) = Board();
        var cat = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var daggers = world.CreateCard("01046", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var minion = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var suit = world.CreateCard("01107", world.AreaOf(DeckType.SideSchemesArea, PlayArea.Villains));
        // The reference names an ally of the Spider-Man set and a minion of the Rhino set.
        var both = Select(new AbilityCardFilter([CardKind.Ally, CardKind.Minion]));
        var none = Select(new AbilityCardFilter([CardKind.Obligation]));
        AbilityCardSelection.Filtered Others(AbilityCardRelationKind kind, AbilityCardSelection reference) =>
            Select(new AbilityCardFilter([CardKind.Support, CardKind.Upgrade, CardKind.EncounterSideScheme]) { Relations = [new(kind, reference)] });

        Assert.Equal([source, suit], [.. Evaluate(world, source).Every(Others(AbilityCardRelationKind.SameSet, both)).OrderBy(card => card.ObjectId)]);
        Assert.Equal([daggers], Evaluate(world, source).Every(Others(AbilityCardRelationKind.NotSameSet, both)));
        Assert.Empty(Evaluate(world, source).Every(Others(AbilityCardRelationKind.SameSet, none)));
        Assert.Empty(Evaluate(world, source).Every(Others(AbilityCardRelationKind.SameCopy, none)));
        Assert.Equal(3, Evaluate(world, source).Every(Others(AbilityCardRelationKind.NotSameSet, none)).Count);
        Assert.Equal(3, Evaluate(world, source).Every(Others(AbilityCardRelationKind.NotSameCopy, none)).Count);
        Assert.NotNull(cat);
        Assert.NotNull(minion);
    }

    [Rule("rr:tuck.1")]
    [Rule("rr:encounter-set")]
    [Fact]
    public void ACountOverTheCardsBeneathKeepsThoseOfTheTargetedSchemesSet()
    {
        // 52010 Outwit: "+1 THW for each card tucked under her from the same encounter set as the
        // thwarted scheme." The cards beneath are read by their faces, as the filter reads them.
        var (world, source) = Board();
        var identity = world.Seats[0].IdentityCard;
        var scheme = world.CreateCard("01107", world.AreaOf(DeckType.SideSchemesArea, PlayArea.Villains));
        var hard = world.CreateCard("01104", world.AreaOf(DeckType.EncounterDiscardPile));
        var mercenary = world.CreateCard("01101", world.AreaOf(DeckType.EncounterDiscardPile));
        var foreign = world.CreateCard("01009", world.Seats[0].Hand);
        foreach (var card in new[] { hard, mercenary, foreign }) BeneathCards.Place(world, card, identity, faceUp: false, "test", []);
        var occurrence = new Occurrence(1, [], Target: scheme.ObjectId);
        var context = new AbilityQueryContext(world, source, occurrence, 0, source.Incarnation, null, null, null, []);
        var tucked = Select(new AbilityCardFilter([])
        {
            Areas = [AbilitySearchArea.Beneath],
            AttachedTo = new AbilityCardSelection.Bound(AbilityCardBinding.You),
            Relations = [new(AbilityCardRelationKind.SameSet, new AbilityCardSelection.Bound(AbilityCardBinding.TriggerTarget))],
        });

        Assert.Equal([hard, mercenary], [.. new AbilitySelectorEvaluation(context).Every(tucked).OrderBy(card => card.ObjectId)]);
    }

    [Rule("rr:in-play-and-out-of-play.10")]
    [Fact]
    public void AReferencedCardLyingFacedownRaises()
    {
        // No rule says the set or title of a facedown card is known to compare.
        var (world, source) = Board();
        var identity = world.Seats[0].IdentityCard;
        var hidden = world.CreateCard("01104", world.AreaOf(DeckType.EncounterDiscardPile));
        BeneathCards.Place(world, hidden, identity, faceUp: false, "test", []);
        var facedown = world.CreateCard("01046", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        facedown.TurnFaceDown();
        var beneath = Select(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.Beneath], AttachedTo = new AbilityCardSelection.Bound(AbilityCardBinding.You) });

        Assert.Throws<RulesNotImplementedException>(() => Evaluate(world, source).Every(Related(AbilityCardRelationKind.SameSet, beneath)));
        Assert.Throws<RulesNotImplementedException>(() => Evaluate(world, source).Every(
            Related(AbilityCardRelationKind.NotSameCopy, Select(new AbilityCardFilter([CardKind.Upgrade])))));
        // A facedown candidate is read by its face, as every criterion reads it.
        Assert.Contains(facedown, Evaluate(world, source).Every(Related(AbilityCardRelationKind.NotSameSet, new AbilityCardSelection.Bound(AbilityCardBinding.This))));
    }

    [Rule("rr:leaves-play.1")]
    [Fact]
    public void AProjectedBoardNamesNoReferencedCardAStepTookOutOfPlayUnlessItsBindingFollowsIt()
    {
        var (world, source) = Board();
        var cat = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var minion = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var scheme = world.CreateCard("01107", world.AreaOf(DeckType.SideSchemesArea, PlayArea.Villains));
        var context = Admission(world, source, new Occurrence(1, [], Target: minion.ObjectId));
        var state = new AreaProjectionState(context);
        var byThis = Allies(new AbilityCardSelection.Bound(AbilityCardBinding.This));
        var byTarget = Schemes(new AbilityCardSelection.Bound(AbilityCardBinding.TriggerTarget));
        var bySelection = Schemes(Select(new AbilityCardFilter([CardKind.Minion])));

        Assert.Equal([cat], AbilityProjectedStateQueries.ProjectedEvery(byThis, state, context));
        Assert.Equal([scheme], AbilityProjectedStateQueries.ProjectedEvery(byTarget, state, context));
        Assert.Equal([scheme], AbilityProjectedStateQueries.ProjectedEvery(bySelection, state, context));

        // The source and the minion leave play on the projection. `this` still names the card it
        // was, as it does on the board; the minion is no longer the target, nor selected.
        state.Departed.Add(source.ObjectId);
        state.Departed.Add(minion.ObjectId);
        Assert.Equal([cat], AbilityProjectedStateQueries.ProjectedEvery(byThis, state, context));
        Assert.Empty(AbilityProjectedStateQueries.ProjectedEvery(byTarget, state, context));
        Assert.Empty(AbilityProjectedStateQueries.ProjectedEvery(bySelection, state, context));
        Assert.Equal([scheme], new AbilitySelectorEvaluation(context.Query).Every(byTarget));
        Assert.Equal([scheme], new AbilitySelectorEvaluation(context.Query).Every(bySelection));

        // Put into play again, the source is a new copy and `this` names nothing.
        state.SourceReferenceCurrent = false;
        Assert.Empty(AbilityProjectedStateQueries.ProjectedEvery(byThis, state, context));
    }

    [Rule("rr:leaves-play.1")]
    [Fact]
    public void ATraceNamesNoReferencedCardItDiscardedUnlessItsBindingFollowsIt()
    {
        var (world, source) = Board();
        var cat = world.CreateCard("01002", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0));
        var minion = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var scheme = world.CreateCard("01107", world.AreaOf(DeckType.SideSchemesArea, PlayArea.Villains));
        var scope = new AbilityAdmission.AbilityAdmissionScope(Admission(world, source, new Occurrence(1, [], Target: minion.ObjectId)));
        var byThis = Allies(new AbilityCardSelection.Bound(AbilityCardBinding.This));
        var byTarget = Schemes(new AbilityCardSelection.Bound(AbilityCardBinding.TriggerTarget));
        var bySelection = Schemes(Select(new AbilityCardFilter([CardKind.Minion])));

        var still = new AbilitySelectorTraceContext(-1, scope, [], [], [], []);
        Assert.True(AbilitySelectorTrace.TraceSelectorMatches(byThis, cat, still));
        Assert.True(AbilitySelectorTrace.TraceSelectorMatches(byTarget, scheme, still));
        Assert.True(AbilitySelectorTrace.TraceSelectorMatches(bySelection, scheme, still));

        var discarded = new AbilitySelectorTraceContext(-1, scope, [source.ObjectId, minion.ObjectId], [], [], []);
        Assert.True(AbilitySelectorTrace.TraceSelectorMatches(byThis, cat, discarded));
        Assert.False(AbilitySelectorTrace.TraceSelectorMatches(byTarget, scheme, discarded));
        Assert.False(AbilitySelectorTrace.TraceSelectorMatches(bySelection, scheme, discarded));
    }

    private static AbilityCardSelection.Filtered Allies(AbilityCardSelection reference) =>
        Select(new AbilityCardFilter([CardKind.Ally]) { Relations = [new(AbilityCardRelationKind.SameSet, reference)] });

    private static AbilityCardSelection.Filtered Schemes(AbilityCardSelection reference) =>
        Select(new AbilityCardFilter([CardKind.EncounterSideScheme]) { Relations = [new(AbilityCardRelationKind.SameSet, reference)] });

    [Theory]
    [InlineData("{\"kind\":\"ally\",\"same\":{\"set\":\"this\"}}", "an ally from the same set as this card in play")]
    [InlineData("{\"kind\":\"ally\",\"notSame\":{\"set\":\"theVillain\"}}", "an ally not from the same set as the villain in play")]
    [InlineData("{\"kind\":\"minion\",\"same\":{\"copy\":\"chosen\"}}", "a minion that is a copy of the chosen card in play")]
    [InlineData("{\"kind\":\"obligation\",\"notSame\":{\"copy\":\"revealed\"}}", "an obligation that is not a copy of a card already named in play")]
    public void ADescriptionStatesEachRelationFromItsRecord(string filter, string candidate) =>
        Assert.Equal(candidate, AbilityCardFilterPhrases.Candidate(Lower(filter)));

    [Fact]
    public void AnAnalysisReadsWhatARelationsReferenceReads()
    {
        var chosen = Select(Lower("{\"kind\":\"ally\",\"same\":{\"set\":\"chosen\"}}"));
        var yours = Select(Lower("{\"kind\":\"ally\",\"notSame\":{\"copy\":{\"select\":{\"kind\":\"upgrade\",\"controller\":\"you\"}}}}"));
        var printed = Select(Lower("{\"kind\":\"ally\",\"same\":{\"set\":\"theVillain\"}}"));

        Assert.True(AbilityBindingAnalysis.BindingCanChange(chosen));
        Assert.False(AbilityBindingAnalysis.BindingCanChange(printed));
        Assert.True(AbilityPlayerBindingAnalysis.Contains(yours));
        Assert.False(AbilityPlayerBindingAnalysis.Contains(printed));
        Assert.True(AbilityCardFilterChanges.MembershipCanChange(printed.Filter));
        Assert.False(AbilityCardFilterChanges.ChangesOnlyWithCardsInPlay(printed.Filter));
    }

    private static AbilityCardSelection.Filtered Related(AbilityCardRelationKind kind, AbilityCardSelection reference) =>
        Select(new AbilityCardFilter([]) { Relations = [new(kind, reference)] });

    private static AbilityCardSelection.Filtered Select(AbilityCardFilter filter) => new(filter);

    private static AbilitySelectorEvaluation Evaluate(World world, Card source) => new(Context(world, source));

    private static AbilityQueryContext Context(World world, Card source) =>
        new(world, source, new Occurrence(1, []), 0, source.Incarnation, null, null, null, []);

    private static AbilityAdmissionContext Admission(World world, Card source, Occurrence occurrence) =>
        new(AuthoredCards.Program, world.ResourceAbilities,
            new AbilityExpressionContext(new AbilityQueryContext(world, source, occurrence, 0, source.Incarnation, null, null, null, []),
                ImmutableDictionary<string, long>.Empty, [], "", 0, false, null), new(), null);

    private static AbilityCardFilter Lower(string filter) =>
        ((AbilityCardSelection.Filtered)AbilityLowering.Cards(Selector("{\"select\":" + filter + "}"), Location)).Filter;

    private static AbilityValue Selector(string json) => AbilityCatalog.Parse(
        $$"""
        { "cards": [ { "card": "01005", "abilities": [ {
          "trigger": { "event": "WhenActionTriggered", "timing": "Action", "subject": "this" },
          "effect": { "heal": { "cards": {{json}}, "amount": 1 } }
        } ] } ] }
        """).Abilities[0].Effect.Require("cards");

    private static (World World, Card Source) Board()
    {
        var world = new World(Cards, 2);
        for (int i = 0; i < 2; i++)
        {
            var seat = world.CreateSeat($"p{i}");
            seat.IdentityCard = world.CreateCard(i == 0 ? "01001a" : "01010a", seat.Hero);
        }
        return (world, world.CreateCard("01006", world.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0)));
    }
}
