using static Marvel.Cards.Run.AbilityExpressionAreaDependencies;
using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Collects area dependencies for selected-card effects and their quantities.</summary>
internal static class AbilitySelectionAreaDependencies
{
    private static readonly ImmutableArray<AbilityCardInstruction> SingularCardInstructions =
    [
        AbilityCardInstruction.AttachTo, AbilityCardInstruction.Exhaust,
        AbilityCardInstruction.Reveal, AbilityCardInstruction.Discard,
        AbilityCardInstruction.SoakDamage,
    ];

    internal static void Collect(
        AbilityEffect effect, AbilityAdmissionContext context,
        HashSet<DeckType> areas)
    {
        switch (effect)
        {
            case AbilityEffect.CardAction or AbilityEffect.MoveCard:
                CollectSelected(effect, context, areas);
                break;
            case AbilityEffect.Heal heal:
                CollectCardsInDependencies(heal.Card, context, areas);
                CollectSingularAreaDependencies(heal.Amount, context, areas);
                break;
            case AbilityEffect.MoveThreat move:
                CollectCardsInDependencies(move.From, context, areas);
                CollectCardsInDependencies(move.To, context, areas);
                CollectSingularAreaDependencies(move.Amount, context, areas);
                break;
            case AbilityEffect.SetHitPoints assignment:
                CollectCardsInDependencies(assignment.Card, context, areas);
                CollectSingularAreaDependencies(assignment.Remaining, context, areas);
                break;
            case AbilityEffect.MoveDamage move:
                CollectCardsInDependencies(move.From, context, areas);
                CollectCardsInDependencies(move.To, context, areas);
                CollectSingularAreaDependencies(move.Amount, context, areas);
                break;
            case AbilityEffect.RemoveThreat threat:
                CollectCardsInDependencies(threat.Schemes, context, areas);
                CollectSingularAreaDependencies(threat.Amount, context, areas);
                break;
            case AbilityEffect.GrantTrait or AbilityEffect.GrantField:
                CollectGrantDependencies(effect, context, areas);
                break;
            case AbilityEffect.PreventDamageWhile prevention:
                CollectPreventionDependencies(prevention, context, areas);
                break;
            default:
                throw new InvalidOperationException("Unknown selection area dependency");
        }
    }

    private static void CollectSelected(AbilityEffect effect, AbilityAdmissionContext context, HashSet<DeckType> areas)
    {
        var selection = SelectedCards(effect);
        if (selection is not null) CollectCardsInDependencies(selection, context, areas);
        if (selection is AbilityCardSelection.AtRandom random)
            CollectSingularAreaDependencies(random.Count, context, areas);
        if (effect is AbilityEffect.MoveCard { Host: { } host }) CollectCardsInDependencies(host, context, areas);
    }

    // Every move reads the cards it selects; a card action reads them only when singular.
    private static AbilityCardSelection? SelectedCards(AbilityEffect effect) => effect switch
    {
        AbilityEffect.MoveCard move => move.Cards,
        AbilityEffect.CardAction action when SingularCardInstructions.Contains(action.Instruction) => action.Selection,
        _ => null,
    };

    private static void CollectPreventionDependencies(
        AbilityEffect.PreventDamageWhile prevention, AbilityAdmissionContext context,
        HashSet<DeckType> areas)
    {
        if (prevention.Target is { } target) CollectCardsInDependencies(target, context, areas);
        CollectSingularAreaDependencies(prevention.Condition, context, areas);
    }

    private static void CollectGrantDependencies(
        AbilityEffect effect, AbilityAdmissionContext context,
        HashSet<DeckType> areas)
    {
        if (effect is AbilityEffect.GrantTrait trait)
        {
            if (trait.Lasts is not null)
                CollectCardsInDependencies(trait.Cards, context, areas);
            return;
        }
        var field = (AbilityEffect.GrantField)effect;
        if (field.Lasts is not null)
            CollectCardsInDependencies(field.Cards, context, areas);
        CollectSingularAreaDependencies(field.Amount, context, areas);
    }

}
