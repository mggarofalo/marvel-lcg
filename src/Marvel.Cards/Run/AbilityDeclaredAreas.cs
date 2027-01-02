using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Reads of a declared area that make nothing and show nothing.</summary>
/// <remarks>
/// How many cards any area holds is public. A declared pile and a discard pile are open
/// (<c>rr:discard-pile.2</c> for a discard pile; a declared pile's cards enter faceup), so
/// their cards are read by any analysis. A declared deck is hidden: only its count is read
/// here, and only the take reads its top card. An area no step has written to yet holds no
/// card and is not made by being asked about.
/// </remarks>
internal static class AbilityDeclaredAreas
{
    /// <summary>The cards in the declared area, first to last; empty when no card has entered it.</summary>
    /// <exception cref="InvalidOperationException">The game brings no such area.</exception>
    internal static IReadOnlyList<Card> Cards(World world, AbilityDeclaredArea area)
    {
        if (world.AreaDeclarations().Find(area.Id) is null)
            throw new InvalidOperationException($"this game brings no declared area '{area.Id}'");
        return world.Areas.FirstOrDefault(made => made.DeclaredId == area.Id)?.Cards ?? [];
    }

    /// <summary>How many cards a take of the declared deck's top can reach: its own, and its discard pile's, which refills it.</summary>
    internal static int Reachable(World world, AbilityDeclaredArea deck) =>
        Cards(world, deck).Count + (deck.Bound.DiscardPile is { } pile ? Cards(world, new(pile.Id, deck.Bound)).Count : 0);

    /// <summary>The area types a take of the declared deck's top reads or changes.</summary>
    internal static DeckType[] TakenTypes(AbilityDeclaredArea deck) =>
        deck.Bound.DiscardPile is null ? [DeckType.DeclaredDeck] : [DeckType.DeclaredDeck, DeckType.DeclaredDiscardPile];
}
