using System.Collections.Immutable;
using Marvel.Rules.Play;

namespace Marvel.Cards.Dsl;

/// <summary>One ability whose executable syntax has been lowered completely.</summary>
public sealed record CompiledCardAbility(
    string Card, string Name, AbilityTrigger Trigger, AbilityEffect Effect,
    ImmutableArray<AbilityEffect> Cost, AbilityCondition? When, long? Limit, bool AnyPlayer,
    ImmutableArray<string> Labels, string PrintedResources, AbilityMaximum? Maximum,
    AbilityEffectAddress Address)
{
    /// <summary>Every resource spent toward the adjusted printed price must have this type.</summary>
    public char? PrintedCostResource { get; init; }

    /// <summary>The period of the per-instance use limit.</summary>
    public AbilityLimitPeriod LimitPeriod { get; init; }

    /// <summary>The rows of this face that share this per-instance limit, by the name they were all written with, or null for this ability alone.</summary>
    public string? LimitGroup { get; init; }

    /// <summary>Printed limitation on the cost that consumes this ability's resources.</summary>
    public Marvel.Rules.Prompts.ResourceRestriction ResourceRestriction { get; init; }
}
