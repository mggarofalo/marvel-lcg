namespace Marvel.Rules.Timing;

/// <summary>What an effect that lasts "for this ..." can name.</summary>
/// <remarks>
/// rr:lasting-effects: "until the end of this attack"; rr:thwart.2.1: "a single thwart";
/// rr:activation: an attack or a scheme by an enemy. An enemy's attack is both an attack and
/// an activation.
/// </remarks>
public enum ActivityKind
{
    /// <summary>A player's attack, or an enemy's attack activation.</summary>
    Attack,

    /// <summary>A player's thwart.</summary>
    Thwart,

    /// <summary>An enemy's attack or scheme activation.</summary>
    Activation,
}
