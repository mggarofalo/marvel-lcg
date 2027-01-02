using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>What <c>exists</c> over the general selector answers on a board projected through earlier steps.</summary>
public sealed class ProjectedConditionTests
{
    [Fact]
    public void ACardAProjectedStepTookOutOfPlayNoLongerExists()
    {
        // rr:in-play-and-out-of-play.4: a selection without areas reads only cards in play.
        var (context, mover, _) = Dealt();
        var titled = Exists(new AbilityCardFilter([]) { Title = "Black Cat" });
        var state = new AreaProjectionState(context);

        Assert.True(AbilityProjectedConditions.Test(titled, state, context));
        state.Departed.Add(mover.ObjectId);

        Assert.False(AbilityProjectedConditions.Test(titled, state, context));
    }

    [Fact]
    public void AnIdentityAProjectedStepTurnedIsReadByItsOtherFace()
    {
        // rr:form-change-form: a player is in hero or alter-ego form, never both.
        var (context, _, identity) = Dealt();
        var hero = Exists(new AbilityCardFilter([CardKind.Hero]));
        var alterEgo = Exists(new AbilityCardFilter([CardKind.AlterEgo]));
        var state = new AreaProjectionState(context);

        Assert.False(AbilityProjectedConditions.Test(hero, state, context));
        Assert.True(AbilityProjectedConditions.Test(alterEgo, state, context));
        state.SetFace(identity, identity.Faces.Single(face => face != identity.FaceId));

        Assert.True(AbilityProjectedConditions.Test(hero, state, context));
        Assert.False(AbilityProjectedConditions.Test(alterEgo, state, context));
    }

