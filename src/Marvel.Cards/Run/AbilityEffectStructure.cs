using System.Collections.Immutable;
using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Read-only structural facts about checked instructions, without game state.</summary>
internal static class AbilityEffectStructure
{
    internal static IEnumerable<AbilityEffect> AllEffectChildren(AbilityEffect effect) => effect switch
    {
        AbilityEffect.Sequence sequence => sequence.Effects,
        AbilityEffect.Simultaneous simultaneous => simultaneous.Effects,
        AbilityEffect.Conditional conditional => ConditionalBranches(conditional),
        AbilityEffect.Dependent dependent => [dependent.Effect, dependent.Continuation],
        AbilityEffect.EachPlayer each => [each.Effect],
        AbilityEffect.ForEach repeated => [repeated.Effect],
        AbilityEffect.EachTime each => [each.Effect, each.Then],
        AbilityEffect.Choose choose => choose.Options,
        AbilityEffect.ChooseCard choose => [choose.Effect],
        AbilityEffect.Search search => [search.Then],
        AbilityEffect.AfterActivation after => [after.Effect],
        AbilityEffect.Power power => [.. power.Grants, power.Effect],
        AbilityEffect.ThwartGroup group => [group.Thwart],
        _ => [],
    };

    // Children that can resolve during an admitted sentence. This deliberately
    // excludes prompts and delayed future recipients from preflight traversal.
    internal static IEnumerable<AbilityEffect> ResolutionChildren(AbilityEffect effect) => effect switch
    {
        AbilityEffect.Sequence sequence => sequence.Effects,
        AbilityEffect.Simultaneous simultaneous => simultaneous.Effects,
        AbilityEffect.Conditional conditional => ConditionalBranches(conditional),
        AbilityEffect.Dependent dependent => [dependent.Effect, dependent.Continuation],
        AbilityEffect.Power { Kind: AbilityPowerKind.Defense } power => [power.Effect],
        AbilityEffect.DelayedDiscard => [EffectBody(effect)],
        AbilityEffect.DelayedStun => [],
        AbilityEffect.ForEach repeated => [repeated.Effect],
        AbilityEffect.EachTime each => [each.Effect, each.Then],
        _ => [],
    };

    internal static AbilityNumber? EffectAmount(AbilityEffect effect) => effect switch
    {
        AbilityEffect.ActivateEnemies activation => activation.Modifier,
        AbilityEffect.Heal heal => heal.Amount,
        AbilityEffect.SetHitPoints assignment => assignment.Remaining,
        AbilityEffect.Damage damage => damage.Amount,
        AbilityEffect.AttackDamage damage => damage.Amount,
        AbilityEffect.IndirectDamage damage => damage.Amount,
        AbilityEffect.MoveDamage damage => damage.Amount,
        AbilityEffect.PlaceThreat threat => threat.Amount,
        AbilityEffect.RemoveThreat threat => threat.Amount,
        AbilityEffect.PreventDamage damage => damage.Amount,
        AbilityEffect.GrantField grant => grant.Amount,
        AbilityEffect.DefineBaseValue definition => definition.Value,
        AbilityEffect.GrantControlledCharacters grant => grant.Amount,
        AbilityPricingEffect.ReduceNextCardCost reduction => reduction.Amount,
        _ => null,
    };

    internal static IEnumerable<AbilityNumber> EffectNumbers(AbilityEffect effect)
    {
        if (EffectAmount(effect) is { } amount) yield return amount;
        var count = effect switch
        {
            AbilityEffect.Power power => power.TargetCount,
            AbilityEffect.ForEach repeated => repeated.Count,
            _ when AbilityTakenCards.Taken(effect) is AbilityCardSelection.AtRandom random => random.Count,
            AbilityEffect.MoveCard { Cards: AbilityCardSelection.AtRandom random } => random.Count,
            AbilityEffect.DiscardTop discard => discard.Count,
            AbilityEffect.DiscardResourceIcons discard => discard.Count,
            AbilityCounterEffect.PlaceCounters counters => counters.Count,
            AbilityCounterEffect.RemoveCounters counters => counters.Count,
            AbilityEffect.PreventThreat prevention => prevention.Amount,
            _ => null,
        };
        if (count is not null) yield return count;
    }

    internal static IEnumerable<AbilityCondition> EffectConditions(AbilityEffect effect) => effect switch
    {
        AbilityEffect.Conditional conditional => [conditional.Test],
        AbilityEffect.EachTime each => [each.When],
        AbilityEffect.PreventDamageWhile prevention => [prevention.Condition],
        _ => [],
    };

    internal static IEnumerable<char> PaidResourceQueries(AbilityEffect effect) =>
        EffectConditions(effect).SelectMany(PaidResourceQueries)
            .Concat(EffectNumbers(effect).SelectMany(PaidResourceQueries))
            .Concat(AllEffectChildren(effect).SelectMany(PaidResourceQueries));

    internal static IEnumerable<char> PaidResourceQueries(AbilityCondition condition) => condition switch
    {
        AbilityCondition.All all => all.Operands.SelectMany(PaidResourceQueries),
        AbilityCondition.Any any => any.Operands.SelectMany(PaidResourceQueries),
        AbilityCondition.Negated negated => PaidResourceQueries(negated.Operand),
        AbilityCondition.AtLeast comparison => PaidResourceQueries(comparison.Value).Concat(PaidResourceQueries(comparison.Count)),
        _ => [],
    };

