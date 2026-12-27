using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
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
    public void AnAreaOutsidePlayIsNotDecidedByAProjection()
    {
        // A projection records what left an area and not what arrived, so it does not answer.
        var (context, _, _) = Dealt();
        var discarded = Exists(new AbilityCardFilter([]) { Areas = [AbilitySearchArea.YourDiscardPile] });

        Assert.Null(AbilityProjectedConditions.Test(discarded, new AreaProjectionState(context), context));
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
