using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

// Read-only action and resource discovery over a checked program. It builds
// immutable admission contexts and never records a use or resolves an effect.
internal sealed class AbilityOfferQueries
{
    private readonly AbilityProgram program;
    private readonly IResourceCardAbilities resourceAbilities;

    internal AbilityOfferQueries(
        AbilityProgram program, IResourceCardAbilities resourceAbilities)
    {
        ArgumentNullException.ThrowIfNull(program);
        ArgumentNullException.ThrowIfNull(resourceAbilities);
        this.program = program;
        this.resourceAbilities = resourceAbilities;
    }

    internal IReadOnlyList<PendingAbility> Actions(World world, int player)
    {
        ArgumentNullException.ThrowIfNull(world);

        var found = new List<PendingAbility>();
        foreach (var card in Triggerable(world, player).ToList())
        {
            var written = AbilityProgramQueries.ActiveOn(world, program, card);
            for (int index = 0; index < written.Count; index++)
            {
                var ability = written[index];
                if (ability.Trigger.Timing is not (AbilityType.Action or AbilityType.ForcedAction)
                    || !AbilityPaymentRules.Payable(world, card, player, ability, program, resourceAbilities)
                    || !AbilityPaymentRules.EventPayable(
                        world, card, player, ability, resourceAbilities)
                    || !ActionAvailable(world, card, ability, player, occurrence: null))
                {
                    continue;
                }

                int ordinal = written.Take(index).Count(candidate =>
                    candidate.Trigger.Timing == ability.Trigger.Timing);
                found.Add(new PendingAbility(card.ObjectId, ability.Trigger.Timing, player, ordinal));
            }
        }
        return found;
    }

    internal bool ActionAvailable(
        World world, Card card, CompiledCardAbility ability, int player, Occurrence? occurrence) =>
        ActionAdmission(world, card, ability, player, occurrence) is not null;

    internal AbilityAdmissionResult? ActionAdmission(
        World world, Card card, CompiledCardAbility ability, int player, Occurrence? occurrence,
        AbilityCostAnswer answer = default)
    {
        int index = AbilityAvailability.IndexOf(program, card, ability);
        if (!MayInitiate(world, ability, card, player)
            || !AbilityAvailability.Available(world, card, ability, index, occurrence)
            || !InForm(world, player, ability.Trigger.Form)
            || ObligationAlterEgoActionProhibited(world, card, ability, player)) return null;

        var context = TurnAction(world, card, player, occurrence, ability.Cost);
        if (ability.When is { } condition && !context.Evaluator().Test(condition)) return null;
        context = context.WithReachability(context.Reachability with { CheckingInitiation = true });
        if (!AbilityInitiation.LabelsCanInitiate(ability, context)) return null;
        if (ability.Labels.Length > 0 && LabeledAbilities.WouldBeCancelled(
                world, world.Facts, AbilityCardQueries.Resolver(context.Query), card, ability.Labels))
        {
            return AbilityAdmissionResult.Admitted;
        }

        return AbilityPaymentReceiptAdmission.Admit(ability, context, answer.Selection, answer.Reduction, answer.Number);
    }

    /// <summary>The price whose chosen number of counters is held to the numbers the effect is admitted under.</summary>
    /// <remarks>
    /// rr:cost.6 and rr:target.2: a number that would leave the effect nothing to do is not
    /// offered. The same admission judges the answered number before it is paid.
    /// </remarks>
    internal CostOption? AdmittedNumber(World world, Card card, CompiledCardAbility ability, int player,
        CostOption? price, ScopedCardCostReduction? reduction = null)
    {
        if (price is null || AbilityChosenCounters.Part(ability.Cost) is null) return price;
        var context = TurnAction(world, card, player, world.Windows.Current?.Occurrence, ability.Cost);
        context = context.WithReachability(context.Reachability with { CheckingInitiation = true });
        return AbilityChosenCounters.Admitted(ability, context,
                (numbered, at) => AbilityPaymentReceiptAdmission.Admit(numbered, at, null, reduction)) is { } admitted
            ? price with { Variables = [.. price.VariableRequests.Select(request => request.Name == admitted.Name ? admitted : request)] }
            : price;
    }

