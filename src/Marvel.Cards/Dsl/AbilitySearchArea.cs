using System.Collections.Immutable;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>Areas supported by ability searches.</summary>
public enum AbilitySearchArea
{
    /// <summary>The encounter deck.</summary>
    EncounterDeck,
    /// <summary>The encounter discard pile.</summary>
    EncounterDiscardPile,
    /// <summary>The scenario's set-aside area.</summary>
    ScenarioSetAside,
    /// <summary>The resolving player's deck.</summary>
    YourDeck,
    /// <summary>The resolving player's discard pile.</summary>
    YourDiscardPile,
    /// <summary>The resolving player's hand.</summary>
    YourHand,
    /// <summary>The resolving player's nemesis set, set aside out of play.</summary>
    /// <remarks>
    /// rr:nemesis-encounter-set: "each player sets aside the cards from their associated nemesis
    /// set, out of play." Only a selection or a search names it; no deck effect does.
    /// </remarks>
    YourNemesisSetAside,
    /// <summary>The status cards on the characters in play.</summary>
    /// <remarks>
    /// rr:status-cards: a status card is placed on the character that receives it. The engine holds
    /// each on its character, outside the areas in play, so a selection names them as an area; that
    /// spelling is ours. Only the general selector names it, and no action takes its cards.
    /// </remarks>
    StatusCards,
    /// <summary>The cards stored beneath the card a filter's <see cref="AbilityCardFilter.AttachedTo"/> names.</summary>
    /// <remarks>
    /// rr:in-play-and-out-of-play.10: "Facedown cards attached to in-play cards are out of play."
    /// That a card stored faceup beneath another is out of play too is ours. A search names no
    /// such area: only the general selector does, with the card they are beneath.
    /// </remarks>
    Beneath,
    /// <summary>The declared area a filter's <see cref="AbilityCardFilter.DeclaredArea"/> names.</summary>
    /// <remarks>
    /// rr:in-play-and-out-of-play.4: an ability reaches an out-of-play area only by naming it.
    /// A selection reads a declared pile or discard pile, which are open; a declared deck is
    /// hidden and is not selected from. A selection names one declared area and no other area
    /// beside it, which is ours: no card prints a mixed list.
    /// </remarks>
    Declared,
}
