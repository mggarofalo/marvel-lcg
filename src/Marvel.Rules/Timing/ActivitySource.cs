namespace Marvel.Rules.Timing;

/// <summary>What an attack or thwart is made with.</summary>
/// <remarks>
/// rr:attack-player-ability-type.1: "A hero or ally can use their basic attack power to attack
/// an enemy"; .2: "If a triggered ability is labeled as an attack ... resolving that ability is
/// considered to attack". rr:thwart.1 and .2 say the same of a thwart. So an activity has one
/// of two sources: the character's basic power, or the card whose labelled ability it is.
/// </remarks>
public abstract record ActivitySource
{
    private ActivitySource() { }

    /// <summary>The character's basic power (rr:basic-power.1).</summary>
    public sealed record BasicPower : ActivitySource;

    /// <summary>A card meeting stated criteria, whose labelled ability the activity is.</summary>
    public sealed record Meeting(ICardTest Test) : ActivitySource;
}
