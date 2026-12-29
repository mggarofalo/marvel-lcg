namespace Marvel.Rules.Play;

/// <summary>Triggering conditions specific to a printed basic power.</summary>
public static class BasicPowerTiming
{
    /// <summary>A character is using its basic attack or thwart power, before the damage or threat removal resolves.</summary>
    /// <remarks>
    /// "When you use one of your hero's basic powers": one condition for either power, carried by
    /// the same occurrence that carries the attack's or the thwart's own initiation. The name is ours.
    /// </remarks>
    public const string Initiated = "WhenBasicPowerInitiated";
    /// <summary>A successful basic thwart has resolved.</summary>
    public const string ThwartEnds = "WhenBasicThwartEnds";
    /// <summary>A character has used its basic recovery power.</summary>
    public const string RecoveryUsed = "WhenBasicRecoveryUsed";
}