    /// <summary>Resource declarations every admitted payment of this turn action must include.</summary>
    internal string ActionReceiptRequirement(World world, Card card, CompiledCardAbility ability, int player)
    {
        var context = TurnAction(world, card, player, cost: ability.Cost);
        return AbilityPaymentReceiptAdmission.RequiredDeclarations(ability,
            context.WithReachability(context.Reachability with { CheckingInitiation = true }));
    }

    internal IReadOnlyList<ResourceSource> ResourceAbilities(World world, int player)
    {
        ArgumentNullException.ThrowIfNull(world);

        var sources = new List<ResourceSource>();
        foreach (var card in Triggerable(world, player).ToList())
        {
            if (ResourceAbility(world, player, card) is not { } ability) continue;
            string generated = Generated(ability.Effect, world, player);
            if (generated.Length > 0) sources.Add(new ResourceSource(card.ObjectId, generated)
            {
                AbilityName = ability.Name,
                Restriction = ability.ResourceRestriction,
                CostDescription = ResourceCostDescription(world, card, player, ability, program),
            });
        }
        return sources;
    }

    internal string ResourceGeneratorName(World world, int player, int card)
    {
        ArgumentNullException.ThrowIfNull(world);
        Card source = world.Cards[card];
        if (source.Area.Type == DeckType.HandsArea) return world.Facts.Title(source.FaceId);

        return ResourceAbility(world, player, source)?.Name ?? world.Facts.Title(source.FaceId);
    }

    private static string? ResourceCostDescription(
        World world, Card card, int player, CompiledCardAbility ability, AbilityProgram program)
    {
        string? cost = AbilityCostDescription.Summary(world, card, player, ability, program);
        string? restriction = ability.ResourceRestriction switch
        {
            ResourceRestriction.AttackEvent => "For an Attack event",
            ResourceRestriction.DefenseEvent => "For a Defense event",
            ResourceRestriction.ThwartEvent => "For a Thwart event",
            ResourceRestriction.PreparationCard => "For a Preparation card's resource or ability cost",
            _ => null,
        };
        return restriction is null ? cost
            : string.Join("; ", new[] { cost, restriction }.Where(part => part is not null));
    }

    internal IReadOnlyList<ResourceSource> PrintedResourceAbilities(World world, int player)
    {
        ArgumentNullException.ThrowIfNull(world);
        return [.. ResourceAbilities(world, player).Where(source =>
            AbilityProgramQueries.ActiveOn(world, program, world.Cards[source.Effect]).Any(ability =>
                ability.Trigger.Timing == AbilityType.Resource
                && string.Equals(ability.PrintedResources, source.Generates, StringComparison.Ordinal)))];
    }

    internal CompiledCardAbility? ResourceAbility(World world, int player, Card card)
    {
        var written = AbilityProgramQueries.ActiveOn(world, program, card);
        for (int index = 0; index < written.Count; index++)
        {
            var ability = written[index];
            if (ability.Trigger.Timing != AbilityType.Resource
                || Peril.KeepsOut(world, card, player)
                || !MayInitiate(world, ability, card, player)
                || !AbilityAvailability.Available(world, card, ability, index)
                || !InForm(world, player, ability.Trigger.Form)
                || !AbilityPaymentRules.Payable(world, card, player, ability, program, resourceAbilities)) continue;

            var context = TurnAction(world, card, player, occurrence: null, ability.Cost);
            if (ability.When is null || context.Evaluator().Test(ability.When)) return ability;
        }
        return null;
    }

    internal static string Generated(AbilityEffect effect, World world, int player) => effect switch
    {
        AbilityEffect.Generate generate => generate.Resources,
        AbilityEffect.Fixed { Instruction: AbilityFixedInstruction.GenerateTopDiscard } =>
            world.AreaOf(DeckType.DiscardPile, PlayArea.Of(player), cardOwner: player).Cards is { Count: > 0 } cards
                ? Resources.GeneratedBy(cards[^1].FaceId, world.Facts)
                : string.Empty,
        _ => throw new RulesNotImplementedException(
            $"a resource ability whose compiled effect is '{effect.GetType().Name}' generates nothing this engine can read"),
    };

