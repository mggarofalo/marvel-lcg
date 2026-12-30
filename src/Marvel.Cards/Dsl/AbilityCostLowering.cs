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
            "chooseScheme" => SchemeCost(argument, child),
            "invocationTop" => InvocationCost(argument, child),
            "and" => CostParts(argument, child),
            "seq" => throw child.Error(SequencedCost),
            "exhaust" => new AbilityCost.Exhaust(CostCard(argument, child)),
            "exhaustTitled" => new AbilityCost.ExhaustTitled(NamedCostTitle(argument, child)),
            "discard" => DiscardCost(argument, child),
            "moveCard" => AbilityMoveLowering.Cost(argument, child),
            "returnTitledToHand" => new AbilityCost.ReturnTitledToHand(NamedCostTitle(argument, child)),
            "discardTop" => DeckDiscardCost(argument, child),
            "discardUntilMinionEngaged" => MinionEntryCost(argument, child),
            "dealEncounterCard" => EncounterCardCost(argument, child),
            "consumeCampaignCard" => new AbilityCost.ConsumeCampaignCard(CostCard(argument, child)),
            "removeCounters" => RemoveCounterCost(argument, child),
            "spend" => SpendCost(argument, child),
            "placeThreatOnMainScheme" => new AbilityCost.PlaceMainSchemeThreat(PositiveCount(argument, child)),
            "spendEnergyX" => EnergyCost(argument, child),
            "spendX" => PrintedXCost(argument, child),
            "discardFromHand" => new AbilityCost.DiscardFromHand(CountRange(argument, child)),
            "discardResourceFromHand" => new AbilityCost.DiscardFromHand(new AbilityCostRange.Exact(1))
                { Filter = new AbilityHandFilter.PrintedResource(Resource(argument, child)) },
            "discardClassFromHand" => new AbilityCost.DiscardFromHand(new AbilityCostRange.Exact(1))
                { Filter = new AbilityHandFilter.PrintedClass(CardClassName(argument, child)) },
            "exhaustChosen" => ExhaustChosenCost(argument, child),
            "chooseFromDiscard" => new AbilityCost.ChooseFromDiscard(NamedCostTitle(argument, child)),
            "heal" => HealCost(argument, child),
            "dealDamage" => DamageCost(argument, child, mustTakeAll: false),
            "takeDamage" => DamageCost(argument, child, mustTakeAll: true),
            _ => throw child.Error($"'{node.Kind}' is not a cost operation"),
        };
    }

    private static AbilityCost.ChooseScheme SchemeCost(AbilityValue value, AbilityLocation location)
    {
        FixedWord(value, location, "chosen");
        return new();
    }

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
    private static AbilityCost.Spend SpendCost(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.Map) return new(ResourceTypes(value, location), PrintedOnly: false);
        var fields = Fields(value, location, "count", "distinct", "printed");
        if (fields.TryGetValue("printed", out var printed))
        {
            return fields.Count == 1 ? new(ResourceTypes(printed, location.Child("printed")), PrintedOnly: true)
                : throw location.Error("a printed-resource price names its types and takes no other slot");
        }
        int amount = PositiveCount(Required(fields, "count", location), location.Child("count"));
        bool distinct = Marker(fields, "distinct", location);
        if (distinct && amount > Resources.Types.Length)
            throw location.Error("distinct resource count exceeds the resource types");
        return new("", PrintedOnly: false) { Generic = amount, DistinctTypes = distinct };
    }

    private static string NamedCostTitle(AbilityValue value, AbilityLocation location)
    {
        string title = Text(value, location);
        return !string.IsNullOrWhiteSpace(title) ? title
            : throw location.Error("expected a nonempty printed title");
    }

    private static AbilityCost.DiscardTop DeckDiscardCost(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "from", "count");
        var area = SearchArea(Required(fields, "from", location), location.Child("from"));
        if (area is not (AbilitySearchArea.YourDeck or AbilitySearchArea.EncounterDeck))
            throw location.Error("a deck discard cost requires yourDeck or encounterDeck");
        return new(area, PositiveCount(Required(fields, "count", location), location.Child("count")));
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

    internal static AbilityCost DiscardCost(AbilityValue value, AbilityLocation location)
    {
        if (AbilityRandomCardsLowering.TryLower(value, location) is { } random) return RandomDiscardCost(random, location);
        if (value is AbilityValue.Map)
        {
            var fields = Fields(value, location, "card");
            return new AbilityCost.Discard(CostCard(Required(fields, "card", location), location.Child("card")));
        }
        return new AbilityCost.Discard(CostCard(value, location));
    }

    // A cost is paid before the effect, so its random cards come from your own hand,
    // and a fixed count lets the payment check the hand. Both limits are ours.
    private static AbilityCost.RandomDiscardFromHand RandomDiscardCost(
        AbilityCardSelection.AtRandom random, AbilityLocation location) =>
        random is
        {
            Players: AbilityPlayerSelection.OnePlayer { Player: AbilityPlayer.You },
            Count: AbilityNumber.Constant { Value: > 0 and <= int.MaxValue } count,
        }
            ? new((int)count.Value)
            : throw location.Child("atRandom").Error("a random discard cost takes a fixed positive count from your hand");

    internal static AbilityCost.RemoveCounters RemoveCounterCost(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "counter", "count");
        string counter = Text(Required(fields, "counter", location), location.Child("counter"));
        if (counter.Length == 0)
        {
            throw location.Child("counter").Error("expected a nonempty counter name");
        }
        return new(CostCard(Required(fields, "card", location), location.Child("card")), counter,
            PositiveInteger(Required(fields, "count", location), location.Child("count")));
    }

    internal static AbilityCost.SpendX EnergyCost(AbilityValue value, AbilityLocation location)
    {
        if (Resource(value, location) != Resources.Energy) throw location.Error("expected 'energy'");
        return new();
    }

    // A printed card cost of X: the player defines X and pays X resources of any type
    // (rr:non-numerical-variable.1).
    internal static AbilityCost.SpendX PrintedXCost(AbilityValue value, AbilityLocation location)
    {
        FixedWord(value, location, "printed");
        return new() { Resource = null };
    }

    internal static AbilityCost.ExhaustChosen ExhaustChosenCost(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "from", "count", "trait");
        var from = SelectCards(Required(fields, "from", location), location.Child("from"));
        // A chosen exhaust cost is paid among one of four groups, each written through the
        // general selector and kept by name: the resolving player's characters or allies, the
        // upgrades they control on their hero, or every hero and ally. That closed set is ours.
        from = from switch
        {
            AbilityCardSelection.Filtered { Filter.SelectsCharactersYouControl: true } =>
                new AbilityCardSelection.Query(AbilityCardQuery.CharactersYouControl),
            AbilityCardSelection.Filtered { Filter.SelectsAlliesYouControl: true } =>
                new AbilityCardSelection.Query(AbilityCardQuery.AlliesYouControl),
            AbilityCardSelection.Filtered { Filter.SelectsHeroesAndAllies: true } =>
                new AbilityCardSelection.Query(AbilityCardQuery.HeroesAndAllies),
            AbilityCardSelection.Filtered { Filter.SelectsUpgradesOnYourHero: true } =>
                new AbilityCardSelection.Query(AbilityCardQuery.UpgradesOnYourHero),
            _ => from,
        };
        if (from is not AbilityCardSelection.Query
            { Kind: AbilityCardQuery.HeroesAndAllies or AbilityCardQuery.CharactersYouControl or AbilityCardQuery.AlliesYouControl or AbilityCardQuery.UpgradesOnYourHero } query)
        {
            throw location.Child("from").Error("expected a supported exhaust-cost relation");
        }
        AbilityCostRange range = fields.TryGetValue("count", out var count)
            ? CountRange(count, location.Child("count"))
            : new AbilityCostRange.Exact(1);
        return new(query.Kind, range) { Trait = OptionalText(fields, "trait", location) };
    }

    // A chosen cost names how many cards it selects: a positive integer
    // exactly, {"min": 1} for any number, or {"min": 1, "max": N} for up to N.
    // rr:cost.9: a cost requiring "any number" or "up to" some number of game
    // elements "requires a minimum of one such game element", so min is 1.
    // The spelling is the engine's choice.
    internal static AbilityCostRange CountRange(AbilityValue value, AbilityLocation location)
    {
        if (value is AbilityValue.Number) return new AbilityCostRange.Exact(PositiveCount(value, location));
        var fields = Fields(value, location, "min", "max");
        var min = Required(fields, "min", location);
        if (min is not AbilityValue.Number { Value: 1 })
            throw location.Child("min").Error("a chosen cost selects at least one card");
        return fields.TryGetValue("max", out var max)
            ? new AbilityCostRange.UpTo(PositiveCount(max, location.Child("max")))
            : new AbilityCostRange.Any();
    }

    internal static AbilityCost.Heal HealCost(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "amount");
        return new(CostCard(Required(fields, "card", location), location.Child("card")),
            PositiveInteger(Required(fields, "amount", location), location.Child("amount")));
    }

    internal static AbilityCost.Damage DamageCost(AbilityValue value, AbilityLocation location, bool mustTakeAll)
    {
        var fields = Fields(value, location, "cards", "amount");
        return new(CostCard(Required(fields, "cards", location), location.Child("cards")),
            PositiveInteger(Required(fields, "amount", location), location.Child("amount")), mustTakeAll);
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
