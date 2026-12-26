using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;
namespace Marvel.Cards.Dsl;

internal static class AbilityThreatMovementLowering
{
    internal static AbilityEffect.MoveThreat Lower(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "from", "to", "amount");
        bool all = fields.TryGetValue("amount", out var amount) && amount is AbilityValue.Word { Value: "all" };
        return new(Endpoint(Selected(fields, "from", location), location.Child("from")),
            Endpoint(Selected(fields, "to", location), location.Child("to")),
            all ? new AbilityNumber.Constant(0) : Numeric(fields, "amount", location)) { All = all };
    }
    private static AbilityCardSelection Endpoint(AbilityCardSelection selection, AbilityLocation location) =>
        selection is AbilityCardSelection.Ranked { Cards: AbilityCardSelection.Filtered ranked, By: AbilityCardRank.Threat }
                && KeepsOnlySchemes(ranked.Filter)
            || selection is AbilityCardSelection.Filtered filtered && KeepsOnlySchemes(filtered.Filter)
            || selection is AbilityCardSelection.Bound or AbilityCardSelection.Titled
            or AbilityCardSelection.FirstAvailable or AbilityCardSelection.Last
            or AbilityCardSelection.InAreas
            or AbilityCardSelection.Query { Kind: AbilityCardQuery.MainScheme
                or AbilityCardQuery.YourAsideSideScheme or AbilityCardQuery.ActiveVillainSideScheme
                or AbilityCardQuery.VillainOfAttachedScheme }
            ? selection : throw location.Error("moveThreat endpoints require a single-card selector, a selection of schemes, or threat-ranked schemes");

    // rr:move: threat moves only between schemes, so a selected endpoint keeps nothing else.
    private static bool KeepsOnlySchemes(AbilityCardFilter filter) =>
        !filter.Kinds.IsEmpty && filter.Kinds.All(kind => kind is Marvel.Rules.State.CardKind.MainScheme
            or Marvel.Rules.State.CardKind.EncounterSideScheme);
}
