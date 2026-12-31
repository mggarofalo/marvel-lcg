using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>The phrases of the records only a cost uses. The wording is ours.</summary>
internal static class AbilityCostPhrases
{
    internal static string SpendChosen(AbilityCostEffect.SpendChosen spend) => spend.Resource is { } type
        ? $"spend any number of {AbilityValuePhrase.Resource(type)} resources" : "spend any number of resources";

    internal static string InvocationTop(AbilityCostEffect.InvocationTop top) =>
        "spend the resources the top card of your Invocation deck shows";

    internal static string DiscardUntilMinionEngaged(AbilityCostEffect.DiscardUntilMinionEngaged entry) =>
        "discard cards from the encounter deck until a minion is discarded, and put it into play engaged with you";

    internal static string DealEncounterToYou(AbilityCostEffect.DealEncounterToYou deal) =>
        "deal yourself a facedown encounter card";

    internal static string ConsumeCampaignCard(AbilityCostEffect.ConsumeCampaignCard consume) =>
        $"discard {AbilitySelectionPhrase.Of(consume.Card)} and remove it from the campaign";
}
