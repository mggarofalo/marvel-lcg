using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

/// <summary>The cards an occurrence's participants name while an ability that answers it resolves.</summary>
/// <remarks>
/// rr:triggering-condition: an ability answers an occurrence, and its subject, actor and target
/// are that occurrence's. Each is named while it is still the copy the occurrence was about
/// (rr:leaves-play.1).
/// </remarks>
internal static class AbilityTriggerParticipants
{
    // rr:triggering-condition: the subject is the card the occurrence was about, while it is still
    // that copy. One captured in play names nothing once it has left play (rr:leaves-play.1: "a
    // new copy of the card"); one that was never in play, a revealed treachery or a played event,
    // is named where it lies.
    internal static Card? Subject(AbilityQueryContext cast)
    {
        if (cast.Occurrence.Subject < 0) return null;
        var subject = cast.World.Cards[cast.Occurrence.Subject];
        if (cast.Occurrence.SubjectFacts is not { } facts) return subject;
        if (facts.Incarnation is { } incarnation && subject.Incarnation != incarnation || LeftPlay(facts, subject))
        {
            // rr:villain-defeat.3.1 makes a villain's stages one character, and the subject keeps
            // no record of the stage that succeeded it as an attack's actor does.
            if (facts.IsVillain && cast.World.Cards.Any(card => DeckTypes.IsInPlay(card.Area.Type)
                    && CardKinds.IsVillain(EffectiveCards.Kind(card, cast.World.Facts))))
                throw new RulesNotImplementedException(
                    $"'{cast.Source.FaceId}' names the triggering villain after that stage left play while a villain is in play");
            return null;
        }
        return subject;
    }

    internal static Card? Actor(AbilityQueryContext cast)
    {
        if (cast.Occurrence.Actor < 0) return null;
        var actor = cast.World.Cards[cast.Occurrence.Actor];
        // rr:villain-defeat.3.1: a configured same-title successor is the same character.
        if (cast.Occurrence.ActorFacts is { IsVillain: true } villain && !DeckTypes.IsInPlay(actor.Area.Type))
            return AbilityCardQueries.VillainSuccessor(cast.World, cast.Occurrence, actor, villain);
        // rr:leaves-play.1: a departed card is "a new copy of the card".
        // Retained facts still identify what happened; effects cannot follow a new copy.
        return cast.Occurrence.ActorFacts?.Incarnation is { } incarnation
            && actor.Incarnation != incarnation || LeftPlay(cast.Occurrence.ActorFacts, actor) ? null : actor;
    }

    // A participant captured in play, or found gone when its attack's occurrence was made, that
    // now lies outside play. A card's incarnation rises only when it enters play, so the copy a
    // defeat leaves in a discard pile still carries the participant's.
    private static bool LeftPlay(OccurrenceCard? participant, Card card) =>
        participant is { InPlay: true } or { Departed: true } && !DeckTypes.IsInPlay(card.Area.Type);

    internal static Card? Target(AbilityQueryContext cast)
    {
        int id = cast.TriggeringAttack?.Card ?? cast.Occurrence.Target;
        if (id < 0) return null;
        var target = cast.World.Cards[id];
        // rr:leaves-play.1: the card a defeated target left in a discard pile is "a new copy".
        return cast.TriggeringAttack is { } attack && attack.Incarnation != target.Incarnation
            || LeftPlay(cast.TriggeringAttack is null ? cast.Occurrence.TargetFacts : null, target)
            ? null : target;
    }
}
