using Marvel.Rules.Play;

namespace Marvel.Cards.Run;

/// <summary>What a payer has said about a cost when an action is admitted with it.</summary>
/// <param name="Selection">The cards the cost's choice is answered with, or null to admit under any.</param>
/// <param name="Reduction">The reduction a scoped play supplies to the paid card.</param>
/// <param name="Number">The number of counters the payer defined, or null to admit under any.</param>
internal readonly record struct AbilityCostAnswer(
    IReadOnlyList<int>? Selection = null, ScopedCardCostReduction? Reduction = null, long? Number = null);
