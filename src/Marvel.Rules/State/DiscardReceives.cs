using System.Collections.Immutable;

namespace Marvel.Rules.State;

/// <summary>Which discarded cards a declared discard pile takes instead of their ordinary pile.</summary>
/// <remarks>
/// <para>
/// <c>pack:mc10:side-scheme-deck</c>: "When a side-scheme is defeated or
/// otherwise discarded, place it in the side-scheme discard pile." The inserts
/// name the cards a pile takes by what is printed on them, so the filter is
/// over printed facts and the card's owner, never over where a card began.
/// </para>
/// <para>
/// A card matches when it meets every criterion that is stated; at least one
/// must be. That the criteria are these three is the engine's choice.
/// </para>
/// </remarks>
/// <param name="Kinds">The printed card types taken; empty when type is not a criterion.</param>
/// <param name="Set">The printed set taken, or null when the set is not a criterion.</param>
/// <param name="ScenarioOwned">Whether only cards no player owns are taken.</param>
public sealed record DiscardReceives(
    ImmutableArray<CardKind> Kinds, string? Set = null, bool ScenarioOwned = false)
{
    /// <summary>Whether any criterion is stated.</summary>
    public bool StatesACriterion => !Kinds.IsDefaultOrEmpty || Set is not null || ScenarioOwned;

    /// <summary>Whether a card meets every stated criterion.</summary>
    /// <param name="facts">The printed card data.</param>
    /// <param name="card">The card being discarded.</param>
    public bool Matches(ICardFacts facts, Card card)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(card);
        return (Kinds.IsDefaultOrEmpty || Kinds.Contains(facts.Kind(card.FaceId)))
            && (Set is null || string.Equals(Set, facts.EncounterSet(card.FaceId), StringComparison.Ordinal))
            && (!ScenarioOwned || card.Owner < 0);
    }
}
