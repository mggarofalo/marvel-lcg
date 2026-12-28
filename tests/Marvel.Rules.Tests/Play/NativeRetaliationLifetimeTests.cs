using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Rules.Tests.Play;

public sealed class NativeRetaliationLifetimeTests : AttackTestBase
{
    // The duration "until the end of this attack": the effect lasts for the attack in progress.
    private const string ThisAttack = "this attack";

    [Rule("rr:lasting-effects.5")]
    [Rule("rr:attack-enemy-activation.step.6")]
    [Rule("rr:retaliate-x.1")]
    [Theory]
    [InlineData(ThisAttack, 0, 1)]
    [InlineData(TimingPoints.EndOfPhase, 2, 1)]
    [InlineData(TimingPoints.EndOfPhase, 2, 0)]
    [InlineData(null, 2, 1)]
    public void CompletionReadsLiveKeywordAfterExplicitDurationExpiry(string? until, int damage, int attack)
    {
        // rr:lasting-effects.5: "A lasting effect expires as soon as the timing
        // point specified by its duration is reached." rr:retaliate-x.1:
        // "After this character is attacked, deal X damage to the attacker."
        // This synthetic grant says UNTIL end of attack, not "for this attack".
        var facts = Printed(atk: attack, boost: 0);
        var world = Board(facts);
        var hero = world.Seats[0].IdentityCard;
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        // The attack has begun, so "this attack" names it: the first prompt asks for a defender.
        var abilities = new NoCardAbilities();
        var defender = Sequence.Work(world, facts, abilities, [])!;
        world.Effects.Register(new ContinuousEffect(EffectSource.LastingEffect,
            "retaliate", 2, Affects: hero.ObjectId, Lasts: until == ThisAttack
                ? Duration.During(Activity.OfEnemy(world.Activation!.Id)) : new Duration(Until: until)));

        Sequence.Answer(world, facts, abilities, defender, Decision.Decline, []);
        Finish(world, facts, abilities);

        Assert.Equal(damage, villain.Damage);
        Assert.Equal(attack, hero.Damage);
        Assert.Equal(until == ThisAttack ? 0 : 2,
            StateFields.Modified(world, hero, "retaliate", facts, 1));
    }
}
