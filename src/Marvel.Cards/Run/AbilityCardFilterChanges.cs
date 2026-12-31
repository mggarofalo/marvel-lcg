using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;

namespace Marvel.Cards.Run;

/// <summary>What can change which cards the general card selector selects while an ability resolves.</summary>
/// <remarks>
/// A trace or a repeated effect asks these before it decides whether one reading of a selection
/// holds for the steps that follow. <see cref="AbilityCardFilters"/> says what is selected.
/// </remarks>
internal static class AbilityCardFilterChanges
{
    /// <summary>Whether membership can change while an ability resolves, so a trace must follow it.</summary>
    /// <remarks>
    /// Control and play area move with a card's placement, a minion can engage another player, traits can be gained,
    /// an attached card leaves play with what it is attached to (rr:attach-to.1), the villain a
    /// card corresponds to can be another once the active villain changes (pack:mc03:new-rules),
    /// and a villain's stage can be replaced by the next; a kind or title does not otherwise change.
    /// A trace follows none of these outside play: it reads an open area as the board holds it.
    /// </remarks>
    internal static bool MembershipCanChange(AbilityCardFilter filter) =>
        !filter.OutOfPlay && (filter.ReadsControl || filter.ReadsEngagement || filter.ReadsPlayArea || filter.ReadsTraits
            || filter.ReadsRelation || MaySelectVillain(filter));

    /// <summary>Whether only a card entering or leaving play can change membership: the filter reads a kind or a title and nothing else.</summary>
    internal static bool ChangesOnlyWithCardsInPlay(AbilityCardFilter filter) =>
        !filter.OutOfPlay && !filter.ReadsControl && !filter.ReadsEngagement && !filter.ReadsPlayArea && !filter.ReadsTraits
            && !filter.ReadsRelation && !ReadsForm(filter);

    /// <summary>Whether the filter can keep a villain, whose stages a projected defeat can replace.</summary>
    internal static bool MaySelectVillain(AbilityCardFilter filter) =>
        !filter.OutOfPlay && (filter.Kinds.IsEmpty || filter.Kinds.Contains(CardKind.EncounterVillain));

    /// <summary>Whether the filter keeps the current villain now, so a trace may follow it to its next stage.</summary>
    internal static bool CanTrackVillain(AbilityCardFilter filter, Card current, AbilityAdmissionScope cast) =>
        MaySelectVillain(filter) && AbilityCardFilters.Live(filter, cast.Context.Query).Contains(current);

    /// <summary>True when the villain stage a projected defeat reveals meets the filter on its printed criteria alone.</summary>
    /// <returns>Null otherwise, and the trace counts what it selects instead.</returns>
    internal static bool? KeepsNextVillain(AbilityCardFilter filter, Card next, World world) =>
        MaySelectVillain(filter) && DecidedByPrintAlone(filter)
            && AbilityCardFilters.Printed(filter, EffectiveCards.Kind(next, world.Facts), EffectiveCards.Title(next, world.Facts))
            && AbilityCardFilters.PrintedOn(filter, next.FaceId, world, next)
            ? true : null;

    // Whether nothing but a face's kind, title, set and classification decides membership.
    private static bool DecidedByPrintAlone(AbilityCardFilter filter) =>
        !filter.ReadsResolver && !filter.ReadsChosenPlayer && !filter.ReadsTraits
            && filter.Except is null && !filter.ReadsPlayArea && !filter.ReadsRelation && filter.Form is null && filter.FaceUp is null;

    /// <summary>Whether a player's change of form can change membership (rr:form-change-form).</summary>
    internal static bool ReadsForm(AbilityCardFilter filter) =>
        filter.Kinds.Contains(CardKind.Hero) || filter.Kinds.Contains(CardKind.AlterEgo) || filter.Form is not null;
}
