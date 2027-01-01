using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using static Marvel.Cards.Run.AbilityAdmission;

namespace Marvel.Cards.Run;

/// <summary>Recognizes a receipt that a cost or earlier effect of the ability has not produced yet.</summary>
/// <remarks>
/// Admission reads the board before anything resolves, so a measure of a receipt is zero there. An
/// amount that reads one may still be positive when an earlier step or the cost adds cards to it.
/// </remarks>
internal static class AbilityFutureReceiptAdmission
{
    internal static bool MayHavePositiveAmount(AbilityNumber number, AbilityAdmissionScope scope) =>
        AbilityInitiationPrimitives.Amount(number, scope) > 0 || HasPendingAmount(number, scope);

    /// <summary>Whether an earlier step or cost of this ability discards cards a later choice reads.</summary>
    internal static bool MayHaveDiscarded(AbilityAdmissionScope scope) => MayProduce(AbilityReceipt.Discarded, scope);

    private static bool HasPendingAmount(AbilityNumber number, AbilityAdmissionScope scope) =>
        !HasFixedZeroBound(number)
        && (Reads(number, AbilityReceipt.Discarded) && MayProduce(AbilityReceipt.Discarded, scope)
            || Reads(number, AbilityReceipt.Exhausted) && MayProduce(AbilityReceipt.Exhausted, scope)
            || ReadsRemoved(number) && scope.Reachability.PriorSteps.Any(effect => Removes(effect, scope)));

    // The counters a cost removes are already in the results admission reads
    // (AbilityTallies.Projected), so only an earlier step's removal is pending here.
    private static bool Removes(AbilityEffect effect, AbilityAdmissionScope scope) => effect switch
    {
        AbilityEffect.Sequence sequence => sequence.Effects.Any(item => Removes(item, scope)),
        AbilityCounterEffect.RemoveCounters removal =>
            AbilityCounterTargetAdmission.Of(removal, scope) == AbilityTargetAdmission.TargetLegality.Valid,
        _ => false,
    };

    private static bool ReadsRemoved(AbilityNumber number) => number switch
    {
        AbilityNumber.Tallied { Of: AbilityTally.Removed } => true,
        AbilityNumber.Sum sum => sum.Operands.Any(ReadsRemoved),
        AbilityNumber.Product product => product.Operands.Any(ReadsRemoved),
        AbilityNumber.Minimum minimum => minimum.Operands.Any(ReadsRemoved),
        AbilityNumber.FloorDivide division => division.Operands.Any(ReadsRemoved),
        AbilityNumber.Conditional conditional => ReadsRemoved(conditional.Then) || ReadsRemoved(conditional.Else),
        _ => false,
    };

    private static bool MayProduce(AbilityReceipt receipt, AbilityAdmissionScope scope) =>
        scope.Reachability.PriorSteps.Any(effect => Produces(effect, receipt, scope))
        || scope.Reachability.PaymentMayMutate && Produces(scope.Reachability.PaymentCost, receipt);

    // An exhaustion cost's receipt is projected card by card (AbilityExhaustionReceiptAdmission),
    // so only a discard cost is pending here.
    private static bool Produces(ImmutableArray<AbilityEffect> cost, AbilityReceipt receipt) =>
        receipt == AbilityReceipt.Discarded && cost.Any(part => part is AbilityEffect.DiscardTop);

    private static bool HasFixedZeroBound(AbilityNumber number) => number switch
    {
        AbilityNumber.Minimum minimum => minimum.Operands.Any(operand => operand is AbilityNumber.Constant { Value: <= 0 }),
        AbilityNumber.Product product => product.Operands.Any(operand => operand is AbilityNumber.Constant { Value: 0 }),
        _ => false,
    };

    private static bool Produces(AbilityEffect effect, AbilityReceipt receipt, AbilityAdmissionScope scope) => receipt switch
    {
        AbilityReceipt.Discarded => Discards(effect, scope),
        AbilityReceipt.Exhausted => Exhausts(effect, scope),
        _ => throw new InvalidOperationException("Unknown compiled receipt"),
    };

    private static bool Discards(AbilityEffect effect, AbilityAdmissionScope scope) => effect switch
    {
        AbilityEffect.Sequence sequence => sequence.Effects.Any(item => Discards(item, scope)),
        AbilityEffect.DiscardTop discard => AbilityInitiationPrimitives.Amount(discard.Count, scope) > 0,
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Discard } when AbilityTakenCards.Taken(effect) is { } taken =>
            AbilityInitiationPrimitives.Amount(AbilityTakenCardsAdmission.Count(taken), scope) > 0,
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Discard or AbilityCardInstruction.DiscardEach } discard =>
            AbilityCardActionTargetAdmission.Of(discard, scope) == AbilityTargetAdmission.TargetLegality.Valid,
        AbilityEffect.DiscardHandWithResource or AbilityEffect.DiscardHandOfKind => true,
        AbilityEffect.DiscardHandCards discard => AbilityInitiationPrimitives.Amount(discard.Count, scope) > 0,
        AbilityEffect.InspectDiscardOrderEncounterTop => EncounterRouting.Deck(scope.World).Cards.Count > 0,
        _ => false,
    };

    private static bool Exhausts(AbilityEffect effect, AbilityAdmissionScope scope) => effect switch
    {
        AbilityEffect.Sequence sequence => sequence.Effects.Any(item => Exhausts(item, scope)),
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust } exhaust =>
            AbilityCardActionTargetAdmission.Of(exhaust, scope) == AbilityTargetAdmission.TargetLegality.Valid,
        AbilityEffect.ExhaustAnyNumber exhaust => AbilityAnyNumberExhaustion.Candidates(exhaust, scope.Context).Count > 0,
        _ => false,
    };

    private static bool Reads(AbilityNumber number, AbilityReceipt receipt) => number switch
    {
        AbilityNumber.Measure measure => measure.Recorded == receipt,
        AbilityNumber.Count { Cards: AbilityCardSelection.Receipt counted } => counted.Of == receipt,
        AbilityNumber.Sum sum => sum.Operands.Any(operand => Reads(operand, receipt)),
        AbilityNumber.Product product => product.Operands.Any(operand => Reads(operand, receipt)),
        AbilityNumber.Minimum minimum => minimum.Operands.Any(operand => Reads(operand, receipt)),
        AbilityNumber.FloorDivide division => division.Operands.Any(operand => Reads(operand, receipt)),
        _ => false,
    };
}
