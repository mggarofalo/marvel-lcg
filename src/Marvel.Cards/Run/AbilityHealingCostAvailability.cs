using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Requires full healing, including damage from a selected resource payment.</summary>
internal sealed class AbilityHealingCostAvailability(
    World world, Card source, int player, AbilityProgram program, IResourceCardAbilities resources)
{
    /// <summary>Whether the heal can be paid in full with the rest of its cost.</summary>
    /// <remarks>
    /// rr:cost-arrow-icon: the cost is paid after its resources are generated, in the order
    /// written, so damage an earlier part or a damaging resource ability deals is there to heal.
    /// Each board such a payment can leave is projected, and the heal's effect record is asked
    /// on it.
    /// </remarks>
    internal bool CanPay(AbilityEffect.Heal heal, IReadOnlyList<int>? paying = null,
        ImmutableArray<AbilityEffect> completeCost = default)
    {
        var target = AbilityPaymentRules.CostTarget(world, source, player, heal.Card);
        if (target is null) return false;
        ImmutableArray<AbilityEffect> cost = completeCost.IsDefaultOrEmpty ? [heal] : completeCost;
        var offers = new AbilityOfferQueries(program, resources);
        if (Project(target, cost)
            && (paying is null || !HasSelectedDamage(paying, offers))) return true;
        var price = EffectiveCards.Kind(source, world.Facts) == CardKind.Event
            ? EventPrice(cost)
            : AbilityPaymentPricing.Price(world, source, player, cost, resources);
        if (price is null) return false;
        if (paying is not null)
            return ProjectSelected(target, paying, price, offers, cost);

        return Available(target, price, offers, cost);
    }

    private bool HasSelectedDamage(IReadOnlyList<int> paying, AbilityOfferQueries offers) =>
        paying.Any(id => world.Cards[id].Area.Type != DeckType.HandsArea
            && Damages(offers.ResourceAbility(world, player, world.Cards[id])));

    private static bool Damages(CompiledCardAbility? ability) =>
        ability is not null && ability.Cost.Any(part => part is AbilityEffect.Damage);

    private bool Available(Card target, CostOption price, AbilityOfferQueries offers, ImmutableArray<AbilityEffect> cost)
    {
        // Engine policy: prove a concrete plan using one damage-paying resource
        // ability plus hand resources. Shared or state-changing generator costs
        // need a payment projection before they can establish a healing offer.
        var hand = price.Generators.Where(entry =>
            world.Cards[entry.Effect].Area.Type == DeckType.HandsArea).Select(entry => entry.Effect).ToArray();
        bool unresolved = false;
        foreach (var entry in price.Generators.Where(entry => !hand.Contains(entry.Effect)))
        {
            var generator = world.Cards[entry.Effect];
            var ability = offers.ResourceAbility(world, player, generator);
            if (!Damages(ability)) continue;
            if (!Supported(ability!.Cost)) { unresolved = true; continue; }
            int[] plan = [entry.Effect, .. hand];
            if (ResourcePayment.Allocate(price, plan) is null) continue;
            if (ProjectSelected(target, plan, price, offers, cost)) return true;
        }
        if (unresolved || price.Generators.Count(entry => !hand.Contains(entry.Effect)
                && Damages(offers.ResourceAbility(world, player, world.Cards[entry.Effect]))) > 1)
            throw Unsupported();
        return false;
    }

    private CostOption EventPrice(ImmutableArray<AbilityEffect> cost)
    {
        var generators = CardPayment.Generators(world, world.Facts, world.Seats[player], resources, source)
            .Where(entry => entry.Effect != source.ObjectId).ToArray();
        return new CostOption(source.ObjectId,
            (CardPayment.CostOf(world, world.Facts, world.Seats[player], source).Amount
                + AbilityPaymentRules.GenericResourceAmount(cost)
                + AbilityPaymentRules.ResourceRequirement(cost, source).Length).ToString(
                System.Globalization.CultureInfo.InvariantCulture),
            Rule: [Resources.Required(world, source, world.Facts)
                + AbilityPaymentRules.ResourceRequirement(cost, source)], Sources: generators);
    }

    private bool ProjectSelected(Card target, IReadOnlyList<int> paying,
        CostOption price, AbilityOfferQueries offers, ImmutableArray<AbilityEffect> completeCost)
    {
        var generators = paying.Where(id => world.Cards[id].Area.Type != DeckType.HandsArea).ToArray();
        // A second damage procedure may change replacement admission, prevention
        // uses, defeat or another generator's cost. Do not add independent previews.
        if (generators.Length > 1) throw Unsupported();
        foreach (int id in generators)
        {
            if (!price.Generators.Any(entry => entry.Effect == id)) return false;
            var generator = world.Cards[id];
            var ability = offers.ResourceAbility(world, player, generator);
            if (ability is null) return false;
            if (!Supported(ability.Cost)) throw Unsupported();
            if (!Damages(ability))
                continue;
            return Project(target, completeCost, generator, ability.Cost);
        }
        return Project(target, completeCost);
    }

    private bool Project(Card target, ImmutableArray<AbilityEffect> cost, Card? generator = null,
        ImmutableArray<AbilityEffect> generatorCost = default) =>
        new AbilityHealingCostProjection(world, source, player, program, resources, target)
            .CanPay(cost, generator, generatorCost);

    private static bool Supported(ImmutableArray<AbilityEffect> cost) =>
        cost.All(part => part is AbilityEffect.Damage || AbilityCostShape.ExhaustsThis(part))
        && cost.Count(part => part is AbilityEffect.Damage) <= 1;

    private static RulesNotImplementedException Unsupported() => new(
        "projecting combined or state-changing resource payments for a healing cost is not implemented");
}
