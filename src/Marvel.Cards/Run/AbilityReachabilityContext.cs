using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

// Assumptions for one speculative path, not state produced by resolving it.
// A child probe receives a new snapshot; there is no mode to restore afterward.
internal sealed record AbilityReachabilityContext
{
    internal bool CheckingInitiation { get; init; }
    internal bool FilteringContinuationOption { get; init; }
    internal bool PaymentMayMutate { get; init; }
    // The ability's cost is still to be paid: the question is asked when the ability is offered
    // or initiated (rr:initiating-abilities.step.2), never while its effect resolves.
    internal bool PaymentPending { get; init; }
    internal bool PaymentReceiptKnown { get; init; }
    internal ImmutableArray<AbilityEffect> PaymentCost { get; init; } = [];
    internal ImmutableList<AbilityEffect> PriorSteps { get; init; } = [];
    internal bool PriorStepMayMutate { get; init; }
    internal ulong PriorFormsMayChange { get; init; }
    internal bool PriorBindingMayChange { get; init; }
    internal ImmutableList<Card> PriorBindingCandidates { get; init; } = [];
    internal bool PriorBindingMayBeEmpty { get; init; }
}
