using System.Collections.Immutable;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Dsl;

/// <summary>Holds a grant with no duration to the constant abilities.</summary>
/// <remarks>
/// rr:lasting-effects: a lasting effect affects the game "for a specified duration", and for
/// that duration "is treated as if it was a constant ability". A grant that names no duration
/// is therefore a constant ability's own effect, applying while its card is in play; resolved
/// from any other ability it would have no end and nothing to resolve, so the book is refused
/// when it loads. An ability that resolves writes <c>grantUntil</c>.
/// </remarks>
internal static class AbilityConstantGrants
{
    internal static void Validate(
        ImmutableArray<CompiledCardAbility> abilities,
        ImmutableDictionary<AbilityEffectAddress, AbilityEffect> effects)
    {
        var constant = abilities.Where(ability => ability.Trigger.Timing == AbilityType.Constant)
            .Select(ability => (ability.Address.Card, ability.Address.Ability)).ToHashSet();
        foreach (var (address, effect) in effects.OrderBy(pair => pair.Key.Card, StringComparer.Ordinal)
                     .ThenBy(pair => pair.Key.Ability).ThenBy(pair => pair.Key.Path, StringComparer.Ordinal))
        {
            if (effect is AbilityEffect.GrantTrait { Until: null } or AbilityEffect.GrantField { Until: null }
                && !constant.Contains((address.Card, address.Ability)))
                throw new AbilityLocation(address.Card, address.Ability, address.Path).Error(
                    "a grant with no duration belongs to a constant ability; an ability that resolves needs 'grantUntil'");
        }
    }
}
