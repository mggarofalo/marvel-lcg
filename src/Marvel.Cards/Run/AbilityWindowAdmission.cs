using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

// Read-only trigger-window eligibility shared by live window discovery and
// initiation reachability. It evaluates one occurrence lazily and owns no
// event sink, continuation frame, or runner callback.
internal static class AbilityWindowAdmission
{
    internal sealed record Candidate(
        Card Card, CompiledCardAbility Ability, int Controller, int Ordinal)
    {
        internal Defeated? TriggeringDefeat { get; init; }
        internal Attacked? TriggeringAttack { get; init; }
        internal Occurrence? TriggeringThreat { get; init; }
        internal OccurrenceCard? TriggeringActor { get; init; }
    }

    internal static ImmutableHashSet<int> WaitingCards(
        AbilityProgram program, World world, Occurrence occurrence,
        WindowKind window, IResourceCardAbilities resourceAbilities) =>
        Waiting(program, world, occurrence, window, resourceAbilities)
            .Select(candidate => candidate.Card.ObjectId)
            .ToImmutableHashSet();

    internal static ImmutableArray<Candidate> Waiting(
        AbilityProgram program, World world, Occurrence occurrence,
        WindowKind window, IResourceCardAbilities resourceAbilities, AbilityQueryProjection? projection = null)
    {
        var waiting = ImmutableArray.CreateBuilder<Candidate>();
        foreach (var card in world.Cards)
        {
            waiting.AddRange(CandidatesFor(
                program, world, card, occurrence, window, resourceAbilities, projection));
        }
        return waiting.ToImmutable();
    }

    private static IEnumerable<Candidate> CandidatesFor(
        AbilityProgram program, World world, Card card, Occurrence occurrence,
        WindowKind window, IResourceCardAbilities resourceAbilities, AbilityQueryProjection? projection)
    {
        if (!CanHostWindowAbility(world, card, occurrence)) yield break;
        var written = program.On(card.FaceId);
        for (int index = 0; index < written.Length; index++)
        {
            var ability = written[index];
            foreach (int controller in Players(program, world, ability, card, occurrence))
            {
                int ordinal = written.Take(index).Count(candidate =>
                    candidate.Trigger.Timing == ability.Trigger.Timing);
                var candidate = new Candidate(card, ability, controller, ordinal);
                foreach (var instance in AbilityTriggerInstances.For(world, candidate, occurrence))
                    if (IsWaitingCandidate(program, world, instance, occurrence, window, resourceAbilities, projection))
                        yield return instance;
            }
        }
    }

    private static bool CanHostWindowAbility(World world, Card card, Occurrence occurrence)
    {
        if (EffectiveCards.HasProfile(card) || PrintedText.IsBlanked(world, card)) return false;
        bool playableEvent = CardPlayOrigin.CanPlayEvent(world, card, card.Owner);
        // rr:in-play-and-out-of-play.10: "Facedown cards attached to in-play
        // cards are out of play." Explicit event-play origins remain separate:
        // hand cards need not be faceup to be played.
        return DeckTypes.IsInPlay(card.Area.Type) && card.FaceUp || playableEvent
            || AbilityPendingEntryAdmission.OwnEntry(card, occurrence)
            || IsSpentResource(card, occurrence);
    }

    private static bool IsSpentResource(Card card, Occurrence occurrence) =>
        card.Area.Type == DeckType.DiscardPile && occurrence.Is(ResourceSpentWindow.Condition)
        && occurrence.SpentResourceCards.Any(spent => spent.Card == card.ObjectId
            && spent.Incarnation == card.Incarnation);

    private static bool IsWaitingCandidate(
        AbilityProgram program, World world, Candidate candidate,
        Occurrence occurrence, WindowKind window, IResourceCardAbilities resourceAbilities,
        AbilityQueryProjection? projection)
    {
        var (card, ability, controller, _) = candidate;
        if (!TriggerEligible(world, card, ability, controller, occurrence)) return false;
        occurrence = candidate.TriggeringThreat ?? occurrence;
        if (!Answers(program, world, candidate, occurrence, window,
                ability.AnyPlayer ? controller : null)
            || !InForm(world, controller, ability.Trigger.Form, card)) return false;
        var context = Context(program, world, card, occurrence, controller, ability.Cost, resourceAbilities);
        context = context.WithQuery(context.Query with { TriggeringDefeat = candidate.TriggeringDefeat, TriggeringAttack = candidate.TriggeringAttack, Projection = projection });
        return WhenHolds(ability, context)
            && ControllerCanInitiate(controller, ability, context)
            && CostsPayable(program, world, candidate, resourceAbilities, projection)
            && AbilityAvailability.Available(world, card, ability,
                AbilityAvailability.IndexOf(program, card, ability), occurrence)
            && InReachOfAttack(world, card, occurrence);
    }

