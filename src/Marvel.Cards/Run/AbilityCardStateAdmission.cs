using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityChoiceAnalysis;
using static Marvel.Cards.Run.AbilityPowerProjection;
using static Marvel.Cards.Run.AbilityPowerTrace;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityProjection;
using static Marvel.Cards.Run.AbilityRepeatedEffectAnalysis;
using static Marvel.Cards.Run.AbilityResolutionAdmission;
using static Marvel.Cards.Run.AbilityInitiation;
using static Marvel.Cards.Run.AbilityEffectStructure;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

using static Marvel.Cards.Run.AbilityAdmissionResolutionPreflight;
namespace Marvel.Cards.Run;

internal static class AbilityCardStateAdmission
{
    internal static AdmissionResolution? StatusResolutionOf(
        AbilityEffect node, AbilityAdmissionScope cast) => node.OperationName() switch
        {
            "replaceStatus" => AbilityStatusReplacement.CanReplace((AbilityEffect.ReplaceStatus)node, cast)
                ? AdmissionResolution.Full : AdmissionResolution.None,
            "removeStatuses" => AbilityStatusRemoval.Candidates((AbilityEffect.RemoveStatuses)node, cast).Count > 0
                ? AdmissionResolution.Full : AdmissionResolution.None,
            _ => null,
        };

    internal static bool? CardStatePartialResolution(
        AbilityEffect node, AbilityAdmissionScope cast) => node.OperationName() switch
        {
            _ when AbilityTakenCards.Takes(node) => AbilityTakenCardsAdmission.HasCards(node, cast),
            "replaceStatus" => AbilityStatusReplacement.CanReplace((AbilityEffect.ReplaceStatus)node, cast),
            "removeStatuses" => AbilityStatusRemoval.Candidates((AbilityEffect.RemoveStatuses)node, cast).Count > 0,
            "moveActiveCounter" => AbilityActiveCounterExecution.CanMove(node, cast),
            "moveCard" => AbilityCardMovementAdmission.HasEffect((AbilityEffect.MoveCard)node, cast),
            "exhaust" => Find(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast)?.Ready == true,
            "discardEach" => Every(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast)
                .Any(card => DeckTypes.IsInPlay(card.Area.Type)
                    && CanRemoveByEffect(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast, card)),
            "ready" => Every(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast).Any(card =>
                !card.Ready && AbilityProgramQueries.CanReady(cast.World, cast.Context.Program, card)),
            "moveCounters" => AbilityCounterTargetAdmission.CanMove(EffectOf<AbilityCounterEffect.MoveCounters>(node, cast), cast),
            // Equivalent mutant: see AbilityCounterTargetAdmission.CanPlace.
            "placeCounters" => AbilityCounterTargetAdmission.CanPlace(EffectOf<AbilityCounterEffect.PlaceCounters>(node, cast), cast),
            // rr:otherwise.1.2: removing at least one of the counters resolves the effect in part.
            "removeCounters" => CounterRemovalOf(node, cast) is var removal
                && Find(removal.Card, cast) is { } counterCard
                && AbilityCounterTargetAdmission.HoldsAny(counterCard, removal.Counter),
            "advanceMainScheme" => CanAdvanceMainScheme(cast),
            "discardTop" => Amount(EffectOf<AbilityEffect.DiscardTop>(node, cast).Count, cast) > 0
                && DiscardTopHasCards((AbilityEffect.DiscardTop)node, cast),
            // The damage is read from the board asked about, as AbilityEffectResolution reads it.
            "heal" => Find(EffectOf<AbilityEffect.Heal>(node, cast).Card, cast) is { } healed
                && cast.Context.Query.Quantities(healed).Damage > 0
                && Amount(EffectOf<AbilityEffect.Heal>(node, cast).Amount, cast) > 0,
            "setHitPoints" => AbilityHitPointAssignment.Outcome(node, cast) != AdmissionResolution.None,
            _ => null,
        };

}
