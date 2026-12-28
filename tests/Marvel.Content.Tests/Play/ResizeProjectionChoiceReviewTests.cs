using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Xunit;

namespace Marvel.Content.Tests.Play;

// Synthetic uncertainty: a named-form choice may change the later branch.
public sealed class ResizeProjectionChoiceReviewTests : CoreCardTestBase
{
    [Fact]
    public void NamedFormChoicePreservesTheReachableAlterEgoBranch()
    {
        var world = Hero("01019a,01019b");
        var hero = world.Seats[0].IdentityCard;
        var query = new AbilityQueryContext(world, hero, new Occurrence(1, []), 0,
            hero.Incarnation, null, null, null, []);
        var expression = new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty,
            [], "", 0, false, null);
        var context = new AbilityAdmissionContext(AbilityLowering.Book(AbilityCatalog.Parse("{\"cards\":[]}")),
            world.ResourceAbilities, expression, new() { PriorStepMayMutate = true, PriorFormsMayChange = 1 }, null);
        var projection = new AbilityAreaProjection([], null, new HashSet<DeckType>(), context, 1);
        var choice = new AbilityEffect.Choose([
            new AbilityEffect.ChangeForm(AbilityPlayer.You, new AbilityFormDestination.Form(Forms.AlterEgo)),
            new AbilityEffect.Sequence([])], ["change", "stay"]);
        var self = new AbilityCardSelection.Bound(AbilityCardBinding.You);
        var branch = new AbilityEffect.Conditional(new AbilityCondition.InForm(AbilityPlayer.You, new(Forms.AlterEgo)),
            new AbilityEffect.GrantTrait(self, "SYNTHETIC", false, new AbilityGrantPeriod.Until("endOfPhase")), null);
        var states = projection.TraceSequence([choice, branch], [new AreaProjectionState(context)]);
        Assert.Contains(states, state => state.HasTrait(context, hero, "SYNTHETIC"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NamedFormAlternativesRetainTheirOwnFaceAndFollowingBranch(bool repeat)
    {
        var world = Hero("01019a,01019b");
        var hero = world.Seats[0].IdentityCard;
        var query = new AbilityQueryContext(world, hero, new Occurrence(1, []), 0,
            hero.Incarnation, null, null, null, []);
        var expression = new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty,
            [], "", 0, false, null);
        var context = new AbilityAdmissionContext(AbilityLowering.Book(AbilityCatalog.Parse("{\"cards\":[]}")),
            world.ResourceAbilities, expression, new(), null);
        var projection = new AbilityAreaProjection([], null, new HashSet<DeckType>(), context, 1);
        var choice = new AbilityEffect.Choose([
            new AbilityEffect.ChangeForm(AbilityPlayer.You, new AbilityFormDestination.Form(Forms.AlterEgo)),
            new AbilityEffect.Sequence([])], ["change", "stay"]);
        var self = new AbilityCardSelection.Bound(AbilityCardBinding.You);
        var branch = new AbilityEffect.Conditional(new AbilityCondition.InForm(AbilityPlayer.You, new(Forms.AlterEgo)),
            new AbilityEffect.GrantTrait(self, "SYNTHETIC", false, new AbilityGrantPeriod.Until("endOfPhase")), null);
        var states = projection.Trace(choice, [new AreaProjectionState(context)], repetitions: repeat ? 2 : 1);
        states = projection.Trace(branch, states);

        Assert.Equal(2, states.Count);
        var changed = Assert.Single(states, state => state.FaceOf(hero) == "01019b");
        var stayed = Assert.Single(states, state => state.FaceOf(hero) == "01019a");
        Assert.True(changed.HasTrait(context, hero, "SYNTHETIC"));
        Assert.False(stayed.HasTrait(context, hero, "SYNTHETIC"));
        Assert.Equal("01019a", hero.FaceId);
    }

    [Fact]
    public void RepeatedNamedFormChoicePreservesMultiplierAndInputState()
    {
        var world = Hero("01019a,01019b");
        var hero = world.Seats[0].IdentityCard;
        var query = new AbilityQueryContext(world, hero, new Occurrence(1, []), 0,
            hero.Incarnation, null, null, null, []);
        var expression = new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty,
            [], "", 0, false, null);
        var context = new AbilityAdmissionContext(AbilityLowering.Book(AbilityCatalog.Parse("{\"cards\":[]}")),
            world.ResourceAbilities, expression, new(), null);
        var projection = new AbilityAreaProjection([], null, new HashSet<DeckType>(), context, 1);
        var self = new AbilityCardSelection.Bound(AbilityCardBinding.You);
        var choice = new AbilityEffect.Choose([
            new AbilityEffect.Sequence([
                new AbilityEffect.ChangeForm(AbilityPlayer.You, new AbilityFormDestination.Form(Forms.AlterEgo)),
                new AbilityEffect.Damage(self, new AbilityNumber.Constant(1), false)]),
            new AbilityEffect.Sequence([])], ["change and damage", "stay"]);
        var input = new AreaProjectionState(context);

        var states = projection.Trace(choice, [input], repetitions: 2, baseMultiplier: 2);

        Assert.Equal(3, states.Count);
        Assert.Contains(states, state => state.FaceOf(hero) == "01019a" && state.DamageOf(hero) == 0);
        Assert.Contains(states, state => state.FaceOf(hero) == "01019b" && state.DamageOf(hero) == 2);
        Assert.Contains(states, state => state.FaceOf(hero) == "01019b" && state.DamageOf(hero) == 4);
        Assert.Equal("01019a", input.FaceOf(hero));
        Assert.Equal(0, input.DamageOf(hero));
        Assert.Equal(0, hero.Damage);
    }

    [Fact]
    public void UnresolvedCardChoiceDoesNotBorrowTheLiveForm()
    {
        var world = Hero("01019a,01019b");
        var hero = world.Seats[0].IdentityCard;
        var query = new AbilityQueryContext(world, hero, new Occurrence(1, []), 0,
            hero.Incarnation, null, null, null, []);
        var expression = new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty,
            [], "", 0, false, null);
        var context = new AbilityAdmissionContext(AbilityLowering.Book(AbilityCatalog.Parse("{\"cards\":[]}")),
            world.ResourceAbilities, expression, new(), null);
        var projection = new AbilityAreaProjection([], null, new HashSet<DeckType>(), context, 1);
        var choice = new AbilityEffect.ChooseCard(new AbilityCardSelection.Bound(AbilityCardBinding.You),
            new AbilityEffect.ChangeForm(AbilityPlayer.You, new AbilityFormDestination.Form(Forms.AlterEgo)));

        var error = Assert.Throws<RulesNotImplementedException>(() =>
            projection.Trace(choice, [new AreaProjectionState(context)]));
        Assert.Contains("unresolved card choice", error.Message, StringComparison.Ordinal);
        Assert.Equal("01019a", hero.FaceId);
    }
}