    // pack:mc11:game-areas: "Cards and components in one game area cannot affect
    // another game area [...] Players cannot attack or defend enemies in other
    // game areas". Neither the pack, its clarifications nor a ruling says whether
    // a card may trigger off an enemy attack in another game area, so an ability
    // that would otherwise wait there raises rather than guessing. A defense
    // ability never reaches this: its label already closes it across areas.
    private static bool InReachOfAttack(World world, Card card, Occurrence occurrence) =>
        AttackGameArea.Reaches(world, occurrence, card) ? true : throw new RulesNotImplementedException(
            $"'{card.FaceId}' would trigger off an enemy attack in another game area");

    private static bool TriggerEligible(
        World world, Card card, CompiledCardAbility ability, int controller, Occurrence occurrence) =>
        AbilityPendingEntryAdmission.Allows(card, ability, occurrence)
        && EventPlayPermitted(world, card, controller)
        // rr:when-completed-abilities.1: "When this scheme is completed..."
        && TriggerIsLive(world, ability, card, occurrence);

    // The prohibition is read for the player offered this window ability,
    // the one who would play the event.
    private static bool EventPlayPermitted(World world, Card card, int controller) =>
        EffectiveCards.Kind(card, world.Facts) != CardKind.Event
        || DeckTypes.IsInPlay(card.Area.Type)
        || (CardPlayLegality.TeamedUp(world, world.Facts, card)
            && HeroSpecificPlayPermissions.CanPlay(world, card, controller));

    private static bool CostsPayable(AbilityProgram program, World world, Candidate candidate,
        IResourceCardAbilities resources, AbilityQueryProjection? projection)
    {
        var (card, ability, controller, _) = candidate;
        return AbilityExhaustionCostAvailability.CanPay(world, card, controller, ability.Cost, projection)
            && AbilityPaymentRules.Payable(world, card, controller, ability, program, resources)
            && AbilityPaymentRules.EventPayable(world, card, controller, ability, resources);
    }

    private static bool ControllerCanInitiate(int controller, CompiledCardAbility ability,
        AbilityAdmissionContext context)
    {
        AbilityUnprojectedEffects.Require(ability.Effect);
        return controller < 0 || CanInitiate(ability, context);
    }

    private static bool TriggerMatchesCandidate(CompiledCardAbility ability, Card card, Occurrence occurrence) =>
        TriggerMatches(ability, occurrence) && (ability.Trigger.Timing != AbilityType.WhenCompleted
            || occurrence.Is(MainSchemeCompletionOperation.Completed) && occurrence.Subject == card.ObjectId);

    private static bool TriggerIsLive(World world, CompiledCardAbility ability, Card card, Occurrence occurrence) =>
        TriggerMatchesCandidate(ability, card, occurrence)
        && (ability.Trigger.Damage != DamageTriggerCondition.Taken
            || DamageWindowEligibility.HasRemainingDamage(world, occurrence));

    private static AbilityAdmissionContext Context(
        AbilityProgram program, World world, Card card, Occurrence occurrence,
        int player, ImmutableArray<AbilityEffect> cost, IResourceCardAbilities resourceAbilities)
    {
        var query = new AbilityQueryContext(
            world, card, occurrence, player, card.Incarnation,
            null, null, null, []);
        var expressions = new AbilityExpressionContext(
            query, AbilityTallies.Projected(world, card, player, cost), [], string.Empty,
            -1, false, null);
        return new AbilityAdmissionContext(
            program, resourceAbilities, expressions,
            new AbilityReachabilityContext
            {
                PaymentMayMutate = !cost.IsEmpty
                    || EffectiveCards.Kind(card, world.Facts) == CardKind.Event,
                PaymentPending = !cost.IsEmpty,
                PaymentCost = cost,
            },
            Power: null);
    }

