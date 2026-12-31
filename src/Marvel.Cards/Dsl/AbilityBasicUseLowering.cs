using Marvel.Rules.Play;
using Marvel.Cards.Run;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Dsl;

/// <summary>Holds what an ability says about the basic power in use to an ability that answers a use of one.</summary>
/// <remarks>
/// <para>
/// "that power", "this use" and "that ally's matching power" each mean something only where a
/// basic power is being used (rr:basic-power.1). Whether the ability answers such a use is read
/// off its trigger (<see cref="ActivityInitiation"/>), so a row that could never have one is
/// refused when the book loads.
/// </para>
/// <para>
/// "that ally's matching power" is the <c>basicPower</c> statistic of <c>measure</c>, read of any
/// card while the use is in progress (<see cref="BasicUse.Power"/>).
/// </para>
/// </remarks>
internal static class AbilityBasicUseLowering
{
    internal static void Validate(CardAbility ability, AbilityEffect effect, AbilityLocation location)
    {
        if (NamesUse(effect) && !AnswersUse(ability.Trigger))
            throw location.Error("'basicPower' names the basic power in use: the ability must answer a use of one "
                + "(WhenBasicPowerInitiated, or an attack or thwart with source 'basicPower')");
    }

    // Every occurrence the trigger admits carries a use of a basic power.
    private static bool AnswersUse(AbilityTrigger trigger) => trigger.Event is { } answered
        && ActivityInitiation.MayBeBasicPower(answered)
        && (trigger.Source is ActivitySource.BasicPower || ActivityInitiation.Begins(answered).Count == 2);

    private static bool NamesUse(AbilityEffect effect) =>
        effect is AbilityEffect.GrantField { Lasts: AbilityGrantPeriod.BasicPower }
            or AbilityEffect.GrantTrait { Lasts: AbilityGrantPeriod.BasicPower }
            or AbilityEffect.GrantField { Field: BasicUse.InUse }
        || AbilityEffectStructure.EffectNumbers(effect).Any(ReadsUse)
        || AbilityEffectStructure.EffectConditions(effect).Any(ReadsUse)
        || AbilityEffectStructure.AllEffectChildren(effect).Any(NamesUse);

    // "that character's matching power": a number read from the use.
    private static bool ReadsUse(AbilityNumber number) => number switch
    {
        AbilityNumber.Measure { Field: AbilityStatistic.Characteristic { Field: BasicUse.InUse } } => true,
        AbilityNumber.Sum sum => sum.Operands.Any(ReadsUse),
        AbilityNumber.Product product => product.Operands.Any(ReadsUse),
        AbilityNumber.Minimum minimum => minimum.Operands.Any(ReadsUse),
        AbilityNumber.FloorDivide divide => divide.Operands.Any(ReadsUse),
        AbilityNumber.Conditional conditional => ReadsUse(conditional.Test) || ReadsUse(conditional.Then) || ReadsUse(conditional.Else),
        _ => false,
    };

    private static bool ReadsUse(AbilityCondition condition) => condition switch
    {
        AbilityCondition.All all => all.Operands.Any(ReadsUse),
        AbilityCondition.Any any => any.Operands.Any(ReadsUse),
        AbilityCondition.Negated negated => ReadsUse(negated.Operand),
        AbilityCondition.AtLeast comparison => ReadsUse(comparison.Value) || ReadsUse(comparison.Count),
        _ => false,
    };
}
