using static Marvel.Cards.Run.AbilityAdmission;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The support and upgrade arm of <c>putIntoPlay</c>.</summary>
/// <remarks>
/// The card enters for the entry seat through <see cref="PlacedCardEntry"/>, which owns where it
/// goes and who controls it. A player the row writes is the controller the effect states
/// (rr:play-put-into-play.5: "Unless otherwise stated by the 'put into play' effect"); a row
/// that writes none leaves the place to the card's own rules.
/// </remarks>
internal static class AbilityPlacedEntry
{
    internal static bool CanPut(AbilityEffect.PutIntoPlay effect, Card card, AbilityAdmissionScope cast)
    {
        int seat = AbilityInitiationPrimitives.Expressions(cast).EntrySeat(effect);
        return PlacedCardEntry.CanPut(cast.World, card, seat, effect.Player is null ? null : seat);
    }

    internal static bool Run(AbilityResolutionExecution execution, AbilityEffect.PutIntoPlay entry, Card card,
        AbilityResolutionState cast)
    {
        int seat = execution.Expressions(cast).EntrySeat(entry);
        var owner = cast.World.Agenda.Current;
        var occurrence = cast.World.Agenda.Occurrence;
        // An ability that goes on to refer to the chosen card refers to it as it entered.
        var binding = entry.Card is AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen }
            ? new AllyEntryBinding() : null;
        if (!PlacedCardEntry.Put(cast.World, card, seat, entry.Player is null ? null : seat, cast.Trigger, cast.Events, binding))
        {
            cast.CompletedOutcome = AbilityStructuralOutcome.None;
            return true;
        }
        cast.PendingAllyEntryBinding = binding;
        cast.CompletedOutcome = AbilityStructuralOutcome.Full;
        cast.ResolveEffect();
        execution.SuspendAfterProcedure(entry, cast, owner, occurrence);
        return true;
    }
}
