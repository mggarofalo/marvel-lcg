using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

/// <summary>Whether a participant of an occurrence meets the general card selector's criteria.</summary>
/// <remarks>
/// <para>
/// <see cref="AbilityCardFilters"/> selects cards from the board; this asks the same criteria of
/// one card the occurrence already names, from the facts the occurrence holds of it. Kind, owner
/// and controller are the participant's own captured facts. Title and traits are its
/// characteristics as its window captured them, and set and classification follow the face it
/// then showed. It reads no area, draws nothing and reveals nothing.
/// </para>
/// <para>
/// The loader admits only the criteria answered here (<see cref="AbilityCardFilterLowering.Role"/>).
/// </para>
/// </remarks>
internal static class AbilityTriggerRoleFilters
{
    internal static bool Meets(World world, AbilityCardFilter filter, Card source, OccurrenceCard participant, int? restricted)
    {
        if (!Answerable(filter))
            throw new InvalidOperationException("A trigger role states only criteria the occurrence holds facts for");
        if (!Held(world, filter, source, participant, restricted)) return false;
        if (!ReadsCharacteristics(filter)) return true;
        // rr:leaves-play.1: a card that left play is "a new copy", so what the participant was
        // is not read from the copy. Rather than guess, raise when nothing was captured of it.
        var known = OccurrenceRoleCapture.Of(world, participant) ?? throw new RulesNotImplementedException(
            $"'{source.FaceId}' filters a participant that left play before its title and traits were captured");
        return Captured(filter, known) && AbilityCardFilters.PrintedOn(filter, known.FaceId, world);
    }

    private static bool Answerable(AbilityCardFilter filter) =>
        !filter.OutOfPlay && filter.EngagedWith is null && filter.PlayArea is null
        && filter.Except is null && filter.Relations.IsEmpty && filter.AttachedTo is null && filter.CorrespondingTo is null;

    // Kind, owner and controller: the facts every occurrence holds of a participant.
    private static bool Held(World world, AbilityCardFilter filter, Card source, OccurrenceCard participant, int? restricted) =>
        (filter.Kinds.IsEmpty || AbilityCardFilters.Printed(filter with { Title = null }, participant.Kind, string.Empty))
        && (!filter.ControlledByYou || ControlledByYou(world, source, participant, restricted))
        && (!filter.OwnedByYou || participant.Owner == (restricted ?? AbilityCardQueries.ControllerOf(world, source)));

    private static bool ReadsCharacteristics(AbilityCardFilter filter) =>
        filter.Title is not null || filter.ReadsTraits || filter.Set is not null || !filter.Classes.IsEmpty || filter.Resource is not null || filter.Value is not null;

    private static bool Captured(AbilityCardFilter filter, OccurrenceCharacteristics known) =>
        (filter.Title is null || string.Equals(known.Title, filter.Title, StringComparison.Ordinal))
        && (filter.Trait is null || known.Traits.Contains(filter.Trait, StringComparer.Ordinal))
        && (filter.NotTrait is null || !known.Traits.Contains(filter.NotTrait, StringComparer.Ordinal));

    /// <summary>Whether the player the ability is offered to controlled the participant.</summary>
    /// <remarks>
    /// rr:you-your.7: for abilities that trigger "after [enemy] attacks you", "you" refers to the
    /// attacked player. A card the scenario owns has no player of its own, so it takes any
    /// player's card here and its resolver is that card's controller; that is ours. An ability
    /// offered to one named player is held to that player.
    /// </remarks>
    internal static bool ControlledByYou(World world, Card source, OccurrenceCard participant, int? restricted) =>
        participant.Controller >= 0
        && (restricted is { } player
            ? participant.Controller == player
            : source.Owner == World.Scenario || participant.Controller == AbilityCardQueries.ControllerOf(world, source));
}
