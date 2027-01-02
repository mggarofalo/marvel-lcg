using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilityBookLowering;
using static Marvel.Cards.Dsl.AbilityConditionLowering;
using static Marvel.Cards.Dsl.AbilityCostLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilityModifierLowering;
using static Marvel.Cards.Dsl.AbilityProcedureLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using System.Collections.Immutable;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Dsl;

internal static class AbilityModifierLowering
{
    internal static AbilityEffect.ModifyPlayedEvent PlayedEventModifier(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "quantity", "amount");
        string quantity = Text(Required(fields, "quantity", location), location.Child("quantity"));
        string kind = quantity switch
        {
            "damage" => "eventDamage",
            "threatRemoval" => "eventThreatRemoval",
            _ => throw location.Error("expected damage or threatRemoval"),
        };
        long amount = Integer(Required(fields, "amount", location), location.Child("amount"));
        if (amount is <= 0 or > int.MaxValue) throw location.Error("expected a positive event modifier");
        return new(kind, (int)amount);
    }

    internal static AbilityEffect GrantEffect(AbilityValue value, AbilityLocation location, bool each, bool lasting)
    {
        string target = each ? "cards" : "card";
        var fields = GrantFields(value, location, target, each, lasting);
        if (fields.TryGetValue("during", out var during))
            return AbilityActivityGrantLowering.During(fields, target, during, location);
        if (fields.ContainsKey("ignores")) return AbilityActivityGrantLowering.LowerCardIgnores(fields, target, location);
        RequireOneSubject(fields, location);
        var cards = Selected(fields, target, location);
        string? until = lasting ? GrantTiming(Required(fields, "until", location), location.Child("until")) : null;
        if (fields.TryGetValue("trait", out var trait))
            return TraitGrant(fields, cards, trait, location, each, until);
        string field = Modifier(Required(fields, "keyword", location), location.Child("keyword"), keyword: true);
        // These defaults preserve the engine's distinct constant and lasting
        // modifier conventions; they are not inferred from a card's title.
        var amount = fields.TryGetValue("amount", out var number)
            ? Number(number, location.Child("amount")) : new AbilityNumber.Constant(lasting ? 0 : 1);
        ValidateNextTurnGrant(until, field, cards, amount, each, location);
        ValidateHandSizeMaximum(field, cards, amount, lasting, each, location);
        ValidateAllyLimitExclusion(field, cards, amount, lasting, each, location);
        return new AbilityEffect.GrantField(cards, field, amount, each, until is null ? null : new AbilityGrantPeriod.Until(until));
    }

    internal static void RequireOneSubject(IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location)
    {
        if (fields.ContainsKey("trait") == fields.ContainsKey("keyword"))
            throw location.Error("expected exactly one of 'trait' and 'keyword'");
    }

    // The slots of each grant word; only the plain grant can name an activity it lasts during, or what that activity ignores.
    private static IReadOnlyDictionary<string, AbilityValue> GrantFields(
        AbilityValue value, AbilityLocation location, string target, bool each, bool lasting) =>
        lasting ? Fields(value, location, target, "trait", "keyword", "amount", "until")
        : each ? Fields(value, location, target, "trait", "keyword", "amount")
        : Fields(value, location, target, "trait", "keyword", "amount", "during", "ignores");

    private static string GrantTiming(AbilityValue value, AbilityLocation location) =>
        Text(value, location) == TimingPoints.EndOfNextPlayerTurn
            ? TimingPoints.EndOfNextPlayerTurn : TimingPoint(value, location);

    private static void ValidateNextTurnGrant(string? until, string field, AbilityCardSelection cards,
        AbilityNumber amount, bool each, AbilityLocation location)
    {
        if (until == TimingPoints.EndOfNextPlayerTurn
            && (field is not (FormChangePermissions.ProhibitedField or ReadinessPermissions.ProhibitedField) || each
                || cards is not AbilityCardSelection.Bound { Binding: AbilityCardBinding.You }
                || amount is not AbilityNumber.Constant { Value: 1 }))
            throw location.Error("next-turn duration requires a form-change or ready prohibition on you");
    }

    private static void ValidateAllyLimitExclusion(string field, AbilityCardSelection cards,
        AbilityNumber amount, bool lasting, bool each, AbilityLocation location)
    {
        if (field != AllyLimitExclusion.Modifier) return;
        if (lasting || each || cards is not AbilityCardSelection.Bound { Binding: AbilityCardBinding.This }
            || amount is not AbilityNumber.Constant { Value: 1 })
            throw location.Error("ally-limit exclusion requires a constant self grant of 1");
    }

    private static void ValidateHandSizeMaximum(string field, AbilityCardSelection cards,
        AbilityNumber amount, bool lasting, bool each, AbilityLocation location)
    {
        if (field != "hand_size_maximum") return;
        if (lasting || each || cards is not AbilityCardSelection.Bound { Binding: AbilityCardBinding.You })
            throw location.Error("a hand-size maximum requires a constant grant to you");
        if (amount is not AbilityNumber.Constant { Value: > 0 })
            throw location.Error("a hand-size maximum requires a positive constant");
    }

    private static AbilityEffect.GrantTrait TraitGrant(IReadOnlyDictionary<string, AbilityValue> fields,
        AbilityCardSelection cards, AbilityValue trait, AbilityLocation location, bool each, string? until)
    {
        if (until == TimingPoints.EndOfNextPlayerTurn)
            throw location.Error("next-turn duration does not support trait grants");
        if (fields.ContainsKey("amount"))
            throw location.Error("a trait grant has no numeric amount");
        return new(cards, Text(trait, location.Child("trait")), each, until is null ? null : new AbilityGrantPeriod.Until(until));
    }

    internal static AbilityEffect.GrantControlledCharacters GrantControlledEffect(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "player", "fields", "amount", "until");
        var authored = Required(fields, "fields", location);
        if (authored is not AbilityValue.List list)
        {
            throw location.Child("fields").Error("expected a list of modifiable fields");
        }
        ImmutableArray<string> modifiers = [.. list.Values.Select((item, index) =>
            Modifier(item, location.Child("fields").Item(index), keyword: false))];
        return new(LowerPlayer(Required(fields, "player", location), location.Child("player")), modifiers,
            Numeric(fields, "amount", location), TimingPoint(Required(fields, "until", location), location.Child("until")));
    }

    /// <summary>The engine's name for a modifier a grant gives.</summary>
    /// <param name="value">The authored name.</param>
    /// <param name="location">Where it stands.</param>
    /// <param name="keyword">Whether the names only a grant's keyword slot takes are admitted.</param>
    /// <param name="use">Whether the grant lasts for the use of a basic power its ability answers.</param>
    internal static string Modifier(AbilityValue value, AbilityLocation location, bool keyword, bool use = false)
    {
        string name = Text(value, location);
        // Written onto the step that one use has queued, so it means nothing for any other period.
        if (name == ConsequentialDamageWaiver.Field && !use)
            throw location.Error($"'{name}' is granted for one use of a basic power: expected 'during' to be 'basicPower'");
        return StateFieldCatalog.IsModifiable(name) || keyword && (Keywords.Granted.Contains(name)
            || name == ExcessDamageThreat.Modifier || name == RevealRepetitions.Modifier
            || name == "hand_size_maximum" || name == AllyLimitExclusion.Modifier)
            ? name : throw location.Error($"'{name}' is not a modifier implemented by the engine");
    }

    internal static string TimingPoint(AbilityValue value, AbilityLocation location)
    {
        string name = Text(value, location);
        return name is TimingPoints.EndOfTurn or TimingPoints.EndOfPlayerPhase or TimingPoints.EndOfVillainPhase
            or TimingPoints.EndOfPhase or TimingPoints.EndOfRound
            ? name : throw location.Error($"'{name}' is not a supported timing point");
    }

    internal static AbilityEffect.PreventDamageFrom DamageProhibition(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "sourceKind", "sourceTrait");
        FixedWord(Required(fields, "card", location), location.Child("card"), "this");
        return new(ConditionCardKind(Required(fields, "sourceKind", location), location.Child("sourceKind")),
            Text(Required(fields, "sourceTrait", location), location.Child("sourceTrait")));
    }

    internal static AbilityEffect.PreventDamageWhile ConditionalDamageProhibition(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "condition");
        var target = Selected(fields, "card", location);
        if (target is not AbilityCardSelection.Titled and not AbilityCardSelection.Bound { Binding: AbilityCardBinding.This }
            and not AbilityCardSelection.Query { Kind: AbilityCardQuery.Villain })
            throw location.Child("card").Error("expected 'this', a printed-title target or the villain");
        return new(LowerCondition(Required(fields, "condition", location), location.Child("condition")))
        { Target = target is AbilityCardSelection.Bound ? null : target };
    }

    // rr:delayed-effect: a delayed effect "specifies a future timing point". rr:activation.8: an
    // activation resolves "to completion", with every ability it triggered, before the next. That
    // the point is the end of the activation in progress, after those abilities, is ours.
    private static AbilityEffect.AfterActivation AfterActivation(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityValue after, AbilityLocation location)
    {
        FixedWord(after, location.Child("after"), "activation");
        foreach (string other in (string[])["condition", "during"])
            if (fields.ContainsKey(other))
                throw location.Child(other).Error($"a delayed effect after an activation states no {other}");
        return new(LowerEffect(Required(fields, "effect", location), location.Child("effect")));
    }

    internal static AbilityEffect DelayedEffect(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "condition", "effect", "during", "after");
        if (fields.TryGetValue("after", out var after)) return AfterActivation(fields, after, location);
        string condition = Text(Required(fields, "condition", location), location.Child("condition"));
        if (!StepConditions.EveryCondition.Contains(condition))
        {
            throw location.Child("condition").Error($"'{condition}' is not an engine occurrence");
        }
        var effect = Operation(Required(fields, "effect", location), location.Child("effect"));
        if (effect.Kind == "giveStatus")
        {
            var nested = location.Child("effect/giveStatus");
            var status = Fields(effect.Argument, nested, "card", "status");
            string damaged = Text(Required(status, "card", nested), nested.Child("card"));
            if (damaged is not ("damaged" or "damagedHero"))
                throw nested.Child("card").Error("expected 'damaged' or 'damagedHero'");
            FixedWord(Required(status, "status", nested), nested.Child("status"), "stunned");
            if (condition != Steps.DamageDealt)
            {
                throw location.Child("condition").Error("a delayed stun requires WhenDamageDealt");
            }
            return new AbilityEffect.DelayedStun(fields.TryGetValue("during", out var during)
                ? AbilityActivityGrantLowering.Activity(during, location.Child("during")) : null, damaged == "damagedHero");
        }
        if (effect.Kind != "discard")
        {
            throw location.Child("effect").Error("only discard and damage-triggered stun are supported delayed effects");
        }
        if (fields.ContainsKey("during"))
        {
            throw location.Child("during").Error("a delayed discard does not implement a separate bound");
        }
        var discard = DiscardEffect(effect.Argument, location.Child("effect/discard"));
        // The delayed effect carries one card's selection; the choice to refuse several is ours.
        if (discard.Instruction != AbilityCardInstruction.Discard)
            throw location.Child("effect/discard/cards").Error("a delayed discard names one card");
        return new AbilityEffect.DelayedDiscard(discard.Selection, condition);
    }
}
