using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilityBookLowering;
using static Marvel.Cards.Dsl.AbilityConditionLowering;
using static Marvel.Cards.Dsl.AbilityCostLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilityModifierLowering;
using static Marvel.Cards.Dsl.AbilityProcedureLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using static Marvel.Cards.Dsl.AbilityResourceLowering;
using System.Collections.Immutable;
using Marvel.Rules.Play;

namespace Marvel.Cards.Dsl;

internal static class AbilityCostLowering
{
    /// <summary>The effect record of each part of a cost, in the order written.</summary>
    internal static ImmutableArray<AbilityEffect> LowerCost(AbilityValue value, AbilityLocation location)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(location);
        var node = Operation(value, location);
        var child = location.Child(node.Kind);
        return node.Kind switch
        {
            "and" => CostParts(node.Argument, child),
            "seq" => throw child.Error(SequencedCost),
            _ => [Part(value, location)],
        };
    }

    private static AbilityEffect Part(AbilityValue value, AbilityLocation location)
    {
        var node = Operation(value, location);
        var child = location.Child(node.Kind);
        var argument = node.Argument;
        return node.Kind switch
        {
            "and" => throw location.Error("cost parts are one flat list: 'and' does not nest before the arrow"),
            "seq" => throw child.Error(SequencedCost),
            "invocationTop" => InvocationCost(argument, child),
            "discardUntilMinionEngaged" => MinionEntryCost(argument, child),
            "dealEncounterCard" => EncounterCardCost(argument, child),
            "consumeCampaignCard" => new AbilityCostEffect.ConsumeCampaignCard(CostCard(argument, child)),
            "spend" => AbilitySpendLowering.Lower(argument, child),
            "spendX" => PrintedXCost(argument, child),
            "removeCounters" when ChoosesCount(argument) => AbilityCostShape.Paid(node.Kind, ChosenCountersCost(argument, child), child),
            "chooseCard" => AbilityCostShape.Paid(node.Kind, AbilityCostChoiceLowering.Lower(argument, child), child),
            // Every other word is an effect's, lowered as one and held to what a payment performs.
            _ => AbilityCostShape.Paid(node.Kind, AbilityEffectLowering.LowerEffect(value, location), child),
        };
    }

    private static AbilityCostEffect.InvocationTop InvocationCost(AbilityValue value, AbilityLocation location)
    {
        FixedWord(value, location, "you");
        return new();
    }

    // rr:cost.3: "To pay a resource cost, a player spends resources that they generate".
    // A name or a list of names spends one resource of each named type (rr:resource.4);
    // {"count": N} spends N resources of any type (rr:resource.3); "distinct" asks that each be
    // declared a different type; {"printed": types} takes printed resources only (rr:printed.1).
    // The spellings, and that each price has one of them, are ours.
    private static string NamedCostTitle(AbilityValue value, AbilityLocation location)
    {
        string title = Text(value, location);
        return !string.IsNullOrWhiteSpace(title) ? title
            : throw location.Error("expected a nonempty printed title");
    }

    private static AbilityCostEffect.DiscardUntilMinionEngaged MinionEntryCost(AbilityValue value, AbilityLocation location)
    {
        FixedWord(value, location, "you");
        return new();
    }

    private static AbilityCostEffect.DealEncounterToYou EncounterCardCost(AbilityValue value, AbilityLocation location)
    {
        FixedWord(value, location, "you");
        return new();
    }

    // rr:cost.5: "If multiple costs for a single card or ability require payment, those costs
    // must be paid simultaneously", so the parts before the arrow are joined by "and" (rr:and)
    // and never by "seq", whose sentences resolve "each fully before the next" (rr:then). A cost
    // that prints "then" is still paid together; writing it "and" is ours.
    private const string SequencedCost =
        "'seq' cannot stand before the arrow: the parts of a cost are paid together, joined by 'and'";

    // Our choice: the parts are one flat list of two or more, so a cost has one spelling.
    private static ImmutableArray<AbilityEffect> CostParts(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.List { Values.Count: >= 2 } list)
        {
            throw location.Error("expected a list of two or more cost parts");
        }
        var builder = ImmutableArray.CreateBuilder<AbilityEffect>(list.Values.Count);
        for (int index = 0; index < list.Values.Count; index++)
            builder.Add(Part(list.Values[index], location.Item(index)));
        // Entry responses suspend payment, so this cost is admitted only standalone.
        if (builder.Any(cost => cost is AbilityCostEffect.DiscardUntilMinionEngaged))
            throw new RulesNotImplementedException(
                "discardUntilMinionEngaged in a compound arrow cost requires simultaneous payment");
        // One payment decision carries one list of chosen cards, so it answers one choice.
        if (builder.Count(cost => cost is AbilityCostEffect.ChooseCards) > 1)
            throw new RulesNotImplementedException("two choices in one cost require a payment decision that answers each");
        // One payment decision defines one number, and 'removed' reads one number: the count of
        // a chosen removal is the only number of its cost, and its counters the only ones removed.
        if (builder.Any(cost => cost is AbilityCostEffect.RemoveChosenCounters)
            && builder.Count(cost => cost is AbilityCostEffect.RemoveChosenCounters or AbilityCostEffect.SpendChosen
                or AbilityCounterEffect.RemoveCounters) > 1)
            throw location.Error("a cost with a chosen number of counters chooses no other number and removes no other counters");
        // Each number is admitted as the fixed removal it would be. The projections of a heal,
        // of damage and of a card leaving play beside a removal follow a written count only.
        if (builder.Any(cost => cost is AbilityCostEffect.RemoveChosenCounters) && builder.Any(cost => cost is not
                (AbilityCostEffect.RemoveChosenCounters or AbilityEffect.Spend
                    or AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust })))
            throw new RulesNotImplementedException(
                "a chosen number of counters is paid alone, or beside an exhaust or a resource price");
        if (builder.Any(cost => cost is AbilityCostEffect.ChooseCards { ExhaustsUpgradesOnYourHero: true }))
            throw new RulesNotImplementedException(
                "attached-upgrade exhaustion in a compound arrow cost requires simultaneous payment");
        return builder.MoveToImmutable();
    }

    private static AbilityCardSelection.Bound CostCard(AbilityValue value, AbilityLocation location) =>
        Text(value, location) switch
        {
            "this" => new(AbilityCardBinding.This),
            "you" => new(AbilityCardBinding.You),
            var name => throw location.Error($"'{name}' is not a card supported by this cost"),
        };

    // A printed card cost of X: the player defines X and pays X resources of any type
    // (rr:non-numerical-variable.1).
    private static AbilityCostEffect.SpendChosen PrintedXCost(AbilityValue value, AbilityLocation location)
    {
        FixedWord(value, location, "printed");
        return new(Resource: null);
    }
    internal static long PositiveInteger(AbilityValue value, AbilityLocation location)
    {
        long number = Integer(value, location);
        return number > 0 ? number : throw location.Error("expected a positive integer");
    }

    internal static int PositiveCount(AbilityValue value, AbilityLocation location)
    {
        long number = PositiveInteger(value, location);
        return number <= int.MaxValue ? (int)number : throw location.Error("selection count exceeds the engine range");
    }
}
