namespace Marvel.Cards.Dsl;

/// <summary>One fact a measure reads from finished enemy activations.</summary>
public enum AbilityActivationFact
{
    /// <summary>
    /// Activations made. rr:stun-stunned.7 and rr:confuse-confused.7: one replaced by a status
    /// card was not made.
    /// </summary>
    Made,
    /// <summary>Damage the attack dealt (rr:attack-enemy-activation.step.5); a boost ability's damage is not the attack's.</summary>
    Damage,
    /// <summary>Threat the scheme placed (rr:scheme-enemy-activation.step.3).</summary>
    Threat,
    /// <summary>Characters the attack's own damage defeated (rr:attack-enemy-activation.7).</summary>
    Defeats,
    /// <summary>Attacks that ended with no declared defender (rr:attack-enemy-activation.4).</summary>
    Undefended,
}
