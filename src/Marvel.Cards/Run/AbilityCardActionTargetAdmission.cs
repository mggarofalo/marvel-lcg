using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityTargetAdmission;

namespace Marvel.Cards.Run;

// Leaf card-action target checks are independent of composite choice traversal.
internal static class AbilityCardActionTargetAdmission
{
    internal static TargetLegality Of(
        AbilityEffect node, AbilityAdmissionScope cast) =>
        node.OperationName() switch
        {
            _ when AbilityTakenCards.Takes(node) => AbilityTakenCardsAdmission.Legality(node, cast),
            "moveActiveCounter" => AbilityActiveCounterExecution.CanMove(node, cast)
                ? TargetLegality.Valid : TargetLegality.Invalid,
            "moveCard" => AbilityCardMovementAdmission.Target((AbilityEffect.MoveCard)node, cast),
            "reveal" => CardsLegality(
                Every(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast)),
            "exhaust" or "ready" => Readiness(node, cast),
            "giveStatus" => CardsLegality(StatusTargets(node, cast)),
            "declareDefender" => DeclaredDefenderLegality(node, cast),
            // rr:in-play-and-out-of-play.4: the host is a card in play. rr:attach-to: an attached
            // card is "placed beneath and slightly overlapped by" its host, which is another card.
            "attachTo" => Find(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast) is { } host
                && DeckTypes.IsInPlay(host.Area.Type) && host.ObjectId != cast.Source.ObjectId
                    ? TargetLegality.Valid : TargetLegality.Invalid,
            "grantUntil" => Find(GrantSelectionOf(node, cast), cast) is null
                ? TargetLegality.Invalid : TargetLegality.Valid,
            "discard" => EffectOf<AbilityEffect.CardAction>(node, cast).Selection is var discardTarget
                && Find(discardTarget, cast) is { } discarded
                && CanRemoveByEffect(discardTarget, cast, discarded)
                    ? TargetLegality.Valid : TargetLegality.Invalid,
            _ => throw new InvalidOperationException("Unknown card-action target operation"),
        };

    private static TargetLegality DeclaredDefenderLegality(
        AbilityEffect node, AbilityAdmissionScope cast) =>
        Find(EffectOf<AbilityEffect.CardAction>(node, cast).Selection, cast) is { } declared
            && Attack.CanDeclareByAbility(cast.World, cast.World.Facts, declared,
                ReplaceableDefenseDefender(cast))
                ? TargetLegality.Valid : TargetLegality.Invalid;

    internal static TargetLegality CardsLegality(IEnumerable<Card> candidates) =>
        candidates.Any() ? TargetLegality.Valid : TargetLegality.Invalid;

    private static TargetLegality Readiness(AbilityEffect node, AbilityAdmissionScope cast) =>
        CardsLegality(Every(((AbilityEffect.CardAction)node).Selection, cast).Where(card =>
            node.OperationName() == "exhaust" ? card.Ready
                : !card.Ready && AbilityProgramQueries.CanReady(cast.World, cast.Context.Program, card)));

}
