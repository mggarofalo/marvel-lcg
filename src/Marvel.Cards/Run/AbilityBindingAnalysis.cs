using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

internal static class AbilityBindingAnalysis
{
    internal static bool BindingCanChange(AbilityEffect? effect) =>
        AbilityEffectBindingAnalysis.BindingCanChange(effect);

    internal static bool BindingCanChange(AbilityPlayerSelection players) =>
        AbilityEffectBindingAnalysis.BindingCanChange(players);

    internal static bool BindingCanChange(AbilityCondition condition) => condition switch
    {
        AbilityCondition.All all => all.Operands.Any(BindingCanChange),
        AbilityCondition.Any any => any.Operands.Any(BindingCanChange),
        AbilityCondition.Negated negated => BindingCanChange(negated.Operand),
        AbilityCondition.Exists exists => BindingCanChange(exists.Cards),
        AbilityCondition.CanThwart thwart => BindingCanChange(thwart.Schemes),
        AbilityCondition.LegalPractice practice => BindingCanChange(practice.Schemes),
        AbilityCondition.AutomaticThwart thwart => BindingCanChange(thwart.Scheme),
        AbilityCondition.AtLeast comparison => BindingCanChange(comparison.Value)
            || BindingCanChange(comparison.Count),
        AbilityCondition.InForm form => form.Player == AbilityPlayer.ChosenPlayer,
        AbilityCondition.CardText text => BindingCanChange(text.Card),
        AbilityCondition.IsKind kind => BindingCanChange(kind.Card),
        AbilityCondition.IsInPlay inPlay => BindingCanChange(inPlay.Card),
        AbilityCondition.IsEnemyAttacker attacker => BindingCanChange(attacker.Card),
        AbilityCondition.WasDefeatedByDamage defeated => BindingCanChange(defeated.Card),
        AbilityCondition.WasDefeated defeated => BindingCanChange(defeated.Card),
        AbilityCondition.DefendedBy defender => BindingCanChange(defender.Card),
        AbilityCondition.IsYourIdentity identity => BindingCanChange(identity.Card),
        AbilityCondition.Flag
            or AbilityCondition.CausedThreat or AbilityCondition.NamedInPlay or AbilityCondition.ActivationIs
            or AbilityCondition.MarkedThisRound => false,
        _ => throw new InvalidOperationException("Unknown compiled condition in binding analysis"),
    };

    internal static bool BindingCanChange(AbilityNumber number) => number switch
    {
        AbilityNumber.Sum sum => sum.Operands.Any(BindingCanChange),
        AbilityNumber.Product product => product.Operands.Any(BindingCanChange),
        AbilityNumber.FloorDivide division => division.Operands.Any(BindingCanChange),
        AbilityNumber.Minimum minimum => minimum.Operands.Any(BindingCanChange),
        AbilityNumber.CardValue value => BindingCanChange(value.Card),
        AbilityNumber.Counters counters => BindingCanChange(counters.Card),
        AbilityNumber.Modified modified => BindingCanChange(modified.Card),
        AbilityNumber.Count count => BindingCanChange(count.Cards),
        AbilityNumber.SumPrintedCost sum => BindingCanChange(sum.Cards),
        AbilityNumber.Conditional conditional => BindingCanChange(conditional.Test)
            || BindingCanChange(conditional.Then) || BindingCanChange(conditional.Else),
        AbilityNumber.ResolutionValue value => value.Kind == AbilityResolutionNumber.PowerAmount,
        AbilityNumber.Constant or AbilityNumber.PerPlayer or AbilityNumber.Result or AbilityNumber.Measure
            or AbilityNumber.Payment => false,
        _ => throw new InvalidOperationException("Unknown compiled number in binding analysis"),
    };

    internal static bool BindingCanChange(AbilityCardSelection selector) => selector switch
    {
        AbilityCardSelection.StatusCardsOn statuses => statuses.Host.Binding is AbilityCardBinding.Chosen or AbilityCardBinding.That,
        AbilityCardSelection.InPlayerArea area => area.Player == AbilityPlayer.ChosenPlayer,
        AbilityCardSelection.Bound bound => bound.Binding is AbilityCardBinding.Chosen or AbilityCardBinding.That
            or AbilityCardBinding.Revealed or AbilityCardBinding.AttachedThis,
        // A name is a choice's answer, as `chosen` is, or the targets a power was aimed at.
        AbilityCardSelection.Named => true,
        // A receipt grows as the steps before a read resolve.
        AbilityCardSelection.Receipt => true,
        AbilityCardSelection.Query => false,
        AbilityCardSelection.Filtered select => select.Filter.ReadsChosenPlayer
            || select.Filter.Except is { } except && BindingCanChange(except)
            || select.Filter.AttachedTo is { } host && BindingCanChange(host)
            || select.Filter.CorrespondingTo is { } paired && BindingCanChange(paired)
            || select.Filter.Relations.Any(relation => BindingCanChange(relation.Reference)),
        AbilityCardSelection.WithTrait trait => BindingCanChange(trait.Cards),
        AbilityCardSelection.WithStatus status => BindingCanChange(status.Cards),
        AbilityCardSelection.FirstAvailable fallback => fallback.Options.Any(BindingCanChange),
        AbilityCardSelection.Union union => union.Members.Any(BindingCanChange),
        AbilityCardSelection.Last trait => BindingCanChange(trait.Cards),
        AbilityCardSelection.InObjectIdOrder trait => BindingCanChange(trait.Cards),
        AbilityCardSelection.WithMatchingPlayerArea trait => BindingCanChange(trait.Cards),
        AbilityCardSelection.WithoutAnotherCopyAttached other => BindingCanChange(other.Cards),
        AbilityCardSelection.Discardable discardable => BindingCanChange(discardable.Cards),
        AbilityCardSelection.Ranked ranked => BindingCanChange(ranked.Cards),
        AbilityCardSelection.TopOf { Deck: AbilityDeck.VillainDeckOf villain } => BindingCanChange(villain.Villain),
        AbilityCardSelection.TopOf => false,
        AbilityCardSelection.AtRandom random => BindingCanChange(random.Players) || BindingCanChange(random.Count),
        AbilityCardSelection.DefeatedAllyInYourDiscardPile or AbilityCardSelection.DefeatedWithProfile or AbilityCardSelection.Titled or AbilityCardSelection.EnemiesWithTrait => false,
        _ => throw new InvalidOperationException("Unknown compiled selector in binding analysis"),
    };

