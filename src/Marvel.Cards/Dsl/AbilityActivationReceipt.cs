namespace Marvel.Cards.Dsl;

/// <summary>Which finished enemy activations a measure reads.</summary>
/// <remarks>
/// rr:activation.7: "An effect that initiates an enemy activation is considered resolved after
/// that activation has fully resolved", so what an activation did is a fact by the time the next
/// part of the ability reads it. Keeping two receipts, one for the activations an ability made
/// and one for the activation it waited for, is ours.
/// </remarks>
public enum AbilityActivationReceipt
{
    /// <summary>Every activation this ability's <c>activate</c> effects have made so far.</summary>
    Activated,
    /// <summary>The one finished activation this ability resolves after.</summary>
    Activation,
}
