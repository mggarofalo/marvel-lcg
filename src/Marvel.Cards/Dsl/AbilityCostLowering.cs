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
    /// <summary>Lowers an arrow cost and every component of a combined cost.</summary>
    internal static AbilityCost LowerCost(AbilityValue value, AbilityLocation location)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(location);
        var node = Operation(value, location);
        var child = location.Child(node.Kind);
        var argument = node.Argument;
        return node.Kind switch
        {
            "invocationTop" => InvocationCost(argument, child),
            "and" => CostParts(argument, child),
            "seq" => throw child.Error(SequencedCost),
            "discardUntilMinionEngaged" => MinionEntryCost(argument, child),
            "dealEncounterCard" => EncounterCardCost(argument, child),
            "consumeCampaignCard" => new AbilityCost.ConsumeCampaignCard(CostCard(argument, child)),
            "spend" => AbilitySpendLowering.Lower(argument, child),
            "spendX" => PrintedXCost(argument, child),
            "chooseCard" => AbilityCostAdapter.Paid(node.Kind, AbilityCostChoiceLowering.Lower(argument, child), child),
            // Every other word is an effect's, lowered as one and held to what a payment performs.
            _ => AbilityCostAdapter.Paid(node.Kind, AbilityEffectLowering.LowerEffect(value, location), child),
        };
    }

    /// <summary>The effect record of each part of a cost, in the order written.</summary>
    internal static ImmutableArray<AbilityEffect> Parts(AbilityValue value, AbilityLocation location)
    {
        var node = Operation(value, location);
        var child = location.Child(node.Kind);
        if (node.Kind != "and") return [Part(node.Kind, value, node.Argument, location, child)];
        var list = (AbilityValue.List)node.Argument;
        return [.. list.Values.Select((item, index) =>
        {
            var part = Operation(item, child.Item(index));
            return Part(part.Kind, item, part.Argument, child.Item(index), child.Item(index).Child(part.Kind));
        })];
    }

    private static AbilityEffect Part(string word, AbilityValue value, AbilityValue argument, AbilityLocation location, AbilityLocation child) =>
        word switch
        {
            "invocationTop" or "discardUntilMinionEngaged" or "dealEncounterCard" or "consumeCampaignCard" or "spend" or "spendX" =>
                OnlyACost(LowerCost(value, location)),
            "chooseCard" => AbilityCostChoiceLowering.Lower(argument, child),
            _ => AbilityEffectLowering.LowerEffect(value, location),
        };

    // The record of a word no effect after the arrow uses, and of a price.
    private static AbilityEffect OnlyACost(AbilityCost cost) => cost switch
    {
        AbilityCost.InvocationTop => new AbilityCostEffect.InvocationTop(),
        AbilityCost.DiscardUntilMinionEngaged => new AbilityCostEffect.DiscardUntilMinionEngaged(),
        AbilityCost.DealEncounterToYou => new AbilityCostEffect.DealEncounterToYou(),
        AbilityCost.ConsumeCampaignCard consume => new AbilityCostEffect.ConsumeCampaignCard(new AbilityCardSelection.Bound(
            consume.Card == AbilityCostCard.Source ? AbilityCardBinding.This : AbilityCardBinding.You)),
        AbilityCost.Spend spend => new AbilityEffect.Spend(spend.Resources, spend.Generic, spend.PrintedOnly, spend.DistinctTypes),
        AbilityCost.SpendX chosen => new AbilityCostEffect.SpendChosen(chosen.Resource),
        _ => throw new InvalidOperationException("a cost word without an effect record"),
    };

    private static AbilityCost.InvocationTop InvocationCost(AbilityValue value, AbilityLocation location)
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

    private static AbilityCost.DiscardUntilMinionEngaged MinionEntryCost(AbilityValue value, AbilityLocation location)
    {
        FixedWord(value, location, "you");
        return new();
    }

    private static AbilityCost.DealEncounterToYou EncounterCardCost(AbilityValue value, AbilityLocation location)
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
    internal static AbilityCost.Sequence CostParts(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.List { Values.Count: >= 2 } list)
        {
            throw location.Error("expected a list of two or more cost parts");
        }
        var builder = ImmutableArray.CreateBuilder<AbilityCost>(list.Values.Count);
        for (int index = 0; index < list.Values.Count; index++)
        {
            var part = LowerCost(list.Values[index], location.Item(index));
            builder.Add(part is not AbilityCost.Sequence ? part
                : throw location.Item(index).Error("cost parts are one flat list: 'and' does not nest before the arrow"));
        }
        // Entry responses suspend payment, so this cost is admitted only standalone.
        if (builder.Any(cost => cost is AbilityCost.DiscardUntilMinionEngaged))
            throw new RulesNotImplementedException(
                "discardUntilMinionEngaged in a compound arrow cost requires simultaneous payment");
        // One payment decision carries one list of chosen cards, so it answers one choice.
        if (builder.Count(cost => cost is AbilityCost.ExhaustChosen or AbilityCost.DiscardFromHand
                or AbilityCost.ChooseFromDiscard or AbilityCost.ChooseScheme) > 1)
            throw new RulesNotImplementedException("two choices in one cost require a payment decision that answers each");
        if (builder.Any(cost => cost is AbilityCost.ExhaustChosen { From: AbilityCardQuery.UpgradesOnYourHero }))
            throw new RulesNotImplementedException(
                "attached-upgrade exhaustion in a compound arrow cost requires simultaneous payment");
        return new(builder.MoveToImmutable());
    }

    internal static AbilityCostCard CostCard(AbilityValue value, AbilityLocation location) =>
        Text(value, location) switch
        {
            "this" => AbilityCostCard.Source,
            "you" => AbilityCostCard.Identity,
            var name => throw location.Error($"'{name}' is not a card supported by this cost"),
        };

    // A printed card cost of X: the player defines X and pays X resources of any type
    // (rr:non-numerical-variable.1).
    internal static AbilityCost.SpendX PrintedXCost(AbilityValue value, AbilityLocation location)
    {
        FixedWord(value, location, "printed");
        return new() { Resource = null };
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
