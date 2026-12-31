using System.Collections.Immutable;
using Marvel.Rules.Play;

namespace Marvel.Cards.Dsl;

/// <summary>One ability whose executable syntax has been lowered completely.</summary>
public sealed record CompiledCardAbility(
    string Card, string Name, AbilityTrigger Trigger, AbilityEffect Effect,
    AbilityCost? Cost, AbilityCondition? When, long? Limit, bool AnyPlayer,
    ImmutableArray<string> Labels, string PrintedResources, AbilityMaximum? Maximum,
    AbilityEffectAddress Address)
{
    /// <summary>The effect record of each part of <see cref="Cost"/>, in the order written; null for a part whose word only a cost uses.</summary>
    /// <remarks>
    /// The text before the arrow is written with effect words (rr:cost-arrow-icon), so each part
    /// has the record the same words lower to after the arrow.
    /// </remarks>
    public ImmutableArray<AbilityEffect?> CostParts { get; init; } = [];

    /// <summary>Every resource spent toward the adjusted printed price must have this type.</summary>
    public char? PrintedCostResource { get; init; }

    /// <summary>The period of the per-instance use limit.</summary>
    public AbilityLimitPeriod LimitPeriod { get; init; }

    /// <summary>The face-local group sharing this per-instance limit, or null for this ability alone.</summary>
    public string? LimitGroup { get; init; }

    /// <summary>Printed limitation on the cost that consumes this ability's resources.</summary>
    public Marvel.Rules.Prompts.ResourceRestriction ResourceRestriction { get; init; }
}
