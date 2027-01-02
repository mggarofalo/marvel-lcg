using static Marvel.Cards.Run.AbilityEffectStructure;
using static Marvel.Cards.Run.AbilityPaymentRules;
using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

/// <summary>Admits and resolves card abilities in interrupt and response windows.</summary>
internal static class AbilityWindowResolution
{
    /// <inheritdoc/>
    internal static IReadOnlyList<PendingAbility> Waiting(this AbilityResolutionExecution execution,
        World world, Occurrence occurrence, WindowKind window)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(occurrence);
        return AbilityOfferHandles.Assign(AbilityWindowAdmission.Waiting(
                execution.program, world, occurrence, window, execution.resourceAbilities)
            .Select(candidate => new PendingAbility(
                candidate.Card.ObjectId, candidate.Ability.Trigger.Timing,
                candidate.Controller, candidate.Ordinal)
            {
                Would = candidate.Ability.Trigger.Would,
                EventPlay = EffectiveCards.Kind(candidate.Card, world.Facts) == CardKind.Event
                    ? occurrence.EventPlay(candidate.Card.ObjectId) : 0,
                TriggeringThreat = candidate.TriggeringThreat,
                TriggeringAttack = candidate.TriggeringAttack, TriggeringDefeat = candidate.TriggeringDefeat,
            }), world.Cards.Count);
    }

    internal static AbilityExecutionResult Resolve(this AbilityResolutionExecution execution,
        World world, Occurrence occurrence, PendingAbility ability, Decision answer) =>
        world.Agenda.Executions.Run(occurrence, ability,
            invocation => execution.Resolve(world, invocation, answer));

    internal static AbilityExecutionResult Resolve(this AbilityResolutionExecution execution,
        World world, AbilityExecution invocation, Decision answer) =>
        ResolveCore(execution, world, invocation, answer, null);

    internal static AbilityExecutionResult ResolveReplacement(this AbilityResolutionExecution execution,
        World world, AbilityExecution invocation, Decision answer, DamageReplacement replacement) =>
        ResolveCore(execution, world, invocation, answer, replacement);

    private static AbilityExecutionResult ResolveCore(AbilityResolutionExecution execution,
        World world, AbilityExecution invocation, Decision answer, DamageReplacement? replacement)
    {
        world.Agenda.Executions.RequireActive(invocation);
        return PrepareWindow(execution, world, invocation.Occurrence, invocation.Ability,
            answer, replacement)(invocation);
    }

    internal static Func<AbilityExecution, AbilityExecutionResult> PrepareWindow(
        this AbilityResolutionExecution execution, World world, Occurrence occurrence,
        PendingAbility ability, Decision answer, DamageReplacement? replacement = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(answer);
        var card = world.Cards[ability.Card];
        var found = execution.Pending(card, ability);
        AbilityUnprojectedEffects.Require(found.Effect);
        if (found.Trigger.Damage == DamageTriggerCondition.Taken
            && !DamageWindowEligibility.HasRemainingDamage(world, occurrence))
            throw new RulesNotImplementedException("no damage remains for this interrupt");
        var events = new List<GameEvent>();

        // **Who "you" is, which is not who may trigger it.**
        // `PendingAbility.Player` is control -- `rr:ability.8` lets any player
        // use an optional ability on an encounter card, so an encounter card's
        // is the scenario. That is the right answer to "whose opportunity is
        // this" and the wrong one to "who does the card mean by *you*".
        //
        // `rr:you-your.7` is explicit for the case this arrived on: "for
        // abilities that trigger 'after [enemy] attacks you,' 'you' refers to
        // the attacked player, even if that player defended with an ally." The
        // attacked player is the occurrence's, so an ability on a card nobody
        // owns resolves as the player the occurrence happened to. `.16` is not
        // in the way -- it says an encounter card's ability is not performed by
        // that player's identity, which is about who acts, not about who the
        // word points at.
        int resolving = ability.Player >= 0 ? ability.Player : occurrence.Player;
        var cast = CreateAbilityState(world, card, occurrence, resolving, events, found)
            with { TriggeringAttack = ability.TriggeringAttack, TriggeringDefeat = ability.TriggeringDefeat, DamageReplacement = replacement };
        cast.TriggeringThreat = ability.TriggeringThreat;
        if (!execution.WhenHolds(found, cast))
            throw new RulesNotImplementedException(
                $"'{card.FaceId}' cannot initiate this ability while its printed condition is false");
        EnsureAvailable(execution, world, card, found, occurrence);
        var paid = Paid(world, card, found, resolving, answer);
        cast = cast.ForReachability(cast.Reachability with { PaymentCost = paid.Cost });
        if (!CanPayAbility(execution, world, card, paid, resolving)
            || !CanInitiateAbility(execution, card, paid, resolving, cast, answer))
            return invocation => invocation.Finish(events);

        // `rr:initiating-abilities` keeps the steps apart, and step 5 pays
        // before step 6 resolves. Nothing here can abort for want of resources,
        // because step 3 -- `Payable`, when the ability was offered -- already
        // asked whether the cost could be paid at all. What it cannot check is
        // that the player named a payment that works, and `CardPlay.Spend`
        // refuses one that does not.
        if (AbilityRecipientCommitment.Validate(execution, cast, found, answer.Targets) is not null)
            cast.Results[AbilityRecipientCommitment.PendingRecipient] = answer.Targets[0];
        var payment = AbilityWindowActivation.Prepare(execution, cast, found, answer);
        return invocation =>
        {
            world.Agenda.Executions.RequireActive(invocation);
            cast.EnterExecution(invocation);
            cast.TrackResolution(ability.Ordinal);
            if (!AbilityWindowActivation.Pay(execution, cast, ability, payment))
            {
                cast.CompleteResolution();
                AbilityWindowReceipt.Emit(cast, found, ability.Ordinal);
                return invocation.Report(events);
            }
            AbilityWindowActivation.Execute(execution, cast, found, ability);
            AbilityWindowReceipt.Emit(cast, found, ability.Ordinal);
            return invocation.Report(events);
        };
    }

    // rr:cost.9: a number the payer defines makes the cost the removal of exactly that many,
    // and that cost is the one checked and admitted (rr:cost.6). A mandatory ability has no
    // payer's answer, and its cost is refused as one that needs a decision.
    private static CompiledCardAbility Paid(World world, Card card, CompiledCardAbility found, int resolving, Decision answer) =>
        AbilityTypes.IsMandatory(found.Trigger.Timing) || resolving < 0 ? found
            : AbilityChosenCounters.Answered(world, card, resolving, found, answer.DefinedValues);

    private static AbilityResolutionState CreateAbilityState(
        World world, Card card, Occurrence occurrence, int resolving,
        List<GameEvent> events, CompiledCardAbility ability)
    {
        var cast = new AbilityResolutionState(world, card, occurrence, resolving, events)
        {
            Tier = ability.Trigger.Timing,
        };
        return cast.ForReachability(cast.Reachability with
        {
            PaymentMayMutate = !ability.Cost.IsEmpty
                || EffectiveCards.Kind(card, world.Facts) == CardKind.Event,
            PaymentCost = ability.Cost,
        });
    }

    private static void EnsureAvailable(
        AbilityResolutionExecution execution, World world, Card card,
        CompiledCardAbility ability, Occurrence occurrence)
    {
        if (AbilityAvailability.Available(
            world, card, ability,
            AbilityAvailability.IndexOf(execution.program, card, ability), occurrence)) return;
        throw new RulesNotImplementedException(
            $"'{card.FaceId}' has reached its printed maximum for this ability's period");
    }

    private static bool CanPayAbility(
        AbilityResolutionExecution execution, World world, Card card,
        CompiledCardAbility ability, int resolving)
    {
        // Forced abilities pay their printed arrow cost, but the timing window
        // cannot choose a non-automatic payment on a player's behalf.
        if (AbilityTypes.IsMandatory(ability.Trigger.Timing) && !ability.Cost.IsEmpty)
        {
            if (!MandatoryCostIsAutomatic(ability.Cost))
            {
                throw new RulesNotImplementedException(
                    $"'{card.FaceId}' has a mandatory ability whose "
                    + $"'{(ability.Cost is [var only] ? only.OperationName() : "and")}' cost requires a player decision");
            }
            return Payable(world, card, resolving, ability, execution.program, execution.resourceAbilities);
        }
        if (CounterCostsPayable(world, card, resolving, ability.Cost)) return true;
        throw new RulesNotImplementedException(
            $"'{card.FaceId}' can no longer pay this ability's cost");
    }

    private static bool CanInitiateAbility(
        AbilityResolutionExecution execution, Card card,
        CompiledCardAbility ability, int resolving, AbilityResolutionState cast, Decision answer)
    {
        if (resolving < 0 || execution.CanInitiate(ability, cast,
            ability.Cost is [AbilityCostEffect.ChooseCards { Exhausts: true }] ? answer.Targets : null)) return true;
        // A mandatory ability with no target is reached but does nothing.
        if (AbilityTypes.IsMandatory(ability.Trigger.Timing)) return false;
        throw new RulesNotImplementedException(
            $"'{card.FaceId}' cannot initiate this ability in the current state");
    }

}
