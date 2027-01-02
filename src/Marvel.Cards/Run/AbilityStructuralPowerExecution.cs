using static Marvel.Cards.Run.AbilityPowerSuspension;
using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Rules.Prompts;
using Marvel.Rules.Play;

using static Marvel.Cards.Run.AbilityStructuralExecution;
using static Marvel.Cards.Run.AbilityStructuralPowerExecution;
using static Marvel.Cards.Run.AbilityStructuralFlowExecution;
namespace Marvel.Cards.Run;

// One immutable read of a live resolution. The executor refreshes it after every
// command, so structural decisions never retain a stale view of the board.

/// <summary>Owns typed, deterministic traversal of structural effect nodes.</summary>
internal static class AbilityStructuralPowerExecution
{
    internal static AbilityStructuralTransition Power(
        AbilityStructuralContext context, AbilityEffect.Power power,
        Card? target = null, IReadOnlyList<Card>? targets = null, long amount = -1)
    {
        string verb = power.Kind switch
        {
            AbilityPowerKind.Attack => BasicPowers.AttackVerb,
            AbilityPowerKind.Thwart => BasicPowers.ThwartVerb,
            _ => throw new InvalidOperationException("A defense power is not scheduled"),
        };
        // rr:labeled-ability.4: the ability is "a thwart made by that player's identity".
        // The existing targetless power lifecycle retains independent effects;
        // the paid choice never authorizes a replacement scheme.
        bool departed = AbilitySchemeCostBinding.HasDeparted(context.Program, context.AbilityFace,
            power, context.Expressions.Bindings);
        target = ResolveTarget(context, power, target, departed);
        if (!departed && target is null && RequiresTarget(power))
            return new Unsupported($"'{context.SourceFace}' cannot find the target of its {verb}");

        var selected = PowerAdmission(context, power, target, targets);
        if (AbilityPowerSuspension.SuspendsPowerEffect(
            power.Effect, selected, bindingMayChange: amount >= 0))
        {
            return new Unsupported(
                $"'{context.SourceFace}' suspends inside a {verb.ToLowerInvariant()}, which is not implemented");
        }

        if (target is not null && AbilityIndependentAttack.HasIndependentCancellation(power)
            && !AbilityIndependentAttack.CanAttack(context.Expressions.World,
                context.Player, context.Expressions.Source, target)) target = null;
        return SchedulePower(context, power, target, targets, amount, verb);
    }

    private static bool RequiresTarget(AbilityEffect.Power power) =>
        power.Target is not null || power.Kind switch
        {
            AbilityPowerKind.Thwart => false,
            // An attack that names no enemy and counts none takes them from its damage sentences.
            AbilityPowerKind.Attack => power.TargetCount is not null,
            _ => true,
        };

    private static Card? ResolveTarget(AbilityStructuralContext context, AbilityEffect.Power power,
        Card? target, bool departed) => departed ? null
        : target ?? (power.Target is { } selector ? Find(selector, context) : null);

    private static AbilityStructuralTransition SchedulePower(
        AbilityStructuralContext context, AbilityEffect.Power power, Card? target,
        IReadOnlyList<Card>? targets, long amount, string verb)
    {
        var abilities = Abilities(context);
        var addresses = abilities
            .Where(ability => context.Tier is null || ability.Trigger.Timing == context.Tier)
            .Select((ability, index) => (Ability: ability, Index: index))
            .SelectMany(candidate => AbilityAdmission.PowerEffects(candidate.Ability.Effect, verb)
                .Select((wrapper, ordinal) =>
                    (candidate.Index, Ordinal: ordinal, Wrapper: wrapper)))
            .Where(candidate => ReferenceEquals(candidate.Wrapper, power))
            .ToList();
        if (addresses.Count != 1)
        {
            return new Unsupported(
                $"'{context.SourceFace}' {verb.ToLowerInvariant()} has {addresses.Count} reconstructable authored locations");
        }

        var address = addresses[0];
        return new SchedulePowerCommand(
            power, verb, target, [.. targets ?? (target is null ? [] : new[] { target })], amount,
            address.Index, address.Ordinal);
    }

    private static AbilityAdmissionContext PowerAdmission(
        AbilityStructuralContext context, AbilityEffect.Power power, Card? target, IReadOnlyList<Card>? targets)
    {
        var selected = target is null ? context.Admission() : context.Admission().WithSelection(target);
        return power.TargetCount is null && power.Name is null ? selected
            : selected.WithPowerTargets(power, targets ?? (target is null ? [] : new[] { target }));
    }

