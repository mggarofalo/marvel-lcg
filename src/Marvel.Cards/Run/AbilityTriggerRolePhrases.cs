using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>How a trigger role is named to a client. The wording is ours.</summary>
internal static class AbilityTriggerRolePhrases
{
    /// <summary>The binding word of a role that names one card, or the phrase of the criteria its card must meet; null for no constraint.</summary>
    internal static string? Word(AbilityTriggerRole? role) => role switch
    {
        null => null,
        { Reference: AbilityTriggerReference.This } => "this",
        { Reference: AbilityTriggerReference.AttachedTo } => "attachedTo",
        { Reference: AbilityTriggerReference.You } => "you",
        { Reference: AbilityTriggerReference.TheVillain } => "theVillain",
        { Filter: { } filter } => AbilityCardFilterPhrases.Indefinite(filter),
        _ => throw new InvalidOperationException("Unknown compiled trigger role"),
    };
}
