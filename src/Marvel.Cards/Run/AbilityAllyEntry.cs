using static Marvel.Cards.Run.AbilityAdmission;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The ally arm of <c>putIntoPlay</c>: an ally enters a player's play area under their control.</summary>
/// <remarks>
/// The arm is chosen by the found card's type, never by a word of the row
/// (<c>rr:play-put-into-play</c>). A support or an upgrade is <see cref="AbilityPlacedEntry"/>'s;
/// every other type enters through the encounter entry procedure in
/// <see cref="AbilityDeckAndRevealExecution"/>.
/// </remarks>
internal static class AbilityAllyEntry
{
    internal static bool IsAlly(World world, Card card) =>
        EffectiveCards.Kind(card, world.Facts) == CardKind.Ally;

    /// <summary>Whether the card is of a type that is never in play.</summary>
    /// <remarks>
    /// rr:in-play-and-out-of-play.1 and .2 list the card types that are in play, and an event,
    /// a resource and a treachery are not among them (rr:event: "the event is not in play").
    /// No clause says what putting one into play does. That it does nothing, as an effect that
    /// cannot happen does under rr:unique-icon.4.1 ("has no effect"), is ours.
    /// </remarks>
    internal static bool NeverInPlay(World world, Card card) =>
        EffectiveCards.Kind(card, world.Facts) is CardKind.Event or CardKind.Resource or CardKind.Treachery;

    internal static bool HasTarget(AbilityEffect.PutIntoPlay effect, AbilityAdmissionScope cast)
    {
        var card = cast.Context.Selectors().Find(effect.Card);
        if (card is not null && !effect.IntoGameArea && PlacedCardEntry.IsPlaced(cast.World, card))
            return AbilityPlacedEntry.CanPut(effect, card, cast);
        return card is not null && (effect.IntoGameArea || !IsAlly(cast.World, card)
            || AllyCardEntry.CanPut(cast.World, card, AbilityInitiationPrimitives.Expressions(cast).EntrySeat(effect)));
    }

    /// <summary>How completely the entry of an ally, a support or an upgrade resolves; null for any other card found.</summary>
    internal static AdmissionResolution? Resolution(AbilityEffect.PutIntoPlay effect, AbilityAdmissionScope cast)
    {
        var card = cast.Context.Selectors().Find(effect.Card);
        if (card is null) return AdmissionResolution.None;
        if (!effect.IntoGameArea && PlacedCardEntry.IsPlaced(cast.World, card))
            return AbilityPlacedEntry.CanPut(effect, card, cast) ? AdmissionResolution.Full : AdmissionResolution.None;
        if (effect.IntoGameArea || !IsAlly(cast.World, card)) return null;
        return AllyCardEntry.CanPut(cast.World, card, AbilityInitiationPrimitives.Expressions(cast).EntrySeat(effect))
            ? AdmissionResolution.Full : AdmissionResolution.None;
    }

    internal static bool TryRun(AbilityResolutionExecution execution, AbilityEffect effect,
        AbilityResolutionState cast)
    {
        // A villain entering a game area is never this arm's, whatever the card found.
        if (effect is not AbilityEffect.PutIntoPlay { IntoGameArea: false } entry) return false;
        var card = execution.Find(entry.Card, cast);
        if (card is null)
        {
            // Only a selection that can name nothing but an ally is known to be this arm's
            // with no card found: nothing enters play. Any other raises with the entry procedure.
            if (entry.Card is not AbilityCardSelection.DefeatedAllyInYourDiscardPile) return false;
            cast.CompletedOutcome = AbilityStructuralOutcome.None;
            return true;
        }
        if (NeverInPlay(cast.World, card))
        {
            cast.CompletedOutcome = AbilityStructuralOutcome.None;
            return true;
        }
        if (PlacedCardEntry.IsPlaced(cast.World, card)) return AbilityPlacedEntry.Run(execution, entry, card, cast);
        if (!IsAlly(cast.World, card)) return false;
        int seat = execution.Expressions(cast).EntrySeat(entry);
        if (!AllyCardEntry.CanPut(cast.World, card, seat))
        {
            cast.CompletedOutcome = AbilityStructuralOutcome.None;
            return true;
        }
        var owner = cast.World.Agenda.Current;
        var occurrence = cast.World.Agenda.Occurrence;
        bool follow = entry.Card is AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen }
            or AbilityCardSelection.DefeatedAllyInYourDiscardPile;
        if (follow)
        {
            var binding = new AllyEntryBinding();
            if (!AllyCardEntry.PutFollowing(cast.World, execution.cardPlayAbilities,
                    card, seat, cast.Trigger, cast.Events, binding))
            {
                cast.CompletedOutcome = AbilityStructuralOutcome.None;
                return true;
            }
            cast.PendingAllyEntryBinding = binding;
        }
        else
            CardPlay.PutAllyIntoPlay(cast.World, cast.World.Facts, execution.cardPlayAbilities,
                card, seat, cast.Trigger, cast.Events);
        cast.CompletedOutcome = AbilityStructuralOutcome.Full;
        cast.ResolveEffect();
        execution.SuspendAfterProcedure(effect, cast, owner, occurrence);
        return true;
    }
}
