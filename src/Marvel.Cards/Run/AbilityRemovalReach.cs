using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Whether an effect that names a selection can remove one of its cards from where the card is.</summary>
internal sealed class AbilityRemovalReach(AbilityQueryContext context, AbilitySelectorEvaluation selectors)
{
    internal bool CanRemove(AbilityCardSelection selector, Card target)
    {
        var binding = (selector as AbilityCardSelection.Bound)?.Binding;
        bool reachable = RemovalAreaIsReachable(binding, target) || ExplicitlySelectsOutOfPlayCard(selector, target);
        bool current = binding switch
        {
            AbilityCardBinding.This => context.SourceBindingIsCurrent(target),
            AbilityCardBinding.Chosen => context.ChosenBindingIsCurrent(target),
            _ => true,
        };
        return reachable && current && Rules.Play.Discard.EffectCanRemove(context.World, context.World.Facts, context.Source, target);
    }

    // rr:in-play-and-out-of-play.4 permits out-of-play targets only when text
    // "specifically refers to an out-of-play area". Current choices and the
    // revealed-card interrupt retain the area they explicitly selected.
    private bool RemovalAreaIsReachable(AbilityCardBinding? binding, Card target) =>
        DeckTypes.IsInPlay(target.Area.Type)
        || target.Area.Type is DeckType.BoostingArea or DeckType.ProcessingArea or DeckType.RevealingArea
        || target.Area.Type == DeckType.DealtEncounterCardsDeck && binding == AbilityCardBinding.TriggerSubject
            && context.Occurrence.Conditions.Contains(Steps.CardRevealed, StringComparer.Ordinal)
        || binding == AbilityCardBinding.Chosen && context.WasSelectedInCurrentArea(target);

    private bool ExplicitlySelectsOutOfPlayCard(AbilityCardSelection selector, Card target) => selector switch
    {
        AbilityCardSelection.Query { Kind: AbilityCardQuery.InvocationTop } => selectors.Every(selector).Contains(target),
        AbilityCardSelection.WithTrait trait => ExplicitlySelectsOutOfPlayCard(trait.Cards, target),
        AbilityCardSelection.WithStatus => false,
        AbilityCardSelection.InObjectIdOrder ordered => ExplicitlySelectsOutOfPlayCard(ordered.Cards, target),
        AbilityCardSelection.DefeatedWithProfile defeated => selectors.Every(defeated).Contains(target),
        AbilityCardSelection.DefeatedAllyInYourDiscardPile => selectors.Every(selector).Contains(target),
        AbilityCardSelection.FaceDown filtered => ExplicitlySelectsOutOfPlayCard(filtered.Cards, target),
        AbilityCardSelection.FirstAvailable fallback => fallback.Options.Any(option => ExplicitlySelectsOutOfPlayCard(option, target)),
        AbilityCardSelection.Union union => union.Members.Any(member => ExplicitlySelectsOutOfPlayCard(member, target)),
        AbilityCardSelection.Last last => ExplicitlySelectsOutOfPlayCard(last.Cards, target),
        AbilityCardSelection.InPlayerArea area => !DeckTypes.IsInPlay(area.Area)
            && selectors.Every(area).Any(card => card == target),
        AbilityCardSelection.WithoutAnotherCopyAttached unoccupied => ExplicitlySelectsOutOfPlayCard(unoccupied.Cards, target),
        AbilityCardSelection.Discardable discardable => ExplicitlySelectsOutOfPlayCard(discardable.Cards, target),
        AbilityCardSelection.Ranked ranked => ExplicitlySelectsOutOfPlayCard(ranked.Cards, target),
        // A deck top, random hand cards and a selection outside play name their area; only its cards are ever taken.
        AbilityCardSelection.TopOf or AbilityCardSelection.AtRandom => true,
        AbilityCardSelection.Filtered { Filter.OutOfPlay: true } => true,
        _ => false,
    };
}
