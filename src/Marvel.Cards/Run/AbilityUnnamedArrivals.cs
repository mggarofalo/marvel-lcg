using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Cards a traced payment puts into an open area outside play that the projection cannot name.</summary>
/// <remarks>
/// The top card of a deck is hidden until it is taken (rr:deck), so a payment that discards it
/// puts a card nobody can name into a discard pile. The pile is open (rr:discard-pile.2: "Each
/// discard pile is open information"), and how many cards it holds is public whatever they are.
/// A selection with no criterion but its areas therefore selects each such card; one with a
/// criterion may or may not, which is not known before the payment. An unnamed card is counted
/// only on a board with at most one game area, where every card may be affected
/// (pack:mc11:areas); that is ours.
/// </remarks>
internal sealed class AbilityUnnamedArrivals
{
    private readonly Dictionary<(DeckType Type, int Player), long> counts = [];
    private readonly HashSet<DeckType> touched = [];

    /// <summary>The types of the areas a card arrived in or that were emptied.</summary>
    internal IReadOnlySet<DeckType> Touched => touched;

    internal void Arrive((DeckType Type, int Player) area, long count)
    {
        counts[area] = counts.GetValueOrDefault(area) + count;
        touched.Add(area.Type);
    }

    /// <summary>How many unnamed cards the area holds.</summary>
    internal long In((DeckType Type, int Player) area) => counts.GetValueOrDefault(area);

    /// <summary>Records that every card left the area, as when a discard pile is made into a deck.</summary>
    internal void Empty((DeckType Type, int Player) area)
    {
        counts.Remove(area);
        touched.Add(area.Type);
    }

    /// <summary>Whether the selection outside play selects a card on the traced board, or null where that is not known.</summary>
    internal bool? Exists(AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context) =>
        AbilityOpenAreaProjection.Cards(filter, state, context.Query).Count > 0 ? true
            : Unnamed(filter, context) == 0 ? false
            : Selects(filter, context) ? true : null;

    /// <summary>How many cards the selection outside play selects on the traced board, or null where that is not known.</summary>
    internal long? Count(AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context)
    {
        long named = AbilityOpenAreaProjection.Cards(filter, state, context.Query).Count;
        long unnamed = Unnamed(filter, context);
        return unnamed == 0 ? named : Selects(filter, context) ? AbilityAmounts.SaturatingSum(named, [unnamed]) : null;
    }

    // The unnamed cards in the areas the selection reads, each area being the player's it names.
    private long Unnamed(AbilityCardFilter filter, AbilityAdmissionContext context) =>
        counts.Where(pair => filter.Areas.Any(area => AbilityCardFilterAreas.AreaType(filter, area) == pair.Key.Type
                && (pair.Key.Player < 0 || pair.Key.Player == AbilityCardFilterAreas.Player(filter, area, context.Query))))
            .Sum(pair => pair.Value);

    private static bool Selects(AbilityCardFilter filter, AbilityAdmissionContext context) =>
        filter.KeepsEveryCard && context.World.GameAreas.Count <= 1;
}
