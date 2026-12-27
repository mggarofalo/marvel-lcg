using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Recognizes a scheme choice guarded by a test that its thwart has a scheme to target.</summary>
internal static class AbilityIndependentThwart
{
    // Each branch is structurally preflighted by the caller. Current target
    // eligibility belongs to the taken branch: its guard supplies a scheme,
    // while the other branch affects the villain independently (rr:target.3).
    internal static bool IsSchemeAlternative(AbilityEffect.Conditional conditional) =>
        conditional.Test is AbilityCondition.CanThwart { Schemes: var tested }
        && conditional.Then is AbilityEffect.ChooseCard
        {
            From: var offered,
            Effect: AbilityEffect.Power
            {
                Kind: AbilityPowerKind.Thwart,
                Target: AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen },
                AutomaticTarget: false, TargetCount: null,
                Effect: AbilityEffect.Sequence { Effects.Length: 2 } body,
            },
        }
        && body.Effects[0] is AbilityEffect.RemoveThreat
            { Schemes: AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen } }
        && body.Effects[1] is AbilityEffect.GiveStatus status
        && conditional.Else is AbilityEffect.Power
            { Kind: AbilityPowerKind.Thwart, Target: null, AutomaticTarget: false,
              TargetCount: null, Effect: AbilityEffect.GiveStatus independent }
        && status == independent && SameSchemes(tested, offered);

    // The guard and the choice read one pool when both select by the same kinds and nothing
    // else. A selector with any further criterion is not recognized, which only withholds the shape.
    private static bool SameSchemes(AbilityCardSelection tested, AbilityCardSelection offered) =>
        AbilityKindOnlySelection.Kinds(tested) is { } first
        && AbilityKindOnlySelection.Kinds(offered) is { } second
        && first.SequenceEqual(second);
}
