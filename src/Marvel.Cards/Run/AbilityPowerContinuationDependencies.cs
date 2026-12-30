using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Recognizes continuations whose suspension does not depend on a projected board.</summary>
internal static class AbilityPowerContinuationDependencies
{
    internal static bool IsIndependent(AbilityEffect? effect) => effect switch
    {
        null => true,
        AbilityEffect.Draw { Players: AbilityPlayerSelection.OnePlayer { Player: AbilityPlayer.You } } => true,
        // The bound recipient is retained across stage settlement. Giving its
        // status is immediate; immunity is evaluated on the settled live board.
        AbilityEffect.GiveStatus
        {
            Cards: AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen },
        } => true,
        // A card chosen inside a power's effect is chosen when its sentence is reached, on the
        // board as it then stands (rr:ability.4), so nothing before it is projected for it. Load
        // holds such a choice to the power's last act and to plain instructions
        // (AbilityPowerChoiceLowering).
        AbilityEffect.ChooseCard => true,
        AbilityEffect.Sequence sequence => sequence.Effects.All(IsIndependent),
        AbilityEffect.Conditional conditional => SupportedCondition(conditional.Test)
            && IsIndependent(conditional.Then) && IsIndependent(conditional.Else),
        _ => false,
    };

    private static bool SupportedCondition(AbilityCondition condition) => condition switch
    {
        // Inspect both branches without evaluating payment here. A paid type can
        // fall back to a live paid-resource effect; neither its truth nor a
        // later draw's cards are needed to prove these branches cannot suspend.
        _ when AbilityPaidResourceQuery.Type(condition) is not null => true,
        // A retained recipient may depart or reenter during damage settlement.
        // Its incarnation-bound presence is decided live, after that work ends.
        AbilityCondition.IsInPlay
        {
            Card: AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen },
        } => true,
        // The value stays a runtime decision. A bound status lookup can be
        // evaluated after settlement without choosing a new card or recipient.
        AbilityCondition.CardText
        {
            Card: AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen },
            Property: AbilityCardTextProperty.Status,
        } => true,
        AbilityCondition.All all => all.Operands.All(SupportedCondition),
        AbilityCondition.Any any => any.Operands.All(SupportedCondition),
        AbilityCondition.Negated negated => SupportedCondition(negated.Operand),
        _ => false,
    };
}