    [Fact]
    public void AnAreaOutsidePlayIsDecidedOnlyByAProjectionThatFollowsArrivals()
    {
        // A projection of effects does not follow a card drawn or taken from a deck, so it does
        // not answer; a traced cost records where each card it moves arrives (rr:discard-pile.2).
        var (context, mover, _) = Dealt();
        var discarded = Exists(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourDiscardPile] });
        var state = new AreaProjectionState(context);

        Assert.Null(AbilityProjectedConditions.Test(discarded, state, context));
        Assert.False(AbilityProjectedConditions.Test(discarded, state, context, new AbilityUnnamedArrivals()));
        state.Departed.Add(mover.ObjectId);
        state.Arrived[mover.ObjectId] = (DeckType.DiscardPile, 0);

        Assert.True(AbilityProjectedConditions.Test(discarded, state, context, new AbilityUnnamedArrivals()));
    }

    [Fact]
    [Rule("rr:discard-pile.2")]
    public void ACardNobodyCanNameIsSelectedOnlyByASelectionWithNoCriterion()
    {
        // "Each discard pile is open information": that a card arrived is public whatever the card
        // is, and whether it is an ally is not known until it is turned up.
        var (context, _, _) = Dealt();
        var any = new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourDiscardPile] };
        var ally = any with { Kinds = [CardKind.Ally] };
        var state = new AreaProjectionState(context);
        var unnamed = new AbilityUnnamedArrivals();
        unnamed.Arrive((DeckType.DiscardPile, 0), 2);

        Assert.True(AbilityProjectedConditions.Test(Exists(any), state, context, unnamed));
        Assert.Null(AbilityProjectedConditions.Test(Exists(ally), state, context, unnamed));
        Assert.True(AbilityProjectedConditions.Test(AtLeast(any, 2), state, context, unnamed));
        Assert.False(AbilityProjectedConditions.Test(AtLeast(any, 3), state, context, unnamed));
        Assert.Null(AbilityProjectedConditions.Test(AtLeast(ally, 1), state, context, unnamed));
        // Another player's pile, and the encounter discard pile, received nothing.
        Assert.False(AbilityProjectedConditions.Test(
            Exists(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.EncounterDiscardPile] }), state, context, unnamed));
    }

    [Fact]
    public void ASelectionKeepsEveryCardOnlyWithNoCriterionButItsAreas()
    {
        // An unnamed card is known to be selected only when nothing is asked of it. Every
        // criterion is listed here, so one added to the filter must be added to this list.
        var areas = new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourDiscardPile] };
        AbilityCardFilter[] narrowed =
        [
            areas with { Kinds = [CardKind.Ally] }, areas with { NemesisMinion = true }, areas with { ControlledByYou = true }, areas with { OwnedByYou = true },
            areas with { EngagedWith = AbilityPlayer.You }, areas with { Trait = "AERIAL" }, areas with { NotTrait = "AERIAL" },
            areas with { Title = "Black Cat" }, areas with { Form = "mass" }, areas with { FaceUp = false }, areas with { Set = "rhino" }, areas with { Classes = ["Justice"] }, areas with { Resource = 'Y' },
            areas with { PlayArea = default(AbilityCardPlayArea) }, areas with { Except = new AbilityCardSelection.Bound(AbilityCardBinding.This) },
            areas with { Relations = [new(AbilityCardRelationKind.NotSameCopy, new AbilityCardSelection.Bound(AbilityCardBinding.This))] },
            areas with { AttachedTo = new AbilityCardSelection.Bound(AbilityCardBinding.This) },
            areas with { CorrespondingTo = new AbilityCardSelection.Bound(AbilityCardBinding.This) },
            areas with { Value = new AbilityCardValueCriterion(new AbilityStatistic.Printed(AbilityPrintedStatistic.Cost), null, 1) },
        ];

        Assert.True(areas.KeepsEveryCard);
        Assert.All(narrowed, filter => Assert.False(filter.KeepsEveryCard));
        // The areas, and the declared area they may name, say where the cards are and ask nothing of a card.
        Assert.True((areas with { Areas = [AbilitySearchArea.Declared], DeclaredArea = new("the_vault", null) }).KeepsEveryCard);
        Assert.Equal(narrowed.Length + 2, typeof(AbilityCardFilter).GetProperties().Count(property => property.CanWrite));
    }

    [Fact]
    [Rule("rr:player-deck.1")]
    public void TheTopOfADeckThatKeepsACardArrivesUnnamedInItsOwnersDiscardPile()
    {
        var (context, _, _) = Dealt();
        var state = new AreaProjectionState(context);
        var unnamed = new AbilityUnnamedArrivals();

        var untraced = AbilityDeckTopCostTrace.Trace(Top(3), context, state, unnamed);

        Assert.Equal(AbilityFacts.None, untraced);
        Assert.Equal(3, unnamed.In((DeckType.DiscardPile, 0)));
        Assert.Empty(state.Departed);
    }

    [Fact]
    [Rule("rr:player-deck.1")]
    [Rule("rr:encounter-deck.1")]
    public void TheLastCardOfADeckLeavesItsDiscardPileEmptyAndDealsAnEncounterCard()
    {
        // "If a player deck empties, the player shuffles their discard pile to make a new deck.
        // That player immediately deals themself one facedown encounter card". On the spent scene
        // that card is the encounter deck's last: "the encounter discard pile is immediately
        // shuffled to create a new encounter deck. When this occurs, place an acceleration token".
        var (context, _, _) = Dealt("spent");
        var state = new AreaProjectionState(context);
        var unnamed = new AbilityUnnamedArrivals();
        var yours = Exists(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourDiscardPile] });
        var encounter = Exists(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.EncounterDiscardPile] });
        Assert.True(AbilityProjectedConditions.Test(yours, state, context, unnamed));
        Assert.True(AbilityProjectedConditions.Test(encounter, state, context, unnamed));

        var untraced = AbilityDeckTopCostTrace.Trace(Top(1), context, state, unnamed);

        Assert.Equal(AbilityFacts.Tokens, untraced);
        Assert.Equal(1, unnamed.In((DeckType.DealtEncounterCardsDeck, 0)));
        Assert.False(AbilityProjectedConditions.Test(yours, state, context, unnamed));
        Assert.False(AbilityProjectedConditions.Test(encounter, state, context, unnamed));
    }

    [Fact]
    public void ACurrentTraitIsReadFromTheCardsInPlayAndWhatTheirConstantAbilitiesRead()
    {
        // No card in play on the dealt scene has a constant ability that reads a pile, a hand or
        // a counter, so no trait there depends on one.
        var (context, _, _) = Dealt();

        Assert.Equal(AbilityFacts.Play, AbilityConstantReads.Of(context));
    }

    [Fact]
    public void ACardAProjectedStepTookOutOfPlayIsNotInPlayAndDamageIsReadAsProjected()
    {
        var (context, mover, identity) = Dealt();
        var inPlay = new AbilityCondition.IsInPlay(new AbilityCardSelection.Bound(AbilityCardBinding.This));
        var damaged = new AbilityCondition.AtLeast(
            AbilityStatistics.Total(new AbilityCardSelection.Bound(AbilityCardBinding.You), AbilityStatistics.Damage),
            new AbilityNumber.Constant(1));
        var state = new AreaProjectionState(context);

        Assert.True(AbilityProjectedConditions.Test(inPlay, state, context));
        Assert.False(AbilityProjectedConditions.Test(damaged, state, context));
        state.Departed.Add(mover.ObjectId);
        state.Damage[identity.ObjectId] = 1;

        Assert.False(AbilityProjectedConditions.Test(inPlay, state, context));
        Assert.True(AbilityProjectedConditions.Test(damaged, state, context));
    }

    [Fact]
    [Rule("rr:leaves-play.2.1")]
    public void ACardDiscardedWithItsHostArrivesInItsOwnersDiscardPileAndAReturnedHostInItsOwnersHand()
    {
        // "Discard each card attached to or tucked under that card." The attachment is one a
        // projected step put on the mover; a discarded card goes to its owner's discard pile.
        var (context, mover, _) = Dealt();
        var attached = context.World.Seats[0].Hand.Cards[0];
        var state = new AreaProjectionState(context);
        state.Entered.Add(attached.ObjectId);
        state.Hosts[attached.ObjectId] = mover.ObjectId;
        var projection = new AbilityAreaProjection([], [], new HashSet<DeckType>(), context, 1);

        projection.TraceCost(Marvel.Content.Tests.Cards.CostJson.Lower("""{"moveCard":{"card":"this","to":"ownerHand"}}"""), state);

        Assert.Equal((DeckType.HandsArea, 0), state.Arrived[mover.ObjectId]);
        Assert.Equal((DeckType.DiscardPile, 0), state.Arrived[attached.ObjectId]);
        Assert.Contains(attached.ObjectId, state.Departed);
    }

    private static AbilityCondition.Exists Exists(AbilityCardFilter filter) =>
        new(new AbilityCardSelection.Filtered(filter));

    private static AbilityCondition.AtLeast AtLeast(AbilityCardFilter filter, long count) =>
        new(new AbilityNumber.Count(new AbilityCardSelection.Filtered(filter)), new AbilityNumber.Constant(count));

    private static (AbilityAdmissionContext Context, Card Mover, Card Identity) Dealt(string name = "dealt")
    {
        var runner = AuthoredCards.Runner();
        var scene = SoundnessScenes.Deal(name, runner);
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var occurrence = new Occurrence(0, [Steps.TurnAction], Subject: mover.ObjectId, Player: 0);
        var query = new AbilityQueryContext(scene.World, mover, occurrence, 0, mover.Incarnation, null, null, null, []);
        var expressions = new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty, [], string.Empty, -1, false, null);
        return (new AbilityAdmissionContext(AuthoredCards.Program, runner, expressions, new AbilityReachabilityContext(), Power: null),
            mover, scene.World.Seats[0].IdentityCard);
    }

    private static AbilityEffect.DiscardTop Top(int count) => Assert.IsType<AbilityEffect.DiscardTop>(Assert.Single(
        Marvel.Content.Tests.Cards.CostJson.Lower("{\"discardTop\":{\"from\":\"yourDeck\",\"count\":" + count + "}}")));
}
