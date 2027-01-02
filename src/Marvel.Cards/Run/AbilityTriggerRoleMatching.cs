using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

/// <summary>Whether an occurrence's participants are the ones a trigger answers.</summary>
/// <remarks>
/// The one owner of <see cref="AbilityTriggerRole"/> semantics. A reference is resolved when the
/// window asks. A filter is tested against the facts the occurrence holds of the participant
/// (<see cref="AbilityTriggerRoleFilters"/>), and never selects from the board.
/// </remarks>
internal static class AbilityTriggerRoleMatching
{
    /// <summary>Whether a candidate's trigger answers the instance of the occurrence it was found for.</summary>
    internal static bool Matches(
        World world, AbilityWindowAdmission.Candidate candidate, Occurrence occurrence, int? restricted) =>
        Matches(world, candidate.Ability.Trigger, candidate.Card, occurrence, restricted, candidate);

    /// <summary>Whether one ability's trigger answers one occurrence.</summary>
    internal static bool Matches(
        World world, CompiledCardAbility ability, Card card, Occurrence occurrence, int? restricted) =>
        Matches(world, ability.Trigger, card, occurrence, restricted, null);

    // An instance that names its own defeat, actor (an identity credited with excess damage) or
    // attacked card uses it in place of the occurrence's.
    private static bool Matches(World world, AbilityTrigger trigger, Card card, Occurrence occurrence,
        int? restricted, AbilityWindowAdmission.Candidate? instance) =>
        MadeWith(trigger.Source, occurrence)
        // rr:replacement-effect.1: a replaced discard "is treated as if it did not occur",
        // so its occurrence answers nothing once the copy has left play.
        && CardDiscarding.Imminent(world, occurrence)
        && Subject(world, trigger.Subject, card, occurrence, restricted, instance?.TriggeringDefeat)
        && Role(world, trigger.Actor, card, instance?.TriggeringActor ?? occurrence.ActorFacts, restricted, occurrence)
        && Target(world, trigger, card, occurrence, restricted, instance?.TriggeringAttack)
        && Player(world, trigger.Player, card, occurrence, restricted);

    // rr:basic-power.1: an attack or thwart made with a basic power is the occurrence that
    // carries the use of one. No occurrence holds a card it was made with, and the loader
    // admits no other source on a trigger.
    private static bool MadeWith(ActivitySource? source, Occurrence occurrence) => source switch
    {
        null => true,
        ActivitySource.BasicPower => occurrence.Is(BasicPowerTiming.Initiated),
        _ => throw new RulesNotImplementedException("a trigger asks what card its attack or thwart was made with"),
    };

    private static bool Target(World world, AbilityTrigger trigger, Card card, Occurrence occurrence,
        int? restricted, Attacked? attack) =>
        ReadiedTriggerMatching.Applies(occurrence)
            ? ReadiedTriggerMatching.Target(world, trigger, card, occurrence, restricted)
            : Role(world, trigger.Target, card, attack?.Facts ?? occurrence.TargetFacts, restricted, occurrence);

    private static bool Subject(World world, AbilityTriggerRole? subject, Card card, Occurrence occurrence,
        int? restricted, Defeated? defeat) => subject switch
        {
            null => true,
            { IsThis: true } => occurrence.Is(ResourceSpentWindow.Condition)
                ? occurrence.SpentResourceCards.Any(spent => spent.Card == card.ObjectId
                    && spent.Incarnation == card.Incarnation)
                : IsSubject(world, card, occurrence, defeat),
            { IsAttachedTo: true } =>
                card.Area.Host >= 0 && IsSubject(world, world.Cards[card.Area.Host], occurrence, defeat),
            _ => Role(world, subject, card, SubjectFacts(world, card, occurrence, defeat), restricted, occurrence),
        };

