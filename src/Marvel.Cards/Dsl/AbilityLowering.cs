using System.Collections.Immutable;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Cards.Run;
using static Marvel.Cards.Dsl.AbilityConditionLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Checks authored syntax and lowers it into engine-owned language operations.</summary>
public static class AbilityLowering
{
    /// <summary>Lowers the complete authored ability book.</summary>
    public static AbilityProgram Book(AbilityBook book) =>
        AbilityBookLowering.LowerBook(book);

    /// <summary>Lowers a card-selection expression.</summary>
    public static AbilityCardSelection Cards(
        AbilityValue value, AbilityLocation location) =>
        AbilitySelectorLowering.SelectCards(value, location);

    /// <summary>Lowers an ability cost.</summary>
    public static AbilityCost Cost(AbilityValue value, AbilityLocation location) =>
        AbilityCostLowering.LowerCost(value, location);

    /// <summary>Lowers an ability effect.</summary>
    public static AbilityEffect Effect(AbilityValue value, AbilityLocation location) =>
        AbilityEffectLowering.LowerEffect(value, location);

    /// <summary>Lowers an ability condition.</summary>
    public static AbilityCondition Condition(
        AbilityValue value, AbilityLocation location) =>
        AbilityConditionLowering.LowerCondition(value, location);

    /// <summary>Lowers a player reference.</summary>
    public static AbilityPlayer Player(AbilityValue value, AbilityLocation location) =>
        AbilityConditionLowering.LowerPlayer(value, location);

    /// <summary>Lowers a numeric expression, including its queries and conditions.</summary>
    /// <remarks>
    /// This method does not evaluate a game or select a
    /// branch: every operand is checked in authored order.
    /// </remarks>
    public static AbilityNumber Number(AbilityValue value, AbilityLocation location)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(location);
        if (value is AbilityValue.Number number)
        {
            return new AbilityNumber.Constant(number.Value);
        }

        if (value is not AbilityValue.Map { Entries.Count: 1 } map)
        {
            throw location.Error("expected a number or one numeric operation");
        }

