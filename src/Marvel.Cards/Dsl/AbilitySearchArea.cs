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
    /// <summary>The cards stored beneath the card a filter's <see cref="AbilityCardFilter.AttachedTo"/> names.</summary>
    /// <remarks>
    /// rr:in-play-and-out-of-play.10: "Facedown cards attached to in-play cards are out of play."
    /// That a card stored faceup beneath another is out of play too is ours. A search names no
    /// such area: only the general selector does, with the card they are beneath.
    /// </remarks>
    Beneath,
}
