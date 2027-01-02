namespace Marvel.Cards.Dsl;

/// <summary>Which enemy activation an <c>activate</c> effect makes.</summary>
/// <remarks>
/// rr:activation: "There are two types of enemy activations: an attack activation and a scheme
/// activation." A row that names neither leaves the attacked player's form to decide, as
/// rr:activation.1 and rr:activation.2 decide it in the villain phase.
/// </remarks>
public enum AbilityActivationKind
{
    /// <summary>An attack, whatever the attacked player's form.</summary>
    Attack,
    /// <summary>A scheme, whatever that player's form.</summary>
    Scheme,
    /// <summary>An attack against a player in hero form, a scheme against one in alter-ego form.</summary>
    ByForm,
}
