using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Rules.Tests.Play;

public sealed class ActiveAttackTests : AttackTestBase
{
    [Theory]
    [InlineData(Outcome.PlayersWin)]
    [InlineData(Outcome.VillainWins)]
    public void TerminalGamesHaveNoActiveAttackEvenWithRetainedCombatState(Outcome result)
    {
        var world = Board(Printed(atk: 3, boost: 0));
        world.Activity.Restore(world.Activity.State with { Attack = new EnemyAttack(world.TheCardIn(DeckType.VillainArea)!.ObjectId,
            0, world.Seats[0].IdentityCard.ObjectId), Activation = new EnemyActivation(world.TheCardIn(DeckType.VillainArea)!.ObjectId, 0, Attacking: true) });
        Assert.NotNull(ActiveAttack.From(world));
        world.Finish(result);
        Assert.Null(ActiveAttack.From(world));
    }

    [Fact]
    public void AttackOwnershipSpansAllWindowsAndEndsWithItsOwner()
    {
        var facts = Printed(atk: 3, boost: 0);
        var world = Board(facts);
        var observer = new ActiveObserver();
        Assert.Null(ActiveAttack.From(world));
        var events = new List<GameEvent>();
        var defense = Assert.IsType<Prompt>(Sequence.Work(world, facts, observer, events));
        Assert.Equal(Question.Defender, defense.Asking);
        Assert.Equal(world.Seats[0].IdentityCard.ObjectId, ActiveAttack.From(world)!.Target);
        Sequence.Answer(world, facts, observer, defense, Decision.Decline, events);
        Sequence.Finish(world, facts, observer, events);

        Assert.Contains(Steps.AttackInitiated, observer.Conditions);
        Assert.Contains("WhenBoostCardsFlipped", observer.Conditions);
        Assert.Contains(BoostFaceupOperation.Faceup, observer.Conditions);
        Assert.Contains(Steps.DamageWouldBeDealt, observer.Conditions);
        Assert.Contains(Steps.AttackEnds, observer.Conditions);
        Assert.NotNull(world.FinishedAttack);
        Assert.Null(ActiveAttack.From(world));
    }

