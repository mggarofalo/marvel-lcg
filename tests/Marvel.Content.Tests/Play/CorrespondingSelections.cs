using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.State;

namespace Marvel.Content.Tests.Play;

/// <summary>The selections the Wrecking Crew cards spell with <c>correspondingTo</c> and <c>on: corresponding</c>.</summary>
internal static class CorrespondingSelections
{
    /// <summary><c>{"select": {"kind": "sideScheme", "correspondingTo": "theVillain"}}</c></summary>
    internal static AbilityCardSelection.Filtered SchemeOfTheVillain { get; } = new(
        new AbilityCardFilter([CardKind.EncounterSideScheme])
        {
            CorrespondingTo = new AbilityCardSelection.Query(AbilityCardQuery.Villain),
        });

    /// <summary><c>{"select": {"kind": "villain", "correspondingTo": "attachedTo"}}</c></summary>
    internal static AbilityCardSelection.Filtered VillainOfAttachedScheme { get; } = new(
        new AbilityCardFilter([CardKind.EncounterVillain])
        {
            CorrespondingTo = new AbilityCardSelection.Bound(AbilityCardBinding.AttachedTo),
        });

    /// <summary><c>{"minBy" or "maxBy": {"of": {"select": {"kind": "villain"}}, "by": "threat", "on": "corresponding"}}</c></summary>
    internal static AbilityCardSelection.Ranked VillainsBySchemeThreat(bool most) =>
        new(new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.EncounterVillain])), AbilityStatistics.Threat, most)
        {
            OnCorresponding = true,
        };
}
