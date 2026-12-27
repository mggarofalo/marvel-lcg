using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Content.Tests.Play;

/// <summary>The two selections the Wrecking Crew cards spell with <c>correspondingTo</c>.</summary>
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
}
