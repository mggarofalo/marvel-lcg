using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityEffectAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityResolutionAdmission;
using static Marvel.Cards.Run.AbilitySelectionPhrase;
using static Marvel.Cards.Run.AbilityTargetAdmission;

namespace Marvel.Cards.Run;

/// <summary>What the <c>flip</c> record answers: which cards it can flip, how completely it resolves, and its run.</summary>
/// <remarks>
/// rr:flip: "turn that card upside down so that the face that was faceup is now facedown."
/// <see cref="CardFlip"/> owns what a flip is and what the card keeps, and
/// <see cref="CardFlipOperation"/> its timing; this owner only chooses the cards. An effect on
/// several cards is measured across the cards it can affect (rr:target.4.1).
/// </remarks>
internal static class AbilityFlips
{
    /// <summary>The cards among those selected that the effect can flip.</summary>
    internal static IReadOnlyList<Card> Targets(AbilityEffect.Flip flip, IEnumerable<Card> selected, World world) =>
        [.. selected.Where(card => TurnOf(flip, card, world) is { } turn && CardFlipOperation.CanFlip(world, card, turn))];

    // What the effect asks of one card: the way it is told to lie, or turned over.
    private static CardTurn? TurnOf(AbilityEffect.Flip flip, Card card, World world)
    {
        if (!DeckTypes.IsInPlay(card.Area.Type)) return null;
        // A facedown card given a temporary identity is that identity while it lies facedown.
        if (EffectiveCards.HasProfile(card))
            throw new RulesNotImplementedException(
                $"flipping card {card.ObjectId}, which has a temporary identity, is not implemented");
        var turn = flip.FaceUp is { } faceUp ? new CardTurn.Facing(faceUp) : Over(card);
        // Printed text turns a player's upgrades facedown where they lie (21001b). What a
        // facedown character, scheme or encounter card in play is, no rule says.
        if (turn is CardTurn.Facing { FaceUp: false } && CardFlip.Changes(card, turn)
            && EffectiveCards.Kind(card, world.Facts) is not (CardKind.Upgrade or CardKind.Support))
            throw new RulesNotImplementedException(
                $"turning '{card.FaceId}' facedown in play is not implemented for a card that is not an upgrade or a support");
        return turn;
    }

    // rr:flip.1: a card of three or more sides flips "any time the faceup side of the card
    // changes"; which side it arrives at is not said.
    private static CardTurn? Over(Card card) => card.Faces.Count > 2
        ? throw new RulesNotImplementedException(
            $"flipping '{card.FaceId}', which has {card.Faces.Count} sides, needs a named side and that is not implemented")
        : CardFlip.Over(card);

    /// <summary>rr:target.3: a card that cannot be flipped is not a valid target.</summary>
    internal static TargetLegality Target(AbilityEffect node, AbilityAdmissionScope cast, bool bindingMayChange) =>
        ValidWhen(Targets((AbilityEffect.Flip)node, Every(((AbilityEffect.Flip)node).Cards, cast), cast.World).Count > 0);

    /// <summary>In full when every selected card flips, in part when some do, not at all when none does.</summary>
    internal static AdmissionResolution Resolution(AbilityEffect node, AbilityAdmissionScope cast)
    {
        var flip = (AbilityEffect.Flip)node;
        var selected = Every(flip.Cards, cast);
        return ResolutionOfAmount(Targets(flip, selected, cast.World).Count, selected.Count);
    }

    /// <summary>A flip that changes a card's type discards what the card holds (rr:flip.2.2), into any discard pile.</summary>
    internal static bool Writes(AbilityEffect node, AbilityAreaMutationQuery query) => AbilityAreaWrites.Anything(node, query);

    /// <summary>Schedules the flip of each card the effect can flip, in the order selected.</summary>
    internal static AbilityImmediateResult Run(AbilityEffect.Flip flip, AbilityImmediateContext context)
    {
        var world = context.Admission.World;
        var targets = Targets(flip, context.Admission.Selectors().Every(flip.Cards), world);
        if (targets.Count == 0) return new(true, false) { Deferred = true };
        var completion = new EffectCompletion(1, targets.Count);
        for (int part = 0; part < targets.Count; part++)
            CardFlipOperation.Schedule(world, targets[part], TurnOf(flip, targets[part], world)!, context.Trigger, part, completion);
        return new(true, false) { Deferred = true, ProcedureScheduled = true, Completion = completion };
    }

    internal static string Phrase(AbilityEffect.Flip flip) => flip.FaceUp switch
    {
        null => $"flip {Of(flip.Cards)}",
        true => $"flip {Of(flip.Cards)} faceup",
        false => $"flip {Of(flip.Cards)} facedown",
    };

    /// <summary>Refuses an ability in which an effect could resolve after a flip.</summary>
    /// <remarks>
    /// A flip changes the kind, title, traits and abilities of the card, and the forms of its
    /// player. No projection follows that yet, so a later step would be judged on a board that is
    /// no longer the board. A flip is admitted where nothing can follow it; that limit is ours.
    /// </remarks>
    internal static void RequireLast(AbilityEffect effect)
    {
        if (!IsLast(effect))
            throw new RulesNotImplementedException(
                "projecting the board a flip leaves for a later effect of the same ability is not implemented");
    }

    private static bool IsLast(AbilityEffect effect) => effect switch
    {
        AbilityEffect.Flip => true,
        AbilityEffect.Sequence sequence => sequence.Effects.IsEmpty
            || (sequence.Effects[..^1].All(step => !Flips(step)) && IsLast(sequence.Effects[^1])),
        AbilityEffect.Conditional conditional =>
            (conditional.Then is null || IsLast(conditional.Then)) && (conditional.Else is null || IsLast(conditional.Else)),
        AbilityEffect.Dependent dependent => !Flips(dependent.Effect) && IsLast(dependent.Continuation),
        AbilityEffect.Choose choice => choice.Options.All(IsLast),
        AbilityEffect.ChooseCard choice => IsLast(choice.Effect),
        // A repeat, a group resolved in any order and every other frame can resolve a step after the flip.
        _ => !Flips(effect),
    };

    private static bool Flips(AbilityEffect effect) =>
        effect is AbilityEffect.Flip || AbilityEffectStructure.AllEffectChildren(effect).Any(Flips);
}