        var (kind, argument) = map.Entries.First();
        var child = location.Child(kind);
        return kind switch
        {
            "perPlayer" => PerPlayer(argument, child),
            "result" => new AbilityNumber.Result(ResultName(argument, child)),
            "add" => new AbilityNumber.Sum(Operands(argument, child, nonempty: false)),
            "mul" => Product(argument, child),
            "floorDiv" => AbilityFloorDivision.Lower(argument, child),
            "min" => new AbilityNumber.Minimum(Operands(argument, child, nonempty: true)),
            "tokensOn" => CardNumber(argument, child, AbilityStatistics.Threat),
            "damageOn" => CardNumber(argument, child, AbilityStatistics.Damage),
            "remainingHealth" => CardNumber(argument, child, AbilityStatistics.RemainingHealth),
            "startingHealth" => CardNumber(argument, child, AbilityStatistics.PrintedHealth),
            "boostIcons" => CardNumber(argument, child, AbilityStatistics.BoostIcons),
            "countersOn" => Counters(argument, child),
            "modified" => Modified(argument, child),
            "count" => new AbilityNumber.Count(SelectCards(argument, child)),
            "measure" => AbilityPaymentMeasureLowering.Part(argument) is { } part
                ? AbilityPaymentMeasureLowering.Lower(argument, part, child) : AbilityMeasureLowering.Lower(argument, child),
            "sumPrintedCost" => CardNumber(argument, child, AbilityStatistics.Cost),
            "if" => ConditionalNumber(argument, child),
            "receivedAttackDamage" => FixedNumber(argument, child, "game", AbilityResolutionNumber.ReceivedAttackDamage),
            // Engine choice: this spelling names the bound attack-end recipient.
            "attackExcessDamage" => FixedNumber(argument, child, "trigger.target", AbilityResolutionNumber.AttackExcessDamage),
            // Engine choice: this spelling names the bound recipient of a WhenAttackDealtDamage instance.
            "attackDamageDealt" => FixedNumber(argument, child, "trigger.target", AbilityResolutionNumber.AttackDamageDealt),
            "completedAttackDamageDealt" => FixedNumber(argument, child, "game", AbilityResolutionNumber.CompletedAttackDamageDealt),
            // Engine choice: this spelling names the interrupted damage occurrence.
            "incomingDamage" => FixedNumber(argument, child, "trigger", AbilityResolutionNumber.IncomingDamage),
            "activationAttacksAgainstYou" => FixedNumber(argument, child, "game", AbilityResolutionNumber.ActivationAttacksAgainstYou),
            "powerAmount" => FixedNumber(argument, child, "cardsDiscarded", AbilityResolutionNumber.PowerAmount),
            _ => throw child.Error($"'{kind}' is not a numeric operation"),
        };
    }

    // rr:per-player-icon: the icon "next to a value multiplies that value by the number of players
    // who started the scenario". No printed value is below zero, so a negative one is refused.
    private static AbilityNumber.PerPlayer PerPlayer(AbilityValue value, AbilityLocation location)
    {
        long printed = Integer(value, location);
        return printed >= 0 ? new(printed) : throw location.Error("a per-player value is not negative");
    }

    // rr:for-each: "an effect is repeated based on the number of a countable game element", which a
    // card prints as "N for each". So a product is one amount taken a written number of times: at
    // most one operand is anything but a written integer. That a factor may be negative is ours.
    private static AbilityNumber.Product Product(AbilityValue value, AbilityLocation location)
    {
        var operands = Operands(value, location, nonempty: false);
        return operands.Count(operand => operand is not AbilityNumber.Constant) <= 1
            ? new(operands)
            : throw location.Error("a product multiplies one amount by written integers; at most one operand is an amount that is read");
    }

    internal static ImmutableArray<AbilityNumber> Operands(
        AbilityValue value, AbilityLocation location, bool nonempty)
    {
        if (value is not AbilityValue.List list)
        {
            throw location.Error("expected a list of numeric operands");
        }
        if (nonempty && list.Values.Count == 0)
        {
            throw location.Error("expected at least one numeric operand");
        }

        var lowered = ImmutableArray.CreateBuilder<AbilityNumber>(list.Values.Count);
        for (int index = 0; index < list.Values.Count; index++)
        {
            lowered.Add(Number(list.Values[index], location.Item(index)));
        }
        return lowered.MoveToImmutable();
    }

    internal static long Integer(AbilityValue value, AbilityLocation location) =>
        value is AbilityValue.Number number
            ? number.Value
            : throw location.Error("expected an integer");

    internal static string Text(AbilityValue value, AbilityLocation location) =>
        value is AbilityValue.Word word
            ? word.Value
            : throw location.Error("expected a word");

    // The older value words: each is the total of one statistic over the cards it names.
    internal static AbilityNumber.Measure CardNumber(
        AbilityValue value, AbilityLocation location, AbilityStatistic statistic) =>
        AbilityStatistics.Total(SelectCards(value, location), statistic);

    internal static AbilityNumber.Counters Counters(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "counter");
        return new(SelectCards(Required(fields, "card", location), location.Child("card")),
            Text(Required(fields, "counter", location), location.Child("counter")));
    }

    internal static AbilityNumber.Measure Modified(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "field");
        string field = Text(Required(fields, "field", location), location.Child("field"));
        // "that power", of any character, while a basic power is in use (BasicUse.Power); no state field.
        if (field != BasicUse.InUse && (!StateFieldCatalog.IsModifiable(field) || field == ConsequentialDamageWaiver.Field))
        {
            throw location.Child("field").Error($"'{field}' is not an engine-owned modifiable field");
        }
        return AbilityStatistics.Total(
            SelectCards(Required(fields, "card", location), location.Child("card")), AbilityStatistics.Current(field));
    }

    internal static AbilityNumber.Conditional ConditionalNumber(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "test", "then", "else");
        return new(LowerCondition(Required(fields, "test", location), location.Child("test")),
            Number(Required(fields, "then", location), location.Child("then")),
            fields.TryGetValue("else", out var otherwise)
                ? Number(otherwise, location.Child("else")) : new AbilityNumber.Constant(0));
    }

    internal static AbilityNumber.ResolutionValue FixedNumber(
        AbilityValue value, AbilityLocation location, string expected, AbilityResolutionNumber kind)
    {
        FixedWord(value, location, expected);
        return new(kind);
    }

    internal static void FixedWord(AbilityValue value, AbilityLocation location, string expected)
    {
        if (!string.Equals(Text(value, location), expected, StringComparison.Ordinal))
        {
            throw location.Error($"expected '{expected}'");
        }
    }

    internal static char Resource(AbilityValue value, AbilityLocation location) =>
        AbilityResourceLowering.ResourceType(value, location);

    // Engine choice: a whole-hand discard by kind admits only the kind a card needs.
    internal static CardKind HandCardKind(AbilityValue value, AbilityLocation location) =>
        string.Equals(Text(value, location), "event", StringComparison.Ordinal)
            ? CardKind.Event : throw location.Error("expected the hand card kind 'event'");

    internal static string ResultName(AbilityValue value, AbilityLocation location)
    {
        string name = Text(value, location);
        return name is "healed" or "found" or "resourceTypes" or "schemesCleared"
            or "threatMoved" or "threatRemovedByMove" or "destinationForcedResponseTriggered"
            or "treacheriesLookedAt" or "boostIconsLookedAt" or "activationDamage" or "activationDamagePlaced" or "activationDamageToYou" or "activationThreat" or "activationMade" or "activationDefeatedCharacters" or "activationUndefended" or "cancelledBoostIcons" or "excessDamageDealt" or "printedCostPlayed"
            ? name : throw location.Error($"'{name}' is not an authored resolution result");
    }
}
