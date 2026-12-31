using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>The physical payment order, with taken damage established before resources.</summary>
internal static class AbilityCostOrder
{
    internal static bool IsTaking(AbilityEffect part) =>
        part is AbilityEffect.Damage { Taken: true };
}
