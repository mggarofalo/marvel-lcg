using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>Reads the card-defined counter pool without requiring ability execution.</summary>
public interface ICardCounterPools
{
    /// <summary>The counter pool this card enters play with, or null.</summary>
    /// <remarks>
    /// The default derives the Uses keyword for rules-only callers. The card
    /// interpreter reads the same keyword and adds the authored pool of a card
    /// that prints "enters play with" text, which does not discard at zero.
    /// </remarks>
    CardCounterPool? CounterPool(World world, Card card) => Reveal.Uses(world.Facts.Attributes(card.FaceId));
}