    [Fact]
    public void DefenderRetargetsTheLiveAttackBeforeConsequences()
    {
        var facts = Printed(atk: 3, boost: 0);
        var world = Board(facts);
        var ally = world.CreateCard("ally", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0)));
        var events = new List<GameEvent>();
        var abilities = new NoCardAbilities();
        var defense = Assert.IsType<Prompt>(Sequence.Work(world, facts, abilities, events));
        Sequence.Answer(world, facts, abilities, defense, Decision.Take(ally.ObjectId), events);
        Assert.Equal(ally.ObjectId, ActiveAttack.From(world)!.Target);
    }

    [Fact]
    public void EndResponseKeepsItsAttackAcrossNestedChoicesButNotAfterRemoval()
    {
        // Synthetic suspension of the engine's final attack occurrence.
        var world = Board(Printed(atk: 3, boost: 0));
        world.Agenda.Abandon();
        int hero = world.Seats[0].IdentityCard.ObjectId;
        int villain = world.TheCardIn(DeckType.VillainArea)!.ObjectId;
        world.Activity.Restore(world.Activity.State with { Attack = new EnemyAttack(villain, 0, hero), Activation = new EnemyActivation(villain, 0, Attacking: true) });
        world.Agenda.Add(new PhaseStep(new AttackCompletionOperation(), Round: 1, Number: 6));
        world.Agenda.Begin(world, world.Facts);
        world.Agenda.Advance();
        Attack.End(world, []);
        world.Agenda.Advance();
        world.Agenda.Now(new PhaseStep(new AbilityContinuationAgendaOperation(AbilityContinuationStage.Choose), 1, 7));
        Assert.Equal(new ActiveAttack(villain, hero) { Identity = new(-1, true) }, ActiveAttack.From(world));
        world.Agenda.Abandon();
        Assert.NotNull(world.FinishedAttack);
        Assert.Null(ActiveAttack.From(world));
    }

    [Fact]
    public void NestedPlayerAttackOwnsItsWindowThenReturnsToOuterAttack()
    {
        // Synthetic nested agenda ownership: no claimed printed card ability.
        var world = Board(Printed(atk: 3, boost: 0));
        int hero = world.Seats[0].IdentityCard.ObjectId;
        int villain = world.TheCardIn(DeckType.VillainArea)!.ObjectId;
        world.Activity.Restore(world.Activity.State with { Attack = new EnemyAttack(villain, 0, hero), Activation = new EnemyActivation(villain, 0, Attacking: true) });
        world.CharacterAttack = new CharacterAttack(hero, villain, 0);
        var step = new PhaseStep(new CharacterAttackOperation(Attack: world.CharacterAttack), Round: 1, Number: 3);
        world.Agenda.Now(step);
        world.Agenda.Begin(world, world.Facts);
        Assert.Equal(new ActiveAttack(hero, villain) { Identity = new(Moment.Id(step.Round, step.Number, step.Index), false) }, ActiveAttack.From(world));
        world.Agenda.Advance();
        world.Agenda.Advance();
        Assert.Equal(new ActiveAttack(hero, villain) { Identity = new(Moment.Id(step.Round, step.Number, step.Index), false) }, ActiveAttack.From(world));
        world.Agenda.Advance();
        Assert.Equal(new ActiveAttack(villain, hero) { Identity = new(-1, true) }, ActiveAttack.From(world));
        world.Activity.Restore(world.Activity.State with { Attack = null });
        world.Agenda.Abandon();
        Assert.Null(ActiveAttack.From(world));
        Assert.NotNull(world.CharacterAttack);
    }

    [Fact]
    public void AQueuedResponsePowerRetainsItsEnclosingFinishedAttack()
    {
        // Synthetic response ownership: the pending nested power retains the
        // enemy attack that caused it, even after that enemy attack has ended.
        var facts = Printed(atk: 3, boost: 0);
        var world = Board(facts);
        world.Agenda.Abandon();
        var hero = world.Seats[0].IdentityCard;
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        world.Activity.Restore(world.Activity.State with { Attack = null, FinishedAttack = new EnemyAttack(villain.ObjectId, 0, hero.ObjectId) });
        var origin = Occurrence.ForAttack(
            123, [Steps.AttackEnds], world, facts, villain.ObjectId, hero.ObjectId, 0);

        Assert.True(BasicPowerInitiation.CardAttack(world, facts,
            new(0, hero, villain, 1, "response") { Performer = hero, Origin = origin }, []));

        Assert.Equal(new ActiveAttack(villain.ObjectId, hero.ObjectId), ActiveAttack.From(world));
        world.Agenda.Abandon();
        Assert.Null(ActiveAttack.From(world));
    }

    private sealed class ActiveObserver : NoCardAbilities
    {
        public HashSet<string> Conditions { get; } = [];

        public override IReadOnlyList<PendingAbility> Waiting(
            World world, Occurrence occurrence, WindowKind window)
        {
            if (occurrence.Is("WhenBoostCardsFlipped"))
            {
                Assert.NotNull(ActiveAttack.From(world));
                Conditions.UnionWith(occurrence.Conditions);
            }
            if (occurrence.Actor < 0) return [];
            var active = Assert.IsType<ActiveAttack>(ActiveAttack.From(world));
            Assert.Equal(occurrence.Actor, active.Source);
            if (occurrence.Is(BoostFaceupOperation.Faceup))
            {
                // Faceup targets the boost card; the enclosing attack retains its victim.
                Assert.Equal(occurrence.Subject, occurrence.Target);
                if (window == WindowKind.Interrupt)
                    Assert.Equal(DeckType.BoostingArea, world.Cards[occurrence.Target].Area.Type);
                Assert.Equal(world.Seats[0].IdentityCard.ObjectId, active.Target);
            }
            else Assert.Equal(occurrence.Target, active.Target);
            Conditions.UnionWith(occurrence.Conditions);
            return [];
        }
    }

    [Rule("rr:lasting-effects.6")]
    [Rule("rr:attack-enemy-activation.step.6")]
    [Theory]
    [InlineData(true, Steps.AttackInitiated, true)]
    [InlineData(true, Steps.DamageDealt, true)]
    [InlineData(true, Steps.AttackEnds, false)]
    [InlineData(false, Steps.AttackEnds, false)]
    [InlineData(false, Steps.AttackInitiated, false)]
    [InlineData(false, Steps.DamageDealt, false)]
    public void TheAttackPeriodIsOpenFromInitiationUntilItsEnd(bool liveEnemyAttack, string condition, bool open)
    {
        // "Can only be initiated during that time period." An attack must be in
        // progress, and the window after an attack ends is outside that attack:
        // an attack that ended inside a live enemy attack does not lend its
        // window the enemy attack's period.
        var world = Board(Printed(atk: 3, boost: 0));
        world.Agenda.Abandon();
        int villain = world.TheCardIn(DeckType.VillainArea)!.ObjectId;
        int hero = world.Seats[0].IdentityCard.ObjectId;
        if (liveEnemyAttack)
            world.Activity.Restore(new EnemyActivationState(
                new EnemyActivation(villain, 0, Attacking: true), new EnemyAttack(villain, 0, hero)));

        Assert.Equal(open, Activities.For(world, new Occurrence(1, [condition]), ActivityKind.Attack) is not null);
    }

    [Rule("rr:lasting-effects.6")]
    [Fact]
    public void ACharacterAttackPeriodClosesWhenItsOccurrenceEnds()
    {
        var world = Board(Printed(atk: 3, boost: 0));
        world.Agenda.Abandon();
        int villain = world.TheCardIn(DeckType.VillainArea)!.ObjectId;
        int hero = world.Seats[0].IdentityCard.ObjectId;
        var unrelated = new Occurrence(9, [Steps.DamageDealt]);
        Assert.Null(Activities.For(world, unrelated, ActivityKind.Attack));
        // A character attack's own occurrence carries its initiation and, once
        // it ends, its end.
        Assert.Null(Activities.For(world, new Occurrence(8, [Steps.AttackInitiated, Steps.AttackEnds]), ActivityKind.Attack));
        world.CharacterAttack = new CharacterAttack(hero, villain, 0);
        world.Agenda.Now(new PhaseStep(new CharacterAttackOperation(Attack: world.CharacterAttack), Round: 1, Number: 3));
        var owner = world.Agenda.Begin(world, world.Facts);

        Assert.NotNull(Activities.For(world, unrelated, ActivityKind.Attack));
        owner.Also(Steps.AttackEnds);
        Assert.Null(Activities.For(world, unrelated, ActivityKind.Attack));
        world.Finish(Outcome.PlayersWin);
        Assert.Null(Activities.For(world, new Occurrence(1, [Steps.AttackInitiated]), ActivityKind.Attack));
    }
}
