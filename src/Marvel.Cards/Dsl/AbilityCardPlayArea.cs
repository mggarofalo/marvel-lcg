namespace Marvel.Cards.Dsl;

/// <summary>The play area the general card selector keeps cards of.</summary>
/// <remarks>
/// rr:play-area: "There are two types of play areas: a player's play area and the villain's play
/// area." rr:play-area.3: "A card cannot be in more than one play area at a time."
/// </remarks>
public enum AbilityCardPlayArea
{
    /// <summary>The resolving player's play area.</summary>
    You,
    /// <summary>Any player's play area.</summary>
    APlayer,
    /// <summary>The villain's play area.</summary>
    Villain,
}
