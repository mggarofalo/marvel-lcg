using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Rules.Prompts;
using Marvel.Rules.Play;

namespace Marvel.Cards.Run;

/// <summary>One player's part of an each-player effect.</summary>
/// <param name="Player">The player this part resolves for.</param>
/// <param name="Remaining">The players whose parts follow, in resolution order.</param>
/// <param name="Start">What the ability held when the loop began; a later part starts from it.</param>
internal sealed record EachPlayerFrame(
    int Player, ImmutableArray<int> Remaining, AbilityContinuationState? Start) : AbilityStructuralFrame;
