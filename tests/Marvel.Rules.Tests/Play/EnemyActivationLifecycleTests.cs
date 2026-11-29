using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Rules.Tests.Play;

public sealed class EnemyActivationLifecycleTests : AttackTestBase
{
    [Rule("rr:activation")]
    [Fact]
    public void AnAttackCannotExistWithoutItsOwnAttackActivation()
    {
        // "Whenever an enemy attacks or schemes, it is considered to have
        // activated." An attack is always that enemy's attack activation.
        var (world, villain, hero) = Ready();
        var attack = new EnemyAttack(villain, 0, hero);

        Assert.Throws<InvalidOperationException>(() =>
            world.Activity.Restore(new EnemyActivationState() with { Attack = attack }));
        Assert.Throws<InvalidOperationException>(() => world.Activity.Restore(
            new EnemyActivationState(new EnemyActivation(villain, 0, Attacking: false), attack)));
        Assert.Throws<InvalidOperationException>(() => world.Activity.Restore(
            new EnemyActivationState(new EnemyActivation(hero, 0, Attacking: true), attack)));
        Assert.Null(world.Attack);

        world.Activity.Restore(new EnemyActivationState(new EnemyActivation(villain, 0, Attacking: true), attack));
        Assert.Same(attack, world.Attack);
    }

    [Rule("rr:defend-defense.2")]
    [Fact]
    public void ABasicDefenseNamesADefender()
    {
        // The basic defense reduces damage by the defending hero's DEF.
        var world = Board(Printed(atk: 3, boost: 0), players: 2);
        int villain = world.TheCardIn(DeckType.VillainArea)!.ObjectId;
        int hero = world.Seats[0].IdentityCard.ObjectId;
        var activation = new EnemyActivation(villain, 0, Attacking: true);

        Assert.Throws<InvalidOperationException>(() => world.Activity.Restore(
            new EnemyActivationState(activation, new EnemyAttack(villain, 0, hero, BasicDefense: true))));
        world.Activity.Restore(new EnemyActivationState(activation,
            new EnemyAttack(villain, 0, hero, Defender: hero, BasicDefense: true)));
        Assert.True(world.Attack!.BasicDefense);
    }

    [Rule("rr:attack-enemy-activation.5")]
    [Fact]
    public void PreparingTheSameImminentAttackAgainKeepsItsRevisions()
    {
        // The initiation window and initiation both prepare the imminent attack;
        // the second preparation is the same attack, not a fresh one.
        var world = Board(Printed(atk: 3, boost: 0), players: 2);
        var step = world.Agenda.Current!.Value;
        Attack.Prepare(world, world.Facts, step);
        Attack.AlsoResolveAgainstEachOtherHero(world);

        Attack.Prepare(world, world.Facts, step);

        Assert.Equal([1], world.Attack!.RemainingPlayers);
        Assert.Equal(step.ActivationId, world.Activation!.Id);
    }

    [Rule("rr:activation.8")]
    [Fact]
    public void AnotherActivationCannotBePreparedWhileOneIsResolving()
    {
        // "If an effect initiates an activation during the resolution of another
        // activation, the newly initiated activation resolves after the current
        // activation has finished resolving."
        var world = Board(Printed(atk: 3, boost: 0));
        var step = world.Agenda.Current!.Value;
        Attack.Prepare(world, world.Facts, step);
        var minion = world.CreateCard("villain", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));