    internal static AbilityStructuralTransition ThwartAll(
        AbilityStructuralContext context, AbilityEffect.ThwartGroup group)
    {
        var schemes = AbilityThwartTargets.Among(Every(group.Schemes, context), context.Expressions.World, context.Player, context.Expressions.Source);
        return schemes.Count == 0
            ? new Complete(context.Frames)
            : Power(context, group.Thwart, schemes[0], schemes);
    }

    internal static AbilityStructuralTransition Activation(
        AbilityStructuralContext context, AbilityEffect.ActivateEnemies activation,
        IReadOnlyList<Card>? ordered = null)
    {
        Card? against = activation.Against is { } named ? Find(named, context) : null;
        int seat = ActivationSeat(context, activation, against);
        bool attack = seat >= 0 && Attacks(context, activation, seat);
        if (SettledBeforeEnemies(context, activation, against, seat, attack) is { } settled) return settled;

        var enemies = ordered ?? ActivationCandidates(context, activation);
        if (enemies.Count > 1 && ordered is null)
            return AskFor(context, activation);

        var targets = ActivationTargets(context, activation, enemies, seat);
        return new ScheduleActivationsCommand(activation, attack, targets, against?.ObjectId ?? -1);
    }

    // rr:activation.1: "If the player is in hero form, the villain attacks." rr:activation.2:
    // "If the player is in alter-ego form, the villain schemes." An effect that names no kind
    // reads the attacked player's form here, when it schedules its activations. Reading it at
    // this moment and not as each activation begins is ours.
    private static bool Attacks(
        AbilityStructuralContext context, AbilityEffect.ActivateEnemies activation, int seat) =>
        activation.Kind switch
        {
            AbilityActivationKind.Attack => true,
            AbilityActivationKind.Scheme => false,
            AbilityActivationKind.ByForm => Forms.In(context.Expressions.World,
                context.Expressions.World.Seats[seat], context.Expressions.World.Facts, Forms.Hero),
            _ => throw new InvalidOperationException("Unknown activation kind"),
        };

    // The attacked player decides the activation before any enemy is chosen.
    private static AbilityStructuralTransition? SettledBeforeEnemies(AbilityStructuralContext context,
        AbilityEffect.ActivateEnemies activation, Card? against, int seat, bool attack)
    {
        if (seat < 0)
            return new Unsupported(
                $"'{context.SourceFace}' initiates an enemy attack against a character with no attacked player");
        if (attack && AgainstEliminatedPlayer(context, activation, seat))
            return new ScheduleActivationsCommand(activation, attack, [], -1);
        return HasCurrentActivationTarget(activation, against) ? null
            : new Unsupported($"'{context.SourceFace}' cannot resolve its explicit attacked character");
    }

    // rr:player-elimination.5: "If a player is eliminated partway through the resolution
    // of an ability, resolve the entire ability." rr:player-elimination.6: "Effects that
    // refer to the players in the game ignore eliminated players", and
    // rr:player-elimination.step.5: "Eliminated players no longer participate in the game",
    // so no enemy attacks an eliminated player. An engaged-hero attack takes each enemy's
    // engaged player instead. A scheme is not skipped: rr:scheme-enemy-activation.step.3
    // places threat on the main scheme without a player, and ruling 79c57a49f6e38fe0 has an
    // eliminated player finish Metal Shards "by placing the magnet counter on the main
    // scheme" while skipping the main scheme's "you" response.
    private static bool AgainstEliminatedPlayer(
        AbilityStructuralContext context, AbilityEffect.ActivateEnemies activation, int seat) =>
        !activation.EngagedHero && context.Expressions.World.Seats[seat].Eliminated;

    // An omitted target uses the attacked identity. A retained explicit target
    // must still be that in-play incarnation; it never authorizes a substitute.
    private static bool HasCurrentActivationTarget(
        AbilityEffect.ActivateEnemies activation, Card? against) =>
        activation.Against is null
            || (against is not null && DeckTypes.IsInPlay(against.Area.Type));

    private static int ActivationSeat(
        AbilityStructuralContext context, AbilityEffect.ActivateEnemies activation, Card? against) =>
        activation.Against switch
        {
            AbilityCardSelection.Bound { Binding: AbilityCardBinding.Defeater } =>
                AbilityCardQueries.DefeatingPlayer(context.Expressions.Bindings),
            AbilityCardSelection.Bound { Binding: AbilityCardBinding.TriggerActor } =>
                context.Expressions.Occurrence.ActorFacts?.Controller ?? World.Scenario,
            AbilityCardSelection.Bound { Binding: AbilityCardBinding.TriggerTarget } =>
                context.Expressions.Occurrence.TargetFacts?.Controller ?? World.Scenario,
            // rr:attack-enemy-activation.1.1: an ability may attack "an ally that
            // player controls". Ordinary selections use the current controller;
            // occurrence bindings above retain their captured causal controller.
            _ => against is null ? context.Player
                : CardControl.ControllerOf(context.Expressions.World, against),
        };

