namespace Marvel.Cards.Dsl;

/// <summary>The facts of a card's face that a statistic reads.</summary>
public enum AbilityPrintedStatistic
{
    /// <summary>The printed resource cost (rr:cost), per-player scaling applied; an undefined X is zero.</summary>
    Cost,
    /// <summary>Every printed resource icon, wild its own value, without generator multipliers (rr:resource).</summary>
    PrintedResources,
    /// <summary>The boost icons counted for the card in this resolution (rr:boost-boost-icon).</summary>
    BoostIcons,
    /// <summary>One value when the card prints a star in its boost area (rr:star-icon).</summary>
    Star,
    /// <summary>The printed card type (rr:card-types).</summary>
    CardType,
    /// <summary>The card's traits (rr:traits).</summary>
    Traits,
}
