using Marvel.Rules.State;
using Marvel.Rules.Tests.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Rules.Tests.Timing;

/// <summary>An effect bound to one attack, thwart or activation ends with that activity and answers only what happens in it.</summary>
public sealed class ActivityBoundEffectTests
{
    private const string Ends = "WhenAttackEnds";

    // The same number names a player's attack and an enemy's activation; they are different activities.
    private static readonly Activity Players = Activity.OfPlayer(7);
    private static readonly Activity Enemys = Activity.OfEnemy(7);
    private static readonly Activity Another = Activity.OfPlayer(8);

    [Fact]
    [Rule("rr:lasting-effects.5")]
    public void EndingAnActivityEndsWhatLastsForItAndNothingElse()
    {
        // "A lasting effect expires as soon as the timing point specified by its duration is reached."
        var world = Board(out var card);
        Bound(world, card, "mine", Players);
        Bound(world, card, "enemys", Enemys);
        Bound(world, card, "another", Another);
        world.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, "phase", 1, Affects: card.ObjectId,
            Lasts: Duration.UntilEndOf(TimingPoints.EndOfPhase)));

        world.Effects.EndActivity(Players, Ends, []);

        Assert.Equal(["another", "enemys", "phase"], Kinds(world));
    }

    [Theory]
    [InlineData(true, new[] { "waits" })]
    [InlineData(false, new string[0])]
    [Rule("rr:delayed-effect.1")]
    [Rule("rr:consequential-damage.2.1")]
    public void WhatWaitsForAnActivitysEndSurvivesThatEndAndNotAnAbort(bool ended, string[] left)
    {
        // rr:delayed-effect.1: a delayed effect resolves "immediately after" its condition, so it
        // is still registered when the activity's lasting effects have expired. An aborted attack
        // "is not considered to have attacked", so its end never occurs; dropping what waited on
        // it is the engine's reading.
        var world = Board(out var card);
        Bound(world, card, "lasts", Players);
        world.Effects.Register(new ContinuousEffect(EffectSource.DelayedEffect, "waits", 1, Affects: card.ObjectId,
            Lasts: new Duration(OnCondition: Ends) { Activity = Players }));

        world.Effects.EndActivity(Players, ended ? Ends : null, []);

        Assert.Equal(left, Kinds(world));
    }

    [Fact]
    [Rule("rr:delayed-effect.1")]
    public void AConditionInOneActivityIsAnsweredOnlyByWhatWaitsInThatActivityOrInNone()
    {
        var world = Board(out var card);
        foreach (var (kind, activity) in new (string, Activity?)[] { ("mine", Players), ("another", Another), ("enemys", Enemys), ("unbound", null) })
        {
            world.Effects.Register(new ContinuousEffect(EffectSource.DelayedEffect, kind, 1, Affects: card.ObjectId,
                Lasts: new Duration(OnCondition: Ends) { Activity = activity }));
        }

        var due = world.Effects.OccurIn(Ends, Players);

        Assert.Equal(["mine", "unbound"], due.Select(effect => effect.Kind).Order());
        Assert.Equal(["another", "enemys"], Kinds(world));
    }

    private static World Board(out Card card)
    {
        var world = new World(new CardValueFacts(), players: 1);
        var seat = world.CreateSeat("first");
        card = seat.IdentityCard = world.CreateCard("hero", seat.Hero);
        return world;
    }

    private static void Bound(World world, Card card, string kind, Activity activity) =>
        world.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect, kind, 1, Affects: card.ObjectId,
            Lasts: Duration.During(activity)));

    private static IEnumerable<string> Kinds(World world) => world.Effects.Registered.Select(effect => effect.Kind).Order();
}
