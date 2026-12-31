using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Holds each cost part's payability to the answer its effect record gives.</summary>
/// <remarks>
/// A measuring instrument, not a rule: it reads the board and changes nothing, and it is off
/// unless the <see cref="Switch"/> is set, which only test assemblies do. With it on, every
/// time a cost is asked about, each part that has an effect record is asked both ways, and a
/// difference that <see cref="Explained"/> does not name raises.
/// </remarks>
internal static class AbilityCostDifferential
{
    /// <summary>The AppContext switch that turns the comparison on. The name is ours.</summary>
    internal const string Switch = "Marvel.Cards.CostDifferential";

    private const string Refused = "refused";

    /// <summary>Compares each part of the ability's cost that has an effect record.</summary>
    internal static void Observe(
        World world, Card card, int player, CompiledCardAbility ability,
        AbilityProgram program, IResourceCardAbilities resources)
    {
        if (ability.Cost is not { } cost || !Compares(world, card, player)) return;
        var parts = AbilityCostOrder.Flatten(cost).ToArray();
        if (parts.Length != ability.CostParts.Length)
            throw new InvalidOperationException($"'{ability.Card}' lowers {parts.Length} cost parts and {ability.CostParts.Length} effect records");
        for (int index = 0; index < parts.Length; index++)
        {
            if (ability.CostParts[index] is not { } part) continue;
            var paid = parts[index];
            string payment = Answer(() => AbilityPaymentRules.Payable(world, card, player, paid, program, resources, cost));
            string contract = Answer(() => AbilityCostContract.Payable(
                part, AbilityCostContract.Context(world, card, player, program, resources)));
            if (Differ(part, payment, contract))
                throw new InvalidOperationException(
                    $"'{ability.Card}' cost part {index} ({part.OperationName()}): the payment says {payment} and the effect contract says {contract}");
        }
    }

    // pack:mc11:areas: a card in one game area does not affect another. The payment is asked
    // before the offer's other conditions rule such a card out, so that is not an offer.
    private static bool Compares(World world, Card card, int player) =>
        AppContext.TryGetSwitch(Switch, out bool on) && on
        && (player < 0 || Places.CanAffect(world, player, card));

    private static bool Differ(AbilityEffect part, string payment, string contract) =>
        payment != contract && !Explained(part, payment, contract);

    /// <summary>The differences that are not a disagreement about the rule.</summary>
    /// <remarks>
    /// A side that raises <see cref="RulesNotImplementedException"/> gave no answer, so there is
    /// nothing to compare: the effect tables do not say how completely a deck top or random
    /// cards are taken, and the payment refuses some projections. And rr:cost-arrow-icon has
    /// the cost paid in the order written after its resources are generated, so the payment
    /// asks about healing on the board that paying leaves (damage a resource ability or an
    /// earlier part deals can be healed), while <see cref="AbilityCostContract"/> asks on the
    /// board as it stands.
    /// </remarks>
    private static bool Explained(AbilityEffect part, string payment, string contract) =>
        payment == Refused || contract == Refused || part is AbilityEffect.Heal;

    private static string Answer(Func<bool> ask)
    {
        try
        {
            return ask() ? "payable" : "unpayable";
        }
        catch (RulesNotImplementedException)
        {
            return Refused;
        }
    }
}