    private static bool CanInitiate(
        CompiledCardAbility ability, AbilityAdmissionContext context)
    {
        if (!AbilityInitiation.LabelsCanInitiate(ability, context))
        {
            return false;
        }
        if (ability.Labels.Length > 0
            && LabeledAbilities.WouldBeCancelled(
                context.World, context.World.Facts,
                AbilityCardQueries.Resolver(context.Query),
                context.Source, ability.Labels))
        {
            return true;
        }
        // A cost that chooses what it exhausts is paid only with a selection under which the
        // effect is admitted (rr:cost.6), as an action's is.
        return ability.Cost is [AbilityCostEffect.SpendChosen or AbilityCostEffect.ChooseCards { Exhausts: true }]
            ? AbilityPaymentReceiptAdmission.Admit(ability, context, null) is not null
            : AbilityEntryAdmission.Admit(ability.Effect, context).IsAdmissible;
    }

    private static bool WhenHolds(
        CompiledCardAbility ability, AbilityAdmissionContext context) =>
        ability.When is not { } condition || context.Evaluator().Test(condition);

    private static IEnumerable<int> Players(
        AbilityProgram program, World world, CompiledCardAbility ability,
        Card card, Occurrence occurrence)
    {
        if (!ability.AnyPlayer)
        {
            return [Controller(program, world, ability, card, occurrence)];
        }
        if (ability.Trigger.Player == AbilityPlayers.TriggerPlayer
            && occurrence.Player >= 0)
        {
            return [occurrence.Player];
        }
        // pack:mc11:game-areas: players cannot affect a card in another game area.
        // Equivalent mutant: returning world.PlayerOrder. The one windowed anyPlayer
        // ability, the Kree Command Ship's (16108), is in a single-game-area scenario.
        return EachPlayerEffects.Players(world, card);
    }

    private static int Controller(
        AbilityProgram program, World world, CompiledCardAbility ability,
        Card card, Occurrence occurrence) =>
        RestrictedPlayer(program, world, ability, card) is { } restricted
            ? restricted
            : AbilityPendingEntryAdmission.OwnEntry(card, occurrence) ? occurrence.Player
            : AbilityOccurrenceControllers.Of(world, card, occurrence, ability.Trigger) is { } owner ? owner
            : ability.Trigger.Player is not null
                ? occurrence.Player
                : ability.Trigger.Actor is { Reference: AbilityTriggerReference.You }
                    ? occurrence.ActorFacts?.Controller
                        ?? AbilityCardQueries.ControllerOf(world, card)
                    : AbilityCardQueries.ControllerOf(world, card);

    private static bool Answers(
        AbilityProgram program, World world, Candidate candidate,
        Occurrence occurrence, WindowKind window,
        int? initiatingPlayer)
    {
        var (card, ability, _, _) = candidate;
        bool belongs = window switch
        {
            WindowKind.Interrupt => AbilityTypes.IsInterrupt(ability.Trigger.Timing),
            WindowKind.Response => AbilityTypes.IsResponse(ability.Trigger.Timing),
            _ => false,
        };
        int? restricted = initiatingPlayer
            ?? RestrictedPlayer(program, world, ability, card);
        return belongs && AbilityTriggerRoleMatching.Matches(world, candidate, occurrence, restricted);
    }

    private static bool TriggerMatches(CompiledCardAbility ability, Occurrence occurrence) =>
        PreparationAbilityTriggerMatching.Matches(ability.Trigger, occurrence);

    private static int? RestrictedPlayer(
        AbilityProgram program, World world, CompiledCardAbility ability, Card card)
    {
        if (ability.AnyPlayer)
        {
            return null;
        }
        if (EffectiveCards.Kind(card, world.Facts) == CardKind.Obligation
            && card.Area.PlayArea.IsPlayers)
        {
            return card.Area.PlayArea.Player;
        }
        if (EffectiveCards.Kind(card, world.Facts) == CardKind.Attachment
            && card.Area.Host >= 0
            && card.Area.Host < world.Cards.Count
            && AbilityPlayerBindingAnalysis.UsesYouOrYour(program, ability, card))
        {
            int controller = AbilityCardQueries.ControllerOf(
                world, world.Cards[card.Area.Host]);
            return controller >= 0 ? controller : null;
        }
        return null;
    }

    private static bool InForm(
        World world, int player, string? form, Card card)
    {
        if (form is null)
        {
            return true;
        }
        return player >= 0
            ? Forms.In(world, world.Seats[player], world.Facts, form)
            : throw new RulesNotImplementedException(
                $"'{card.FaceId}' requires '{form}' form and is offered to every player, "
                + "so there is no identity whose form to read");
    }

}
