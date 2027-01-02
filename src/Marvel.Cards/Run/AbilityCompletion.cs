using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;

namespace Marvel.Cards.Run;

/// <summary>Combines committed child results without predicting later execution.</summary>
internal static class AbilityCompletion
{
    internal static AbilityStructuralOutcome? Combine(
        AbilityStructuralOutcome? left, AbilityStructuralOutcome? right) =>
        left is null ? right : right is null ? left : left == right ? left : AbilityStructuralOutcome.Partial;

    internal static AbilityStructuralOutcome Amount(long applied, long requested) =>
        applied <= 0 || requested <= 0 ? AbilityStructuralOutcome.None
        : applied >= requested ? AbilityStructuralOutcome.Full : AbilityStructuralOutcome.Partial;

    private static AbilityStructuralOutcome Moved(IEnumerable<GameEvent> committed, string verb, long requested) =>
        Amount(committed.OfType<CardsMoved>().Where(item => item.Verb == verb).Sum(item => (long)item.Cards.Count), requested);

    /// <summary>Whether a move takes a selection outside play, whose request is not known until it is taken.</summary>
    internal static bool Searches(AbilityEffect effect) =>
        AbilityTakenCards.TakenByAnyAction(effect) is AbilityCardSelection.Filtered;

    internal static AbilityStructuralOutcome? Observe(
        AbilityEffect effect, IReadOnlyList<GameEvent> events, int start, long requested)
    {
        var committed = events.Skip(start);
        if (AbilityTakenCards.Takes(effect) || Searches(effect)) return null;
        return ObserveFieldChanges(effect.OperationName(), committed.OfType<FieldSet>(), requested)
            ?? ObserveCounterChanges(effect.OperationName(), committed.OfType<FieldSet>(), requested)
            ?? effect.OperationName() switch
        {
            "moveCard" when effect is AbilityEffect.MoveCard move =>
                Moved(committed, AbilityCardMoveExecution.Verb(move.To, move.Position), requested),
            "placeThreat" => AbilityStructuralOutcome.None,
            "giveStatus" => Amount(committed.OfType<CardAttached>().Count(item => item.Verb == "Give_Status"), requested),
            "draw" => Amount(committed.OfType<CardsMoved>().Where(item => item.Verb == "Draw")
                .Sum(item => (long)item.Cards.Count), requested),
            "replaceStatus" => committed.OfType<CardAttached>().Any(item => item.Verb == "Replace_Status")
                ? AbilityStructuralOutcome.Full : AbilityStructuralOutcome.None,
            "removeStatuses" => committed.OfType<CardsMoved>().Any(item => item.Verb == "Remove_Status")
                ? AbilityStructuralOutcome.Full : AbilityStructuralOutcome.None,
            "discard" => committed.OfType<CardsMoved>().Any(item => item.Verb == "Discard")
                ? AbilityStructuralOutcome.Full : AbilityStructuralOutcome.None,
            "changeForm" => committed.OfType<CardsFlipped>().Any(item => item.Verb == "Change_Form")
                ? AbilityStructuralOutcome.Full : AbilityStructuralOutcome.None,
            _ => null,
        };
    }

    private static AbilityStructuralOutcome? ObserveFieldChanges(
        string operation, IEnumerable<FieldSet> fields, long requested) => operation switch
    {
        "moveActiveCounter" => Amount(fields.Count(item =>
            item.Field == "active_villain" && item.From == 0 && item.To == 1), requested),
        "exhaust" => Amount(fields.Count(item =>
            item.Field == "is_exhaust" && item.From == 0 && item.To == 1), requested),
        "ready" => Amount(fields.Count(item =>
            item.Field == "is_exhaust" && item.From == 1 && item.To == 0), requested),
        _ => null,
    };

    private static AbilityStructuralOutcome? ObserveCounterChanges(
        string operation, IEnumerable<FieldSet> fields, long requested) => operation switch
    {
        // A placement puts every counter it names or none; a removal or a move takes what the
        // card holds (rr:and.1: "Resolve as much of each effect as possible").
        "placeCounters" => fields.Any(item => item.Verb == "Place_Counters")
            ? AbilityStructuralOutcome.Full : AbilityStructuralOutcome.None,
        "removeCounters" => Amount(fields.Where(item => item.Verb == "Remove_Counter").Sum(item => (item.From ?? 0) - (item.To ?? 0)), requested),
        "moveCounters" => Amount(fields.Where(item => item.Verb == "Move_Counters").Sum(item => (item.To ?? 0) - (item.From ?? 0)), requested),
        _ => null,
    };

    internal static long Requested(AbilityResolutionExecution execution, AbilityEffect effect,
        AbilityResolutionState cast) => effect switch
    {
        _ when AbilityTakenCards.Takes(effect) || Searches(effect) => 0,
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.MoveActiveCounter } => 1,
        AbilityCounterEffect.RemoveCounters removal => execution.Amount(removal.Count, cast),
        AbilityCounterEffect.MoveCounters move => move.Count,
        AbilityEffect.MoveCard { Cards: AbilityCardSelection.AtRandom random } => execution.Amount(random.Count, cast)
            * (random.Players is AbilityPlayerSelection.AllPlayers ? EachPlayerEffects.Players(cast.World, cast.Source).Count : 1),
        AbilityEffect.MoveCard { Each: true } move => execution.Every(move.Cards, cast).Count,
        AbilityEffect.MoveCard => 1,
        AbilityEffect.Draw draw => draw.Count * (long)(draw.Players is AbilityPlayerSelection.AllPlayers ? EachPlayerEffects.Players(cast.World, cast.Source).Count : 1),
        AbilityEffect.GiveStatus status => execution.Every(status.Cards, cast).Count,
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust } action =>
            execution.Every(action.Selection, cast).Count(card => card.Ready),
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Ready } action =>
            execution.Every(action.Selection, cast).Count(card => !card.Ready
                && execution.readinessAbilities.CanReady(cast.World, card, cast.Source)),
        _ => 0,
    };
}