        var nested = Assert.Throws<RulesNotImplementedException>(() => Attack.Prepare(world, world.Facts,
            new PhaseStep(new EnemyAttackOperation(), 1, 2, Subject: minion.ObjectId, Seat: 0)
                { ActivationId = step.ActivationId + 1 }));
        Assert.Contains("rr:activation.8", nested.Message, StringComparison.Ordinal);
        Assert.Throws<RulesNotImplementedException>(() => Attack.Prepare(world, world.Facts,
            step with { ActivationId = step.ActivationId + 1 }));
        Assert.Equal(step.Subject, world.Attack!.Enemy);
        Assert.Equal(step.ActivationId, world.Activation!.Id);
    }

    [Rule("rr:activation.8")]
    [Fact]
    public void AnAttackCannotBePreparedWhileADifferentSchemeIsResolving()
    {
        var (world, villain, hero) = Ready();
        world.Activity.Restore(new EnemyActivationState() with
        {
            Activation = new EnemyActivation(villain, 0, Attacking: false, Id: 4),
        });

        Assert.Throws<RulesNotImplementedException>(() => Attack.Prepare(world, world.Facts,
            new PhaseStep(new EnemyAttackOperation(), 1, 2, Subject: villain, Seat: 0) { ActivationId = 5 }));
        Assert.Null(world.Attack);
        Assert.NotEqual(hero, world.Activation!.Enemy);
    }

    [Rule("rr:attack-enemy-activation")]
    [Fact]
    public void MovingToTheNextHeroLeavesTheActivationAgainstItsFirstPlayer()
    {
        // No rule moves the activation with a multi-hero attack's next target;
        // keeping it against the player it was initiated against is ours.
        var world = Board(Printed(atk: 3, boost: 0), players: 2);
        Attack.Prepare(world, world.Facts, world.Agenda.Current!.Value);
        Attack.AlsoResolveAgainstEachOtherHero(world);

        Attack.NextTarget(world, 1);

        Assert.Equal(1, world.Attack!.Player);
        Assert.Equal(0, world.Activation!.Player);
        Assert.Empty(world.Attack.RemainingPlayers);
    }

    [Rule("rr:defend-defense.5")]
    [Fact]
    public void AnotherPlayersDefenderMovesTheActivationToThatPlayer()
    {
        // "If a player defends against an enemy attack that targets a
        // different player [...] by resolving a defense ability, the defending
        // player becomes the new target of that attack."
        var world = Board(Printed(atk: 3, boost: 0), players: 2);
        Attack.Prepare(world, world.Facts, world.Agenda.Current!.Value);
        var defender = world.Seats[1].IdentityCard;

        Attack.BeginDefenseAbility(world, 1);

        Assert.Equal(1, world.Attack!.Player);
        Assert.Equal(defender.ObjectId, world.Attack.Defender);
        Assert.Equal(1, world.Activation!.Player);
    }

    [Rule("rr:attack-enemy-activation.step.6")]
    [Fact]
    public void EndingTheAttackMovesItAndItsActivationToFinished()
    {
        var world = Board(Printed(atk: 3, boost: 0));
        Attack.Prepare(world, world.Facts, world.Agenda.Current!.Value);
        var attack = world.Attack;
        var activation = world.Activation!;

        Attack.End(world, []);

        Assert.Null(world.Attack);
        Assert.Null(world.Activation);
        Assert.Equal(attack, world.FinishedAttack);
        Assert.Equal(activation.Id, world.FinishedActivation!.Id);
        Assert.NotNull(world.FinishedActivation.CompletedAttack);
    }

    [Rule("rr:stun-stunned.1")]
    [Fact]
    public void CancellingAPreparedAttackTakesItsExtraTargetsWithIt()
    {
        var world = Board(Printed(atk: 3, boost: 0), players: 2);
        var step = world.Agenda.Current!.Value;
        Attack.Prepare(world, world.Facts, step);
        Attack.AlsoResolveAgainstEachOtherHero(world);

        Attack.CancelPrepared(world, step.Subject);

        Assert.Null(world.Attack);
        Assert.Null(world.Activation);
    }

    [Rule("rr:activation.7")]
    [Fact]
    public void CompletingAStillLiveActivationReportsItsReceiptAndEndsItsAttack()
    {
        // The completion reads the activation's own receipt and leaves no
        // activation, attack or receipt behind it.
        var (world, villain, hero) = Ready();
        world.Agenda.Abandon();
        world.Activity.Restore(new EnemyActivationState(
            new EnemyActivation(villain, 0, Attacking: true, Id: 7, DamageDealt: 2),
            new EnemyAttack(villain, 0, hero)));
        world.Agenda.Add(new PhaseStep(
            new ActivationCompletionOperation(ActivationCompletionKind.CompleteAttackActivation),
            1, 2, Subject: villain, Seat: 0, Plan: true) { ActivationId = 7 });
        var abilities = new CompletionRecorder();

        Sequence.Finish(world, world.Facts, abilities, []);

        Assert.Equal(2, Assert.Single(abilities.Results).DamageDealt);
        Assert.Null(world.Activation);
        Assert.Null(world.Attack);
        Assert.Null(world.FinishedActivation);
    }

    private static (World World, int Villain, int Hero) Ready()
    {
        var world = Board(Printed(atk: 3, boost: 0));
        return (world, world.TheCardIn(DeckType.VillainArea)!.ObjectId, world.Seats[0].IdentityCard.ObjectId);
    }
}
