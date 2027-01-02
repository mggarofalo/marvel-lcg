using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityPaymentInstructions;

namespace Marvel.Cards.Run;

/// <summary>Validates arrow costs and binds the exact payment instructions before commitment.</summary>
internal sealed class AbilityCostPreparation
{
    private readonly World world;
    private readonly Card source;
    private readonly int player;
    private readonly ImmutableArray<int> paying;
    private readonly ImmutableArray<int> selected;
    private readonly AbilityProgram program;
    private readonly IResourceCardAbilities resourceAbilities;
    private readonly ImmutableDictionary<string, long>? variables;
    private readonly bool resourcesPaidByEvent;
    private readonly int incarnation;
    private readonly AbilityPaymentSelection selection;
    private Marvel.Rules.Prompts.CostOption? resourcePrice;
    private IReadOnlyList<ResourceAllocation> effectiveAllocations = [];
    private ImmutableArray<AbilityEffect> completeCost = [];
    private readonly ImmutableArray<Step>.Builder ordered =
        ImmutableArray.CreateBuilder<Step>();

    internal AbilityCostPreparation(
        World world, Card source, int player, AbilityProgram program,
        IResourceCardAbilities resourceAbilities, AbilityPaymentSelection selection)
    {
        this.world = world;
        this.selection = selection;
        this.source = source;
        this.player = player;
        paying = selection.Paying;
        selected = selection.Chosen;
        this.program = program;
        this.resourceAbilities = resourceAbilities;
        variables = selection.Values;
        resourcesPaidByEvent = selection.ResourcesPaidByEvent;
        incarnation = source.Incarnation;
        effectiveAllocations = selection.Allocations;
    }

    internal AbilityCostPayment Build(ImmutableArray<AbilityEffect> cost)
    {
        cost = AbilityInvocationPayment.Expand(world, player, cost);
        // rr:cost.9: the payer has defined the number; the payment removes exactly that many.
        if (AbilityChosenCounters.Answered(world, source, player, cost, variables) is { } number)
            cost = AbilityChosenCounters.Numbered(cost, number);
        completeCost = cost;
        AttachedUpgradeCostBound.Validate(world, source, player, cost, paying);
        var price = AbilityPaymentPricing.Price(world, source, player, cost, resourceAbilities);
        PrepareResourcePrice(cost, price);
        PrepareSteps(cost);
        return new AbilityCostPayment(
            world, source, player, resourceAbilities, paying, ordered.ToImmutable());
    }

    private void PrepareResourcePrice(ImmutableArray<AbilityEffect> cost, Marvel.Rules.Prompts.CostOption? price)
    {
        ValidateDiscardSourceCost(cost);
        if (!resourcesPaidByEvent && price is not null
            && price.ResourceCosts.Any(component => component.DistinctTypes)
            && !Marvel.Rules.Prompts.ResourcePayment.Allows(price, paying, variables, selection.Allocations))
            throw new RulesNotImplementedException("the selected allocation does not pay the distinct resource cost");
        bool conditional = PrepareConditionalAllocations(price);
        resourcePrice = conditional || price?.ResourceCosts.Any(component => component.DistinctTypes) == true ? price : null;
    }

    private void ValidateDiscardSourceCost(ImmutableArray<AbilityEffect> cost)
    {
        // Engine choice: a standalone discard-source arrow cannot consume resource generators.
        // Events retain their separately validated printed-price payment.
        if (cost is [var only] && AbilityCostShape.DiscardsThis(only) && paying.Length > 0
            && EffectiveCards.Kind(source, world.Facts) != CardKind.Event)
            throw new RulesNotImplementedException("this ability has no resource cost to pay");
    }

    private bool PrepareConditionalAllocations(Marvel.Rules.Prompts.CostOption? price)
    {
        bool conditional = price?.Generators.Any(generator => paying.Contains(generator.Effect)
            && generator.ConditionalBonus is not null) == true;
        if (!resourcesPaidByEvent && conditional && effectiveAllocations.Count == 0)
            effectiveAllocations = Marvel.Rules.Prompts.ResourcePayment.AllocateUnambiguousGeneration(price!, paying, variables)
                ?? throw new RulesNotImplementedException("conditional resource generation requires the player's allocation");
        if (!resourcesPaidByEvent && conditional && !Marvel.Rules.Prompts.ResourcePayment.Allows(
                price!, paying, variables, effectiveAllocations))
            throw new RulesNotImplementedException("the selected allocation does not pay the resource cost");
        return conditional;
    }

    // rr:cost.7: the card a part acts on is this card, the payer's identity, or the one card
    // of a title the payer controls.
    private BoundCard Bind(AbilityCardSelection card)
    {
        if (AbilityCostShape.Title(card) is { } title)
        {
            Card named = NamedAbilityCost.RequireTarget(world, player, title);
            return new BoundCard(named, named.Incarnation);
        }
        var target = AbilityPaymentRules.CostTarget(world, source, player, card)
            ?? throw new RulesNotImplementedException($"'{source.FaceId}' has no resolving player for its cost target");
        return new(target, target == source ? incarnation : target.Incarnation);
    }

    private void PrepareSteps(ImmutableArray<AbilityEffect> cost)
    {
        Validate(cost);
        if (cost is [var only])
        {
            PrepareStep(only);
            return;
        }
        // Engine choice: establish the taken-damage amount before other physical
        // payment. rr:cost.12 requires that "all of that damage was taken."
        // Defeat settlement waits until the combined costs have been committed.
        foreach (var taking in cost.Where(AbilityCostOrder.IsTaking))
            PrepareValidated(taking);
        var spends = cost.OfType<AbilityEffect.Spend>().ToList();
        if (!resourcesPaidByEvent && spends.Count > 0)
            ordered.Add(new Spend(string.Concat(spends.Select(step => step.Resources)),
                Generic: spends.Sum(step => step.Generic))
                { Price = resourcePrice, Allocations = effectiveAllocations.ToImmutableArray() });
        foreach (var remaining in cost.Where(step => step is not AbilityEffect.Spend && !AbilityCostOrder.IsTaking(step)))
            PrepareValidated(remaining);
    }

