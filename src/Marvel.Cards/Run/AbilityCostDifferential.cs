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
            var part = ability.CostParts[index];
            var paid = parts[index];
            ObserveChoice(world, card, player, (ability.Card, index), (paid, part));
            if (!Answers(part)) continue;
            string payment = Answer(() => AbilityPaymentRules.Payable(world, card, player, paid, program, resources, cost));
            var context = AbilityCostContract.Context(world, card, player, program, resources);
            string contract = Answer(() => paid is AbilityCost.Heal heal
                ? new AbilityHealingCostAvailability(world, card, player, program, resources)
                {
                    HealResolves = (step, board) => ReferenceEquals(step, heal) ? AbilityCostContract.Payable(part, context, board) : null,
                }.CanPay(heal, completeCost: cost)
                : AbilityCostContract.Payable(part, context));
            if (Differ(payment, contract))
                throw new InvalidOperationException(
                    $"'{ability.Card}' cost part {index} ({part.OperationName()}): the payment says {payment} and the effect contract says {contract}");
        }
    }

    // The cards a choice made while paying is asked among, held to the cards its select holds.
    private static void ObserveChoice(
        World world, Card card, int player, (string Card, int Index) at, (AbilityCost Paid, AbilityEffect Record) part)
    {
        if (part.Record is not AbilityCostEffect.ChooseCards choice || player < 0) return;
        string asked = Cards(() => AbilityCostSelection.Ask(world, card, player, part.Paid)!.Legal);
        string among = Cards(() => [.. AbilityCostSelection.Candidates(world, card, player, choice).Select(candidate => candidate.ObjectId)]);
        if (Differ(asked, among))
            throw new InvalidOperationException(
                $"'{at.Card}' cost part {at.Index} (chooseCard): the payment asks among [{asked}] and the select holds [{among}]");
    }

    // The records the effect tables answer for. A price is allocated across the whole payment,
    // and a word only a cost uses is a procedure of the payment; neither is asked of a table.
    private static bool Answers(AbilityEffect part) =>
        part is AbilityCostEffect.ChooseCards or not (AbilityCostEffect or AbilityEffect.Spend);

    private static string Cards(Func<IReadOnlyList<int>> ask)
    {
        try
        {
            return string.Join(",", ask());
        }
        catch (RulesNotImplementedException)
        {
            return Refused;
        }
    }

    // pack:mc11:areas: a card in one game area does not affect another. The payment is asked
    // before the offer's other conditions rule such a card out, so that is not an offer.
    private static bool Compares(World world, Card card, int player) =>
        AppContext.TryGetSwitch(Switch, out bool on) && on
        && (player < 0 || Places.CanAffect(world, player, card));

    private static bool Differ(string payment, string contract) =>
        payment != contract && !Explained(payment, contract);

    /// <summary>The differences that are not a disagreement about the rule.</summary>
    /// <remarks>
    /// A side that raises <see cref="RulesNotImplementedException"/> gave no answer, so there is
    /// nothing to compare. A heal part is asked on each board the payment projects
    /// (rr:cost-arrow-icon: the cost is paid after its resources are generated, in the order
    /// written), so the payment's own count and the effect record are asked the same question.
    /// </remarks>
    private static bool Explained(string payment, string contract) =>
        payment == Refused || contract == Refused;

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
