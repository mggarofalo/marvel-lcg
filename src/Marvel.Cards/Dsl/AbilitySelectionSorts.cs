using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>What the kind of a selection says before any game is played.</summary>
internal static class AbilitySelectionSorts
{
    /// <summary>Whether a selection of this kind can keep several cards.</summary>
    /// <remarks>
    /// A binding, a name a choice bound, a title, the last card of a selection and the queries
    /// for the one villain, main scheme or Invocation top each name one card or none. Every other
    /// kind is a set, however many cards it happens to keep. The split is ours.
    /// </remarks>
    internal static bool Several(AbilityCardSelection selection) => selection switch
    {
        AbilityCardSelection.Bound or AbilityCardSelection.Titled or AbilityCardSelection.Last => false,
        AbilityCardSelection.Named named => named.Several,
        AbilityCardSelection.Query
        { Kind: AbilityCardQuery.Villain or AbilityCardQuery.MainScheme or AbilityCardQuery.InvocationTop } => false,
        _ => true,
    };

    /// <summary>Whether a select names card kinds and none of them is a villain's or a minion's.</summary>
    internal static bool KeepsNoEnemy(AbilityCardSelection selection) =>
        selection is AbilityCardSelection.Filtered { Filter.Kinds: { Length: > 0 } kinds }
        && !kinds.Any(kind => CardKinds.IsVillain(kind) || kind == CardKind.Minion);
}
