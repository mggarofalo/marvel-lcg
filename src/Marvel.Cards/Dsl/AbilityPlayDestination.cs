namespace Marvel.Cards.Dsl;

/// <summary>Where a card that <c>putIntoPlay</c> puts into play goes.</summary>
/// <remarks>
/// <c>rr:play-put-into-play</c> names the act and leaves the place to the
/// ability. Every destination is one a printed ability names; the spellings are ours.
/// </remarks>
public enum AbilityPlayDestination
{
    /// <summary>The place the card's own text or type gives it.</summary>
    PrintedDestination,
    /// <summary>Engaged with the resolving player.</summary>
    EngagedWithYou,
    /// <summary>Engaged with the first player.</summary>
    EngagedWithFirstPlayer,
    /// <summary>An ally in the resolving player's play area, under their control.</summary>
    YourPlayArea,
    /// <summary>A villain in the resolving player's own game area (<c>pack:mc11:areas</c>).</summary>
    YourGameArea,
}