    /// <summary>Whether an amount read now may differ when its step resolves, given the steps before it.</summary>
    /// <remarks>
    /// The number of cards exhausted this way is fixed by an accepted cost, and grows only when
    /// an earlier step of the ability exhausts by effect.
    /// </remarks>
    internal static bool AmountMayChange(AbilityNumber number, AbilityReachabilityContext reach) =>
        AmountMayChange(number) || CountsExhausted(number) && reach.PriorSteps.Any(ExhaustsByEffect);

    private static bool CountsExhausted(AbilityNumber number) => number switch
    {
        AbilityNumber.Measure { Of: AbilityReceipt.Exhausted, Field: AbilityReceiptField.Cards } => true,
        AbilityNumber.Sum sum => sum.Operands.Any(CountsExhausted),
        AbilityNumber.Product product => product.Operands.Any(CountsExhausted),
        AbilityNumber.FloorDivide division => division.Operands.Any(CountsExhausted),
        AbilityNumber.Minimum minimum => minimum.Operands.Any(CountsExhausted),
        _ => false,
    };

    private static bool ExhaustsByEffect(AbilityEffect effect) =>
        effect is AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust } or AbilityEffect.ExhaustAnyNumber
        || AbilityEffectStructure.AllEffectChildren(effect).Any(ExhaustsByEffect);

    internal static bool AmountMayChange(AbilityNumber number) => number switch
    {
        // An accepted exhaustion cost's receipt survives state changes and continuations.
        AbilityNumber.Measure { Of: AbilityReceipt.Exhausted, Field: AbilityReceiptField.Cards } => false,
        AbilityNumber.Constant or AbilityNumber.PerPlayer => false,
        AbilityNumber.ResolutionValue { Kind: AbilityResolutionNumber.PowerAmount } => false,
        AbilityNumber.Sum sum => sum.Operands.Any(AmountMayChange),
        AbilityNumber.Product product => product.Operands.Any(AmountMayChange),
        AbilityNumber.FloorDivide division => division.Operands.Any(AmountMayChange),
        AbilityNumber.Minimum minimum => minimum.Operands.Any(AmountMayChange),
        AbilityNumber.Result or AbilityNumber.CardValue or AbilityNumber.Counters
            or AbilityNumber.Modified or AbilityNumber.Count or AbilityNumber.SumPrintedCost or AbilityNumber.Conditional
            or AbilityNumber.Measure or AbilityNumber.Payment or AbilityNumber.ResolutionValue => true,
        _ => throw new InvalidOperationException("Unknown compiled number in mutation analysis"),
    };

    internal static bool ContainsPowerAmount(AbilityNumber number) => number switch
    {
        AbilityNumber.ResolutionValue value => value.Kind == AbilityResolutionNumber.PowerAmount,
        AbilityNumber.Sum sum => sum.Operands.Any(ContainsPowerAmount),
        AbilityNumber.Product product => product.Operands.Any(ContainsPowerAmount),
        AbilityNumber.FloorDivide division => division.Operands.Any(ContainsPowerAmount),
        AbilityNumber.Minimum minimum => minimum.Operands.Any(ContainsPowerAmount),
        AbilityNumber.Conditional conditional => ContainsPowerAmount(conditional.Test)
            || ContainsPowerAmount(conditional.Then) || ContainsPowerAmount(conditional.Else),
        AbilityNumber.Constant or AbilityNumber.PerPlayer or AbilityNumber.Result
            or AbilityNumber.CardValue or AbilityNumber.Counters or AbilityNumber.Modified
            or AbilityNumber.Count or AbilityNumber.SumPrintedCost or AbilityNumber.Measure or AbilityNumber.Payment => false,
        _ => throw new InvalidOperationException("Unknown compiled number in power-binding analysis"),
    };

    internal static bool ContainsPowerAmount(AbilityCondition condition) => condition switch
    {
        AbilityCondition.All all => all.Operands.Any(ContainsPowerAmount),
        AbilityCondition.Any any => any.Operands.Any(ContainsPowerAmount),
        AbilityCondition.Negated negated => ContainsPowerAmount(negated.Operand),
        AbilityCondition.AtLeast comparison => ContainsPowerAmount(comparison.Value)
            || ContainsPowerAmount(comparison.Count),
        AbilityCondition.Flag
            or AbilityCondition.CausedThreat or AbilityCondition.Exists or AbilityCondition.CanThwart or AbilityCondition.LegalPractice
            or AbilityCondition.AutomaticThwart or AbilityCondition.NamedInPlay or AbilityCondition.InForm
            or AbilityCondition.ActivationIs or AbilityCondition.CardText or AbilityCondition.IsKind
            or AbilityCondition.WasDefeatedByDamage or AbilityCondition.WasDefeated or AbilityCondition.DefendedBy or AbilityCondition.IsYourIdentity
            or AbilityCondition.IsEnemyAttacker or AbilityCondition.IsInPlay or AbilityCondition.MarkedThisRound => false,
        _ => throw new InvalidOperationException("Unknown compiled condition in power-binding analysis"),
    };

}
