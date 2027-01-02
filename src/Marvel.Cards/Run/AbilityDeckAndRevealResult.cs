using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

internal sealed record AbilityDeckAndRevealResult(
    bool IsHandled, bool ResolveEffect, AbilityRevealRequest? Reveal,
    ImmutableDictionary<string, long> Values)
{
    internal EncounterEntryRequest? Entry { get; init; }
    /// <summary>Discards from play whose observed would-be-discarded windows the resolver must schedule.</summary>
    internal ImmutableArray<PendingDiscard>? Discards { get; init; }
    /// <summary>Whether the instruction moved nothing and runs again once <see cref="Discards"/> have resolved.</summary>
    internal bool Repeats { get; init; }
    internal static AbilityDeckAndRevealResult Handled =>
        new(true, false, null, ImmutableDictionary<string, long>.Empty);
    internal static AbilityDeckAndRevealResult NotHandled =>
        new(false, false, null, ImmutableDictionary<string, long>.Empty);
}
