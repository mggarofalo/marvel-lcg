namespace Marvel.Cards.Dsl;

/// <summary>Checks a macro argument with the lowering for its sort.</summary>
internal static class AbilityMacroArguments
{
    internal static void Check(AbilityMacroSort sort, AbilityValue argument, AbilityLocation location)
    {
        _ = sort switch
        {
            AbilityMacroSort.Amount => (object)AbilityLowering.Number(argument, location),
            AbilityMacroSort.Condition => AbilityConditionLowering.LowerCondition(argument, location),
            AbilityMacroSort.Selector => AbilitySelectorLowering.SelectCards(argument, location),
            AbilityMacroSort.Effect => AbilityEffectLowering.LowerEffect(argument, location),
            AbilityMacroSort.Duration => AbilityModifierLowering.TimingPoint(argument, location),
            AbilityMacroSort.Word => AbilityLowering.Text(argument, location),
            AbilityMacroSort.Player => AbilityConditionLowering.LowerPlayer(argument, location),
            _ => throw location.Error($"unknown macro parameter sort {sort}"),
        };
    }
}
