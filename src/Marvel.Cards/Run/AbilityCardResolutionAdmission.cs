using static Marvel.Cards.Run.AbilityCardStateAdmission;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityResolutionAdmission;
using static Marvel.Cards.Run.AbilityInitiation;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
namespace Marvel.Cards.Run;

/// <summary>Assesses completion of card movement and readiness instructions.</summary>
internal static class AbilityCardResolutionAdmission
{
    internal static AdmissionResolution? ResolutionOf(
        AbilityEffect node, AbilityAdmissionScope cast) => node.OperationName() switch
        {
            _ when AbilityTakenCardResolution.AtRandom(node, cast) is { } random => random,
            // How completely any other hidden cards are taken is not implemented; it raises below.
            _ when AbilityTakenCards.Takes(node) => null,
            "moveActiveCounter" => AbilityActiveCounterExecution.CanMove(node, cast)
                ? AdmissionResolution.Full : AdmissionResolution.None,
            // An ally enters or it does not (rr:play-put-into-play); an entry the encounter
            // procedure schedules has no decided answer and raises below.
            "putIntoPlay" => AbilityAllyEntry.Resolution((AbilityEffect.PutIntoPlay)node, cast),
            "moveCard" => AbilityCardMovementAdmission.Resolution((AbilityEffect.MoveCard)node, cast),
            "exhaust" => ResolutionOfCards(
                Every(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast), card => card.Ready),
            "ready" => ResolutionOfCards(
                Every(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast), card => !card.Ready
                    && AbilityProgramQueries.CanReady(cast.World, cast.Context.Program, card)),
            "declareDefender" => Find(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast) is { } declared
                && Attack.CanDeclareByAbility(
                    cast.World, cast.World.Facts, declared,
                    ReplaceableDefenseDefender(cast))
                    ? AdmissionResolution.Full
                    : AdmissionResolution.None,
            "discard" => EffectOf<AbilityEffect.CardAction>(node, cast).Selection is var discardTarget
                && Find(discardTarget, cast) is { } discarded
                && CanRemoveByEffect(discardTarget, cast, discarded)
                    ? AdmissionResolution.Full
                    : AdmissionResolution.None,
            _ => null,
        };

}