    private static ImmutableArray<ActivationTarget> ActivationTargets(
        AbilityStructuralContext context, AbilityEffect.ActivateEnemies activation,
        IReadOnlyList<Card> enemies, int seat) =>
        [
            .. enemies.Select(enemy => new ActivationTarget(
                    enemy, activation.EngagedHero ? enemy.Area.PlayArea.Player : seat))
                .Where(target => target.Seat >= 0
                    && (!activation.EngagedHero || Forms.In(
                        context.Expressions.World,
                        context.Expressions.World.Seats[target.Seat],
                        context.Expressions.World.Facts, Forms.Hero))),
        ];

    internal static List<Card> ActivationCandidates(
        AbilityStructuralContext context, AbilityEffect.ActivateEnemies activation) =>
        Every(activation.Enemies, context).Where(enemy => !activation.Dynamic
            || context.Expressions.Results.GetValueOrDefault($"dynamicActivation:{enemy.ObjectId}") == 0).ToList();

    internal static ImmutableArray<CompiledCardAbility> Abilities(
        AbilityStructuralContext context) =>
        string.Equals(context.AbilityFace, context.Expressions.Source.FaceId,
            StringComparison.Ordinal)
            ? [.. AbilityProgramQueries.On(context.Program, context.Expressions.Source)]
            : context.Program.On(context.AbilityFace);

    internal static AbilityDamageAndThreatContext DamageContext(AbilityStructuralContext context) =>
        new(context.Expressions, context.Program, context.Trigger, [], context.AbilityActor, null, context.Power,
            context.HasContinuation, null, null, 0, context.ThreatAbilities);

    internal static Prompt DescribeTopForHand(AbilityStructuralContext context, AbilityEffect.ChooseTopForHand top)
    {
        if (top.RestToBottom && AbilityTopForHandBottomOrder.Ordering(context.Expressions.Results))
            return AbilityTopForHandBottomOrder.Describe(context);
        var cards = TopCards(context.Expressions.World.Seats[context.Player].Deck, top.Count);
        string consequence = top.RestToBottom
            ? $"Add 1 of these {cards.Count} cards to your hand and place the others on the bottom of your deck in an order you choose."
            : $"Add 1 of these {cards.Count} cards to your hand and discard the others.";
        return new Prompt(context.PromptOwner, Question.Element, TimingPriority.Untimed, Steps.TurnAction,
            $"{context.SourceFace}: choose a top card", false,
            cards.Select(card => new Affordance(card.ObjectId, ChooseVerb,
                card.ObjectId, context.Player, card.FaceId, Description: consequence)
            {
                DisplayLabel = EffectiveCards.Title(card, context.Expressions.World.Facts),
                CommitLabel = $"Add {EffectiveCards.Title(card, context.Expressions.World.Facts)} to hand",
            }).ToList())
        {
            ExposesConcealedCandidates = true,
            PublicKind = PublicDecisionKind.CardLook,
            ContextCardIds = [context.Expressions.Source.ObjectId],
            DisplayQuestion = $"{context.Expressions.World.Facts.Title(context.SourceFace)}: choose a card to add to your hand",
            Description = consequence,
        };
    }

    internal static AbilityStructuralTransition AnswerTopForHand(
        AbilityStructuralContext context, AbilityEffect.ChooseTopForHand top, Decision answer)
    {
        var cards = TopCards(context.Expressions.World.Seats[context.Player].Deck, top.Count);
        return answer.IsDecline || cards.All(card => card.ObjectId != answer.Affordance)
            ? new Unsupported($"'{context.SourceFace}' did not offer card {answer.Affordance} among its top cards")
            : new ChooseTopForHandCommand(answer.Affordance, [.. cards.Select(card => card.ObjectId)]);
    }

    internal static Prompt DescribeDiscardShuffle(
        AbilityStructuralContext context, AbilityEffect.ChooseDiscardToShuffle discard) =>
        AbilityDiscardShuffleDescription.Describe(context, discard);

    internal static AbilityStructuralTransition AnswerDiscardShuffle(
        AbilityStructuralContext context, AbilityEffect.ChooseDiscardToShuffle discard, Decision answer) =>
        AbilityDiscardShuffleDescription.Answer(context, discard, answer);
}
