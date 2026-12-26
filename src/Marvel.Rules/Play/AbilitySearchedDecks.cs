using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>The decks an ability searched, each shuffled once when the ability completes.</summary>
public static class AbilitySearchedDecks
{
    /// <summary>Records that the resolving invocation searched a deck, which is shuffled when that invocation completes.</summary>
    /// <remarks>
    /// <c>rr:search.3</c>: "If any portion of a deck is searched, upon completion of that game
    /// step, game function, or card ability, shuffle that entire deck." Where completion falls is
    /// ours: an invocation completes once its text and every procedure it owns have finished, so
    /// a card the search found enters play or is revealed, and resolves the abilities this
    /// invocation owns, against the deck as it was searched; the shuffle follows them.
    /// </remarks>
    /// <exception cref="InvalidOperationException">No invocation is resolving.</exception>
    public static void RecordSearch(this AbilityExecutions executions, World world, Area deck) =>
        (executions.Owner ?? throw new InvalidOperationException(
            "a deck is searched only by a resolving invocation, which shuffles it on completion"))
        .RecordSearch(world, deck);
}