    // rr:cost.5: the parts are paid together, and each is also held to the whole answer alone.
    private void PrepareValidated(AbilityEffect part)
    {
        Validate([part]);
        PrepareStep(part);
    }

    private void Validate(ImmutableArray<AbilityEffect> cost) =>
        new AbilityPaymentValidation(world, source, player, program, resourceAbilities, selection.Reduction)
            .Validate(cost, paying, selected, variables, completeCost, ValidationAllocations());

    private void PrepareStep(AbilityEffect part)
    {
        if (part is AbilityCostEffect.ChooseCards { Effect: null }) return;
        if (part is AbilityEffect.Spend or AbilityCostEffect.SpendChosen) PrepareResource(part);
        else PreparePhysical(part);
    }

    private IReadOnlyList<ResourceAllocation> ValidationAllocations()
    {
        // The event's shared allocation is validated separately before commitment.
        // Both components belong to this card; the arrow-only validation has one component.
        IReadOnlyList<ResourceAllocation> validationAllocations = resourcesPaidByEvent
            ? effectiveAllocations.Select(allocation => allocation with { Cost = 0 }).ToArray()
            : effectiveAllocations;
        if (resourcesPaidByEvent && validationAllocations.Count == 0)
            validationAllocations = CardPayment.Generators(world, world.Facts, world.Seats[player], resourceAbilities,
                    abilitySource: source).Where(generator => paying.Contains(generator.Effect)
                        && generator.ConditionalBonus is not null)
                .Select(generator => new ResourceAllocation(generator.Effect, 0, "G")).ToArray();
        return validationAllocations;
    }

    private void PrepareResource(AbilityEffect component)
    {
        if (resourcesPaidByEvent) return;
        if (component is AbilityEffect.Spend spend)
        {
            ordered.Add(new Spend(spend.Resources, Generic: spend.Generic)
                { Price = resourcePrice, Allocations = effectiveAllocations.ToImmutableArray() });
            return;
        }
        var variable = (AbilityCostEffect.SpendChosen)component;
        long x = AbilityPaymentValidation.DefinedVariable(variables, "X", source);
        var resolvedPrice = resourcePrice is null ? null : resourcePrice with
        {
            Cost = x.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Variables = null,
            Components = [new Marvel.Rules.Prompts.ResourceCost(
                x.ToString(System.Globalization.CultureInfo.InvariantCulture))
                { RepeatedResource = variable.Resource }],
        };
        ordered.Add(new Spend(variable.Required(x), Generic: variable.Resource is null ? checked((int)x) : 0, Energy: x)
            { Price = resolvedPrice, Allocations = effectiveAllocations.ToImmutableArray() });
    }

    private void PrepareDamage(AbilityEffect.Damage damage) =>
        ordered.Add(damage.Taken
            ? new TakeDamage(Bind(damage.Cards), AbilityCostShape.Amount(damage.Amount))
            : new DealDamage(Bind(damage.Cards), AbilityCostShape.Amount(damage.Amount)));

    private ImmutableArray<BoundCard> Selected() =>
        [.. selected.Select(id => new BoundCard(world.Cards[id], world.Cards[id].Incarnation))];

    private void PrepareCardAction(AbilityEffect.CardAction action)
    {
        if (AbilityCostShape.RandomDiscards(action) is { } count)
            ordered.Add(new RandomDiscardHand(world.Seats[player].Hand,
                [.. AbilityCostSelection.HandCandidates(world, source, player)
                    .Select(card => new BoundCard(card, card.Incarnation))], count));
        else if (action.Instruction == AbilityCardInstruction.Exhaust) ordered.Add(new Exhaust(Bind(action.Selection)));
        else ordered.Add(new DiscardBound(Bind(action.Selection)));
    }

    private void PreparePhysical(AbilityEffect component)
    {
        switch (component)
        {
            case AbilityCostEffect.DiscardUntilMinionEngaged or AbilityEffect.DiscardTop or AbilityCostEffect.DealEncounterToYou
                or AbilityEffect.PlaceThreat:
                ordered.Add(new DeckCost(component));
                break;
            case AbilityCostEffect.ChooseCards { Exhausts: true }:
                ordered.Add(new ExhaustSelected(Selected()));
                break;
            case AbilityCostEffect.ChooseCards:
                ordered.Add(new DiscardHand(world.Seats[player].Hand, Selected()));
                break;
            case AbilityEffect.CardAction action:
                PrepareCardAction(action);
                break;
            case AbilityCostEffect.ConsumeCampaignCard consume:
                ordered.Add(new ConsumeCampaignBound(Bind(consume.Card)));
                break;
            case AbilityEffect.MoveCard move:
                ordered.Add(new ReturnBound(Bind(move.Cards)));
                break;
            case AbilityCounterEffect.RemoveCounters counters:
                var holder = Bind(counters.Card);
                ordered.Add(new RemoveCounters(
                    holder, counters.Counter, AbilityCounterCost.Count(counters, holder.Card.InstanceState)));
                break;
            case AbilityEffect.Heal heal:
                ordered.Add(new Heal(Bind(heal.Card), AbilityCostShape.Amount(heal.Amount)));
                break;
            case AbilityEffect.Damage damage:
                PrepareDamage(damage);
                break;
            default:
                throw new InvalidOperationException(
                    "Unknown compiled cost in payment preparation");
        }
    }
}
