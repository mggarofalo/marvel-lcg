namespace Marvel.Cards.Run;

/// <summary>Settles committed procedure receipts before structural execution continues.</summary>
internal static class AbilityResumedEffectCompletion
{
    internal static void Apply(AbilityResolutionState cast, ContinueAfterResumedNode completed)
    {
        RestoreOutcome(cast, completed.State);
        ForgetKeptCards(cast, completed.State);
        cast.PendingThreatMove = null;
        cast.PendingCompletion = null;
        cast.PendingDiscards = [];
        cast.PendingDamageCompletion = null;
        if (cast.CompletedOutcome is AbilityStructuralOutcome.Full or AbilityStructuralOutcome.Partial
            || completed.EffectApplied && completed.State.Completion is null
                && completed.State.DamageCompletion is null && completed.State.ThreatMove is null)
            cast.ResolveEffect();
    }

    // rr:replacement-effect.1: a replaced effect "is treated as if it did not
    // occur". A card an interrupt kept in play was not discarded, so it is not
    // among the cards this ability discarded.
    private static void ForgetKeptCards(AbilityResolutionState cast, AbilityContinuationState state)
    {
        if (state.Completion is not { } receipt) return;
        for (int part = 0; part < state.Discards.Length; part++)
            if (receipt.AppliedAt(part) == 0) cast.Discarded.Remove(state.Discards[part]);
    }

    private static void RestoreOutcome(AbilityResolutionState cast, AbilityContinuationState state)
    {
        if (state.DamageCompletion is { } damageReceipt)
        {
            cast.DamageDefeats = damageReceipt.Defeats;
            damageReceipt.RecordExcessDealt(cast.Results);
        }
        cast.CompletedOutcome = state.DamageCompletion is { } damage ? damage.Complete()
            : state.Completion is { } receipt
            ? AbilityCompletion.Amount(receipt.Applied, receipt.Requested)
            : state.CompletedOutcome ?? cast.CompletedOutcome;
        if (state.ThreatMove is { } move)
        {
            cast.Results["threatMoved"] = move.Placed;
            cast.Results["threatRemovedByMove"] = move.Removed;
            cast.Results["destinationForcedResponseTriggered"] = move.DestinationForcedResponseTriggered ? 1 : 0;
            cast.CompletedOutcome = AbilityResolutionThreatMovement.Complete(move, state.ThreatMoveRequested);
        }
    }
}
