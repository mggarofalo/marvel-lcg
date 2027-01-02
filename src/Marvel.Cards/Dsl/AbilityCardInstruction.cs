using System.Collections.Immutable;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>Instructions parameterized by one card relation.</summary>
public enum AbilityCardInstruction
{
    /// <summary>Exhaust every selected card.</summary>
    Exhaust,
    /// <summary>Ready every eligible selected card.</summary>
    Ready,
    /// <summary>Discard the selected card.</summary>
    Discard,
    /// <summary>Discard every selected card from play.</summary>
    DiscardEach,
    /// <summary>Reveal the selected encounter card.</summary>
    Reveal,
    /// <summary>Give the selected enemy an additional boost card.</summary>
    GiveAdditionalBoost,
    /// <summary>Give the selected enemy an additional boost card for the activation in progress, if it is the one activating.</summary>
    GiveBoostForActivation,
    /// <summary>Place prevented damage on the selected card.</summary>
    SoakDamage,
    /// <summary>Replace imminent threat with damage to the selected card.</summary>
    ReplaceThreatWithDamage,
    /// <summary>Resolve the Specials on the selected cards.</summary>
    ResolveSpecials,
    /// <summary>Prohibit threat removal from the selected scheme.</summary>
    PreventThreatRemoval,
    /// <summary>Prohibit removal from the selected scheme by thwarting.</summary>
    PreventThwarting,
    /// <summary>Prohibit readying the selected card.</summary>
    PreventReady,
    /// <summary>Declare the selected character as defender.</summary>
    DeclareDefender,
    /// <summary>Move the active villain counter to a different living villain.</summary>
    MoveActiveCounter,
}