    // The subject as its window captured it. An occurrence asked about before any window of its
    // own has opened is read as the board has it now, which is when its first capture would be.
    private static OccurrenceCard? SubjectFacts(World world, Card card, Occurrence occurrence, Defeated? defeat)
    {
        if (occurrence.Readying is not null || defeat is not null && defeat.Card != occurrence.Subject)
            throw new RulesNotImplementedException(
                $"'{card.FaceId}' filters the subject of an occurrence that has several, and which one it means is not implemented");
        return occurrence.SubjectFacts
            ?? (occurrence.Subject >= 0 ? OccurrenceRoleCapture.Capture(world, world.Cards[occurrence.Subject]) : null);
    }

    // One ready instruction can ready several cards at once; each card is a
    // subject of its would-ready occurrence until it readies or is replaced.
    private static bool IsSubject(World world, Card card, Occurrence occurrence, Defeated? defeat) =>
        occurrence.Readying is { } readying
            ? occurrence.Is(CardReadying.Readied) ? readying.Readies(world, card) : readying.WouldReady(world, card)
            : (defeat?.Card ?? occurrence.Subject) == card.ObjectId;

    /// <summary>Whether a captured participant fills one role.</summary>
    internal static bool Role(World world, AbilityTriggerRole? match, Card card, OccurrenceCard? role,
        int? restricted, Occurrence occurrence) => match switch
        {
            null => true,
            _ when role is null => false,
            { Filter: { } filter } => AbilityTriggerRoleFilters.Meets(world, filter, card, role, restricted),
            { Reference: AbilityTriggerReference.This } => role.Card == card.ObjectId,
            { Reference: AbilityTriggerReference.AttachedTo } => card.Area.Host >= 0 && role.Card == card.Area.Host,
            // rr:you-your: "you" resolved as a card is the player's identity.
            { Reference: AbilityTriggerReference.You } => role.Kind is CardKind.Hero or CardKind.AlterEgo
                && AbilityTriggerRoleFilters.ControlledByYou(world, card, role, restricted),
            { Reference: AbilityTriggerReference.TheVillain } => IsTheVillain(world, card, role, occurrence),
            _ => throw new InvalidOperationException("Unknown compiled trigger role"),
        };

    // pack:mc03:new-rules: "Any card effect that refers to “the villain” only refers to the active
    // villain." The villain of an occurrence is the one that was active when it began
    // (OccurrenceRoleCapture.ActiveVillainMoves; ours), and otherwise the one the card's text now
    // means. rr:villain-defeat.3.1: the next stage of a villain "is considered the same
    // character", so a stage that left play during the occurrence is followed to the stage in play.
    private static bool IsTheVillain(World world, Card card, OccurrenceCard role, Occurrence occurrence)
    {
        if (occurrence.VillainWhenBegun is { } begun) return begun == role.Card;
        if (EncounterRouting.ReferencedVillain(world, card) is not { } villain) return false;
        if (villain.ObjectId == role.Card) return true;
        var participant = world.Cards[role.Card];
        return role.IsVillain && !DeckTypes.IsInPlay(participant.Area.Type)
            && AbilityCardQueries.VillainSuccessor(world, occurrence, participant, role)?.ObjectId == villain.ObjectId;
    }

    private static bool Player(
        World world, string? match, Card card, Occurrence occurrence,
        int? restricted) => match switch
        {
            null or AbilityPlayers.TriggerPlayer => true,
            // ReadiedTriggerMatching holds "you" to the readied card's controller.
            AbilityPlayers.You when occurrence.Is(CardReadying.Readied) => true,
            AbilityPlayers.You when occurrence.Is(ResourceSpentWindow.Condition) =>
                occurrence.SpentResourceCards.Any(spent => spent.Card == card.ObjectId
                    && spent.Player == (restricted ?? AbilityCardQueries.ControllerOf(world, card))),
            AbilityPlayers.You => occurrence.Player >= 0
                && occurrence.Player
                    == (restricted ?? AbilityCardQueries.ControllerOf(world, card)),
            _ => throw new AbilityException(
                $"'{match}' is not an occurrence player matcher"),
        };
}
