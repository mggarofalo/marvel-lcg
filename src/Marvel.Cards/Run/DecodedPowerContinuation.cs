using System.Collections.Immutable;
using System.Globalization;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using static Marvel.Cards.Run.AbilityEffectStructure;

namespace Marvel.Cards.Run;
internal sealed record DecodedPowerContinuation(
    CompiledCardAbility Ability, AbilityEffect Body,
    ImmutableArray<AbilityStructuralFrame> Frames, int Ordinal)
{
    /// <summary>What the decoded attack gains from its start.</summary>
    internal ImmutableArray<AbilityEffect> Grants { get; init; } = [];
}
