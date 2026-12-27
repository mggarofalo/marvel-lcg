using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>What a union of card selections selects, and in what order.</summary>
/// <remarks>
/// The owner of <see cref="AbilityCardSelection.Union"/>: each reading (the live board, a projected
/// board, a trace) reads every member with its own reader and joins them here. The order is ours,
/// since no rule orders the cards one effect affects: the members as written, each in its own
/// order, and a card several members select keeps its first place.
/// </remarks>
internal static class AbilityCardUnions
{
    /// <summary>The cards the members select, read by <paramref name="read"/>, in the union's order.</summary>
    internal static List<Card> Of(AbilityCardSelection.Union union, Func<AbilityCardSelection, IEnumerable<Card>> read) =>
        [.. union.Members.SelectMany(read).DistinctBy(card => card.ObjectId)];

    /// <summary>Puts traced candidates of a union, given as the board holds them, into the union's order.</summary>
    /// <remarks>Each card stands with the first member that keeps it on the traced board; the sort is stable.</remarks>
    internal static IEnumerable<Card> InMemberOrder(
        AbilityCardSelection.Union union, IEnumerable<Card> candidates, AbilitySelectorTraceContext trace) =>
        candidates.OrderBy(card => FirstMember(union, card, trace));

    private static int FirstMember(AbilityCardSelection.Union union, Card card, AbilitySelectorTraceContext trace)
    {
        for (int member = 0; member < union.Members.Length; member++)
            if (AbilitySelectorTrace.TraceSelectorMatches(union.Members[member], card, trace)) return member;
        return union.Members.Length;
    }
}