    private IEnumerable<Card> Triggerable(World world, int player)
    {
        foreach (var area in world.Areas.Where(area => DeckTypes.IsInPlay(area.Type)))
            foreach (var card in area.Cards)
                if (AbilityCardQueries.ControllerOf(world, card) == player
                    || card.Owner == World.Scenario
                    || AbilityProgramQueries.ActiveOn(world, program, card).Any(ability => ability.AnyPlayer))
                    yield return card;

        foreach (var card in world.Seats[player].Hand.Cards)
            if (EffectiveCards.Kind(card, world.Facts) == CardKind.Event) yield return card;
        foreach (var card in world.Areas.Where(area => BeneathCards.IsStored(area.Type)).SelectMany(area => area.Cards))
            if (CardPlayOrigin.CanPlayEvent(world, card, player)) yield return card;
    }

    /// <summary>The cards one chosen exhaustion may be paid with: those under which the effect is admitted.</summary>
    /// <remarks>
    /// rr:cost.6 and rr:target.2: a cost is paid only for an ability that can be initiated, so a
    /// card whose exhaustion would leave the effect nothing to do is not offered. The same
    /// admission judges the answer (<see cref="AbilityExhaustionReceiptAdmission"/>). Each card
    /// is described by what the effect reads of it (<see cref="AbilityReceiptDetails"/>).
    /// </remarks>
    internal TargetRequest AdmittedExhaustion(
        World world, Card card, CompiledCardAbility ability, int player, TargetRequest targets)
    {
        var context = TurnAction(world, card, player, world.Windows.Current?.Occurrence, ability.Cost);
        int[] legal = [.. targets.Legal.Where(id => AbilityPaymentReceiptAdmission.Admit(ability, context, [id]) is not null)];
        return targets with { Legal = legal, Details = AbilityReceiptDetails.Exhausting(ability.Effect, context, legal) };
    }

    private AbilityAdmissionContext TurnAction(
        World world, Card card, int player, Occurrence? occurrence = null, ImmutableArray<AbilityEffect> cost = default)
    {
        if (cost.IsDefault) cost = [];
        occurrence ??= new Occurrence(
            0, [Steps.TurnAction], Subject: card.ObjectId, Player: player);
        var query = new AbilityQueryContext(
            world, card, occurrence, player, card.Incarnation, null, null, null, []);
        return new AbilityAdmissionContext(
            program, resourceAbilities,
            new AbilityExpressionContext(
                query, AbilityTallies.Projected(world, card, player, cost), [], string.Empty,
                -1, false, null),
            new AbilityReachabilityContext
            {
                PaymentMayMutate = !cost.IsEmpty || EffectiveCards.Kind(card, world.Facts) == CardKind.Event,
                PaymentPending = !cost.IsEmpty,
                PaymentCost = cost,
            },
            Power: null);
    }

    private static bool ObligationAlterEgoActionProhibited(
        World world, Card card, CompiledCardAbility ability, int player) =>
        ability.Trigger.Form == Forms.AlterEgo
        && EffectiveCards.Kind(card, world.Facts) == CardKind.Obligation
        && !ObligationActionPermissions.CanTriggerAlterEgoAction(world, player);

    private static bool InForm(World world, int player, string? form) =>
        form is null || Forms.In(world, world.Seats[player], world.Facts, form);

    private bool MayInitiate(World world, CompiledCardAbility ability, Card card, int player)
    {
        if (EffectiveCards.Kind(card, world.Facts) == CardKind.Event
            && (!CardPlayOrigin.CanPlayEvent(world, card, player)
                || !CardPlayLegality.TeamedUp(world, world.Facts, card)
                || !HeroSpecificPlayPermissions.CanPlay(world, card, player))) return false;
        bool cardPermits = AbilityCardQueries.ControllerOf(world, card) == player
            || card.Owner == World.Scenario || ability.AnyPlayer;
        return cardPermits && (RestrictedPlayer(world, ability, card) is not { } restricted
            || restricted == player);
    }

    private int? RestrictedPlayer(World world, CompiledCardAbility ability, Card card)
    {
        if (ability.AnyPlayer) return null;
        if (EffectiveCards.Kind(card, world.Facts) == CardKind.Obligation && card.Area.PlayArea.IsPlayers)
            return card.Area.PlayArea.Player;
        if (EffectiveCards.Kind(card, world.Facts) == CardKind.Attachment
            && card.Area.Host >= 0 && card.Area.Host < world.Cards.Count
            && AbilityPlayerBindingAnalysis.UsesYouOrYour(program, ability, card))
        {
            int controller = AbilityCardQueries.ControllerOf(world, world.Cards[card.Area.Host]);
            return controller >= 0 ? controller : null;
        }
        return null;
    }
}
