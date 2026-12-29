using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Describes a bounded set of complete checked effects; unknown structure is not flattened.</summary>
internal static class AbilityPersistentEffects
{
    internal static IReadOnlyList<PersistentEffect>? Describe(AbilityEffect effect)
    {
        var found = new List<PersistentEffect>();
        return Append(effect, found) ? found.ToArray() : null;
    }

    private static bool Append(AbilityEffect effect, List<PersistentEffect> found)
    {
        if (effect is AbilityEffect.Sequence sequence)
            return sequence.Effects.All(step => Append(step, found));
        if (effect is AbilityEffect.Conditional conditional)
            return AppendConditional(conditional, found);
        PersistentEffect? described = Single(effect);
        if (described is null) return false;
        found.Add(described);
        return true;
    }

    private static PersistentEffect? Single(AbilityEffect effect) => effect switch
    {
        _ when AbilityPrintedTextDescription.IsPhaseBlanking(effect) =>
            new("BlankPrintedText", "Source", Until: Marvel.Rules.Timing.TimingPoints.EndOfPhase),
        AbilityEffect.ChooseCard { From: AbilityCardSelection.Filtered,
            Effect: AbilityEffect.RemoveThreat { Schemes: AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen },
                Amount: AbilityNumber.Constant amount, OverridesCannotFrom: null } }
            => new("RemoveThreat", "ChosenScheme", amount.Value),
        AbilityEffect.CardAction action when Target(action.Selection) is { } target => Action(action.Instruction, target),
        // A grant for the use of a basic power has no statistic or end to name until that use is known.
        AbilityEffect.GrantField { Lasts: AbilityGrantPeriod.BasicPower }
            or AbilityEffect.GrantField { Field: Marvel.Rules.Play.BasicUse.InUse } => null,
        AbilityEffect.GrantField { EachCard: false, Amount: AbilityNumber.Constant amount } grant
            when Target(grant.Cards) is { } target => new("Grant", target, amount.Value, grant.Field, Until(grant.Lasts)),
        // The attack is the subject, and no card: rr:overkill.1, "this attack".
        AbilityActivityEffect.Grant grant => new("Grant", "Attack", Field: grant.Field, Until: Until(new AbilityGrantPeriod.During(grant.Activity))),
        AbilityEffect.DelayedDiscard delayed when Target(delayed.Card) is { } target
            => new("Discard", target, After: delayed.Condition),
        _ => null,
    };

    // What the descriptor calls the end of each period. These spellings are a view contract of
    // ours, kept apart from the timing points the engine expires at.
    private static string? Until(AbilityGrantPeriod? period) => period switch
    {
        null => null,
        AbilityGrantPeriod.Until until => until.TimingPoint,
        AbilityGrantPeriod.During { Activity: Marvel.Rules.Timing.ActivityKind.Attack } => "EndOfAttack",
        AbilityGrantPeriod.During { Activity: Marvel.Rules.Timing.ActivityKind.Thwart } => "EndOfThwart",
        AbilityGrantPeriod.During => "EndOfActivation",
        _ => throw new InvalidOperationException("Unknown grant period"),
    };

    private static PersistentEffect? Action(AbilityCardInstruction instruction, string target)
    {
        string? operation = instruction switch
        {
            AbilityCardInstruction.Ready => "Ready",
            AbilityCardInstruction.Exhaust => "Exhaust",
            AbilityCardInstruction.Discard => "Discard",
            AbilityCardInstruction.SoakDamage => "RedirectAllDamage",
            _ => null,
        };
        return operation is null ? null : new(operation, target);
    }

    private static bool AppendConditional(AbilityEffect.Conditional conditional, List<PersistentEffect> found)
    {
        if (conditional.Else is not null || conditional.Then is null || Threshold(conditional.Test) is not { } threshold)
            return false;
        IReadOnlyList<PersistentEffect>? effects = Describe(conditional.Then);
        if (effects is null || effects.Any(item => item.Condition is not null)) return false;
        found.AddRange(effects.Select(item => item with { Condition = threshold }));
        return true;
    }

    internal static bool CoveredByValues(AbilityEffect effect) => effect switch
    {
        AbilityEffect.GrantField grant => grant.Field is "attack" or "thwart" or "defense" or "recover"
            or "scheme" or "health" or "hand_size",
        AbilityEffect.DefineBaseValue => true,
        AbilityEffect.Sequence sequence => sequence.Effects.All(CoveredByValues),
        AbilityEffect.Conditional conditional => (conditional.Then is null || CoveredByValues(conditional.Then))
            && (conditional.Else is null || CoveredByValues(conditional.Else)),
        _ => false,
    };

    private static PersistentThreshold? Threshold(AbilityCondition condition) => condition switch
    {
        AbilityCondition.AtLeast
        {
            Value: AbilityNumber.CardValue { Card: var card, Property: AbilityCardNumberProperty.Damage },
            Count: AbilityNumber.Constant minimum,
        } when Target(card) is { } target => new(target, "damage", minimum.Value),
        AbilityCondition.AtLeast
        {
            Value: AbilityNumber.Counters { Card: var card, Counter: var counter },
            Count: AbilityNumber.Constant minimum,
        } when Target(card) is { } target => new(target, counter, minimum.Value),
        _ => null,
    };

    private static string? Target(AbilityCardSelection selection) => selection switch
    {
        AbilityCardSelection.Bound bound => bound.Binding switch
        {
            AbilityCardBinding.This => "Source",
            AbilityCardBinding.AttachedTo => "Host",
            AbilityCardBinding.You => "ActingIdentity",
            AbilityCardBinding.TriggerActor => "TriggerActor",
            AbilityCardBinding.TriggerSubject => "TriggerSubject",
            AbilityCardBinding.TriggerTarget => "TriggerTarget",
            _ => null,
        },
        _ => null,
    };
}
