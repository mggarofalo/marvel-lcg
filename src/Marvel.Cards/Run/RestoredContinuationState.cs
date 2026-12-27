using System.Collections.Immutable;
using System.Globalization;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using static Marvel.Cards.Run.AbilityEffectStructure;

namespace Marvel.Cards.Run;
internal sealed record RestoredContinuationState(
    AbilityReceipts Receipts, ImmutableDictionary<string, long> Results,
    int SourceIncarnation, AbilityContinuationCardBinding? Chosen, Card? Actor,
    ImmutableHashSet<int> CrisisIgnoringThwarts, CardInstanceState? SourceState)
{
    internal bool SourceWasPublicInPlay { get; init; }
    internal AbilityNamedCards Names { get; init; } = AbilityNamedCards.None;
}
