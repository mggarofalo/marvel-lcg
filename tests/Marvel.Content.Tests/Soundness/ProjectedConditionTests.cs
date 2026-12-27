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
        Assert.False(AbilityProjectedConditions.Test(discarded, state, context, arrivalsFollowed: true));
        state.Departed.Add(mover.ObjectId);
        state.Arrived[mover.ObjectId] = (DeckType.DiscardPile, 0);

        Assert.True(AbilityProjectedConditions.Test(discarded, state, context, arrivalsFollowed: true));
    }

    [Fact]
    public void ACardAProjectedStepTookOutOfPlayIsNotInPlayAndDamageIsReadAsProjected()
    {
        var (context, mover, identity) = Dealt();
        var inPlay = new AbilityCondition.IsInPlay(new AbilityCardSelection.Bound(AbilityCardBinding.This));
        var damaged = new AbilityCondition.AtLeast(
            new AbilityNumber.CardValue(new AbilityCardSelection.Bound(AbilityCardBinding.You), AbilityCardNumberProperty.Damage),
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
        var projection = new AbilityAreaProjection([], null, new HashSet<DeckType>(), context, 1);

        projection.TraceCost(new AbilityCost.ReturnSourceToHand(), state);

        Assert.Equal((DeckType.HandsArea, 0), state.Arrived[mover.ObjectId]);
        Assert.Equal((DeckType.DiscardPile, 0), state.Arrived[attached.ObjectId]);
        Assert.Contains(attached.ObjectId, state.Departed);
    }

    private static AbilityCondition.Exists Exists(AbilityCardFilter filter) =>
        new(new AbilityCardSelection.Filtered(filter));

    private static (AbilityAdmissionContext Context, Card Mover, Card Identity) Dealt()
    {
        var runner = AuthoredCards.Runner();
        var scene = SoundnessScenes.Deal("dealt", runner);
        var mover = scene.Find(new SceneCard(SoundnessBook.Mover));
        var occurrence = new Occurrence(0, [Steps.TurnAction], Subject: mover.ObjectId, Player: 0);
        var query = new AbilityQueryContext(scene.World, mover, occurrence, 0, mover.Incarnation, null, null, null, []);
        var expressions = new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty, [], string.Empty, -1, false, null);
        return (new AbilityAdmissionContext(AuthoredCards.Program, runner, expressions, new AbilityReachabilityContext(), Power: null),
            mover, scene.World.Seats[0].IdentityCard);
    }
}