    internal static IEnumerable<char> PaidResourceQueries(AbilityNumber number) => number switch
    {
        AbilityNumber.Payment { Part: AbilityPaymentPart.Paid, Resource: { } resource } => [resource],
        AbilityNumber.Conditional conditional => PaidResourceQueries(conditional.Test)
            .Concat(PaidResourceQueries(conditional.Then)).Concat(PaidResourceQueries(conditional.Else)),
        AbilityNumber.Sum sum => sum.Operands.SelectMany(PaidResourceQueries),
        AbilityNumber.Product product => product.Operands.SelectMany(PaidResourceQueries),
        AbilityNumber.FloorDivide division => division.Operands.SelectMany(PaidResourceQueries),
        AbilityNumber.Minimum minimum => minimum.Operands.SelectMany(PaidResourceQueries),
        _ => [],
    };

    /// <summary>
    /// Resource declarations that provably increase a numeric result.
    /// </summary>
    /// <remarks>
    /// This deliberately recognizes only a positive, constant numeric branch.
    /// Other observable declarations remain player choices because the engine
    /// cannot rank their consequences without inventing a gameplay preference.
    /// </remarks>
    internal static IEnumerable<char> PreferredPaidResourceTypes(AbilityEffect effect) =>
        EffectNumbers(effect).SelectMany(PreferredPaidResourceTypes)
            .Concat(AllEffectChildren(effect).SelectMany(PreferredPaidResourceTypes));

    private static IEnumerable<char> PreferredPaidResourceTypes(AbilityNumber number)
    {
        if (number is AbilityNumber.Conditional
            {
                Test: var test,
                Then: AbilityNumber.Constant then,
                Else: AbilityNumber.Constant otherwise,
            }
            && AbilityPaidResourceQuery.Type(test) is { } paid && then.Value > otherwise.Value)
        {
            yield return paid;
        }

        IEnumerable<AbilityNumber> children = number switch
        {
            AbilityNumber.Conditional conditional => [conditional.Then, conditional.Else],
            AbilityNumber.Sum sum => sum.Operands,
            AbilityNumber.Product product => product.Operands,
            AbilityNumber.FloorDivide division => division.Operands,
            AbilityNumber.Minimum minimum => minimum.Operands,
            _ => [],
        };
        foreach (AbilityNumber child in children)
        {
            foreach (char resource in PreferredPaidResourceTypes(child))
            {
                yield return resource;
            }
        }
    }

    internal static ImmutableArray<AbilityEffect> OrderedEffects(AbilityEffect effect) => effect switch
    {
        AbilityEffect.Sequence sequence => sequence.Effects,
        AbilityEffect.Simultaneous simultaneous => simultaneous.Effects,
        _ => throw new InvalidOperationException("Expected an ordered effect collection"),
    };

    internal static AbilityEffect EffectBody(AbilityEffect effect) => effect switch
    {
        AbilityEffect.Dependent dependent => dependent.Effect,
        AbilityEffect.EachPlayer each => each.Effect,
        AbilityEffect.ForEach repeated => repeated.Effect,
        AbilityEffect.EachTime each => each.Effect,
        AbilityEffect.ChooseCard choose => choose.Effect,
        AbilityEffect.Search search => search.Then,
        AbilityEffect.AfterActivation after => after.Effect,
        AbilityEffect.Power power => power.Effect,
        AbilityEffect.DelayedDiscard delayed => new AbilityEffect.CardAction(AbilityCardInstruction.Discard, delayed.Card),
        _ => throw new InvalidOperationException("Expected an effect with a body"),
    };

    internal static AbilityEffect EffectFollowing(AbilityEffect effect) => effect switch
    {
        AbilityEffect.Dependent dependent => dependent.Continuation,
        AbilityEffect.EachTime each => each.Then,
        _ => throw new InvalidOperationException("Expected an effect with a continuation"),
    };

    internal static AbilityEffect? ConditionalBranch(AbilityEffect effect, string branch) =>
        (effect, branch) switch
        {
            (AbilityEffect.Conditional conditional, "then") => conditional.Then,
            (AbilityEffect.Conditional conditional, "else") => conditional.Else,
            _ => throw new InvalidOperationException("Expected a conditional branch"),
        };

    // The persisted path uses engine-chosen field spellings. Decode those
    // structural frames against typed instructions, not the supplied JSON.
    internal static AbilityEffect ContinuationChild(AbilityEffect effect, string field) => (effect, field) switch
    {
        (AbilityEffect.Conditional conditional, "then") when conditional.Then is { } then => then,
        (AbilityEffect.Conditional conditional, "else") when conditional.Else is { } otherwise => otherwise,
        (AbilityEffect.Dependent dependent, "effect") => dependent.Effect,
        (AbilityEffect.Dependent { OnFull: true } dependent, "then") => dependent.Continuation,
        (AbilityEffect.Dependent { OnFull: false } dependent, "otherwise") => dependent.Continuation,
        _ => throw new InvalidOperationException("The continuation does not identify an effect child"),
    };
    internal static IEnumerable<AbilityEffect> ConditionalBranches(AbilityEffect.Conditional conditional)
    {
        if (conditional.Then is { } then) yield return then;
        if (conditional.Else is { } otherwise) yield return otherwise;
    }

}
