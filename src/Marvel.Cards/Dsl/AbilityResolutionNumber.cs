using System.Collections.Immutable;

namespace Marvel.Cards.Dsl;

/// <summary>Resolution-owned numeric bindings with fixed authored arguments.</summary>
public enum AbilityResolutionNumber
{
    /// <summary>The paid or selected amount for a basic power.</summary>
    PowerAmount,
    /// <summary>Completed attacks against the current player in the scheduled activation batch.</summary>
    ActivationAttacksAgainstYou,
    /// <summary>Damage dealt by the enemy attack completed in this occurrence.</summary>
    CompletedAttackDamageDealt,
    /// <summary>Actual damage taken by the resolving identity from this occurrence's enemy attack.</summary>
    ReceivedAttackDamage,
    /// <summary>Settled excess for the bound attack-end recipient.</summary>
    AttackExcessDamage,
    /// <summary>Resources generated beyond the exact source card's entry cost.</summary>
    EntryResourceExcess,
    /// <summary>Energy resources, including overpaid wild resources, generated beyond the source card's entry cost.</summary>
    EntryEnergyExcess,
    /// <summary>The damage the interrupted damage window's recipient would take after pending prevention.</summary>
    IncomingDamage,
    /// <summary>The damage the triggering attack dealt its bound recipient, whether or not it was taken.</summary>
    AttackDamageDealt,
    /// <summary>The matching power of the ally a basic-power interrupt exhausted as its cost, as captured at payment.</summary>
    ExhaustedAllyPower,
}
