namespace Marvel.Cards.Dsl;

/// <summary>What the tokens on a card in play amount to.</summary>
public enum AbilityCardQuantity
{
    /// <summary>Threat on the card (rr:threat).</summary>
    Threat,
    /// <summary>Damage on the card (rr:sustained-damage).</summary>
    Damage,
    /// <summary>Maximum hit points less damage, not below zero (rr:remaining-hit-points).</summary>
    RemainingHealth,
}
