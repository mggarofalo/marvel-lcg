using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Checks an event body against feasible declared resource receipts before costs commit.</summary>
internal static class AbilityPaymentReceiptAdmission
{
    internal static AbilityAdmissionResult? Admit(CompiledCardAbility ability,
        AbilityAdmissionContext context, IReadOnlyList<int>? selected, ScopedCardCostReduction? reduction = null,
        long? number = null)
    {
        if (AbilityChosenCounters.Part(ability.Cost) is not null)
            return AbilityChosenCounters.Admit(ability, context,
                (numbered, at) => Admit(numbered, at, selected, reduction), number);
        if (ability.Cost is [AbilityCostEffect.SpendChosen])
            return AdmitEnergy(ability, context, selected, reduction);
        if (!Applies(ability, context))
            return AbilityDiscardReceiptAdmission.Admit(ability, context, selected);
        var price = AbilityPaymentPricing.CombinedPrice(context.World, context.Source,
            context.Query.Player, ability, context.ResourceAbilities, reduction)!;
        int cost = int.Parse(price.Cost, System.Globalization.CultureInfo.InvariantCulture);
        string generated = string.Concat(price.Generators.Select(source => source.PossibleResources));
        foreach (string receipt in Receipts(generated, cost))
        {
            if (!Resources.PaysDeclared(receipt, cost, string.Concat(price.Rule ?? []))) continue;
            var receiptPrice = price with { Rule = [receipt] };
            if (ResourcePayment.Allocate(receiptPrice, price.Generators.Select(source => source.Effect).ToArray()) is null)
                continue;
            var result = AbilityDiscardReceiptAdmission.Admit(ability, WithReceipt(context, receipt), selected);
            if (result is not null) return result;
        }
        return null;
    }

    /// <summary>Whether the effect is admitted by asking each payment the cost's own choice allows.</summary>
    /// <remarks>
    /// rr:cost.6: a cost that defines a number, or chooses what it exhausts, is paid only with a
    /// choice under which the effect can be initiated.
    /// </remarks>
    internal static bool AdmitsByPayment(ImmutableArray<AbilityEffect> cost) =>
        cost is [AbilityCostEffect.SpendChosen or AbilityCostEffect.ChooseCards { Exhausts: true }]
        || AbilityChosenCounters.Part(cost) is not null;

    /// <summary>
    /// The resource declarations that every admitted receipt of this event shares
    /// beyond its printed requirement, or empty when every payable receipt admits it.
    /// </summary>
    /// <remarks>
    /// rr:event.3 and rr:cost.6 make target availability part of whether the cost
    /// may be paid, so when the declared resources decide whether the event has an
    /// effect, the offer carries that requirement instead of accepting a payment
    /// that leaves the event nothing to do. Engine choice: only a requirement that
    /// every admitted receipt shares is projected; receipts admitted in disjoint
    /// ways leave the offer unchanged. An admission made before any receipt is
    /// known preflights every branch a payment can switch, so when it succeeds no
    /// declaration can be refused. Otherwise expression evaluation reads a receipt
    /// only through which queried resource types it contains, so admission is
    /// decided once per such signature rather than once per receipt.
    /// </remarks>
    internal static string RequiredDeclarations(CompiledCardAbility ability, AbilityAdmissionContext context)
    {
        if (!DeclarationsCanBeRefused(ability, context)) return string.Empty;
        var price = AbilityPaymentPricing.CombinedPrice(context.World, context.Source,
            context.Query.Player, ability, context.ResourceAbilities)!;
        int cost = int.Parse(price.Cost, System.Globalization.CultureInfo.InvariantCulture);
        string printed = string.Concat(price.Rule ?? []);
        string generated = string.Concat(price.Generators.Select(source => source.PossibleResources));
        string[] declared = [.. Receipts(generated, cost).Where(receipt => Resources.PaysDeclared(receipt, cost, printed))];
        var admits = SignatureAdmission(ability, context);
        if (declared.All(admits)) return string.Empty;
        string? shared = null;
        bool refused = false;
        foreach (string receipt in declared.Where(receipt => Payable(price, receipt)))
        {
            if (!admits(receipt)) refused = true;
            else shared = shared is null ? receipt : Shared(shared, receipt);
        }
        return refused && shared is not null ? Without(shared, printed) : string.Empty;
    }

    private static bool DeclarationsCanBeRefused(CompiledCardAbility ability, AbilityAdmissionContext context) =>
        ability.Cost is not [AbilityCostEffect.SpendChosen] && Applies(ability, context)
        && AbilityDiscardReceiptAdmission.Admit(ability, context, null) is null;

    private static Func<string, bool> SignatureAdmission(CompiledCardAbility ability, AbilityAdmissionContext context)
    {
        char[] queried = [.. AbilityEffectStructure.PaidResourceQueries(ability.Effect).Distinct().Order()];
        var decided = new Dictionary<string, bool>(StringComparer.Ordinal);
        return receipt =>
        {
            string signature = string.Concat(queried.Where(receipt.Contains));
            if (!decided.TryGetValue(signature, out bool admitted))
                decided[signature] = admitted =
                    AbilityDiscardReceiptAdmission.Admit(ability, WithReceipt(context, receipt), null) is not null;
            return admitted;
        };
    }

    private static bool Payable(CostOption price, string receipt) =>
        ResourcePayment.Allocate(price with { Rule = [receipt] },
            price.Generators.Select(source => source.Effect).ToArray()) is not null;

    private static string Shared(string left, string right)
    {
        var remaining = right.ToList();
        return string.Concat(left.Where(remaining.Remove));
    }

    private static string Without(string receipt, string printed)
    {
        var remaining = receipt.ToList();
        foreach (char type in printed) remaining.Remove(type);
        return string.Concat(remaining);
    }

    internal static void Validate(CompiledCardAbility ability, AbilityAdmissionContext context, string receipt, long? energy = null)
    {
        if (ability.Labels.Length > 0 && LabeledAbilities.WouldBeCancelled(
                context.World, context.World.Facts, AbilityCardQueries.Resolver(context.Query),
                context.Source, ability.Labels)) return;
        if ((Applies(ability, context) || energy is not null)
            && AbilityDiscardReceiptAdmission.Admit(ability,
                WithReceipt(energy is { } x ? WithEnergy(context, x) : context, receipt), null) is null)
            throw new RulesNotImplementedException("the selected event payment has no valid effect target");
    }

    private static AbilityAdmissionResult? AdmitEnergy(CompiledCardAbility ability,
        AbilityAdmissionContext context, IReadOnlyList<int>? selected, ScopedCardCostReduction? reduction)
    {
        var price = AbilityPaymentPricing.CombinedPrice(context.World, context.Source,
            context.Query.Player, ability, context.ResourceAbilities, reduction)!;
        var request = price.VariableRequests.Single();
        int[] sources = [.. price.Generators.Select(source => source.Effect)];
        foreach (long x in EnergyValues(request))
        {
            var values = new Dictionary<string, long> { ["X"] = x };
            // The same component allocation used by payment prevents counting one
            // icon toward both the adjusted printed price and the energy cost.
            if (ResourcePayment.Allocate(price, sources, values) is null) continue;
            var future = WithEnergy(context, x);
            if (!AbilityEffectStructure.PaidResourceQueries(ability.Effect).Any())
            {
                if (AbilityDiscardReceiptAdmission.Admit(ability, future, selected) is { } result)
                    return result;
                continue;
            }
            int amount = checked((int)price.ResourceCosts.Sum(component =>
                ResourcePayment.Amount(component.Cost, values)!.Value));
            string required = string.Concat(price.ResourceCosts.Select(component =>
                ResourcePayment.RequiredResources(component, values)));
            string generated = string.Concat(price.Generators.Select(source => source.Generates));
            foreach (string receipt in Receipts(generated, amount))
            {
                // These are declarations: a wild declared as wild cannot also be energy.
                if (!Resources.PaysDeclared(receipt, amount, required)) continue;
                if (AbilityDiscardReceiptAdmission.Admit(ability, WithReceipt(future, receipt), selected)
                    is { } result) return result;
            }
        }
        return null;
    }

    private static IEnumerable<long> EnergyValues(VariableRequest request)
    {
        for (long x = request.Min; x <= request.Max; x++) yield return x;
    }

    private static AbilityAdmissionContext WithEnergy(AbilityAdmissionContext context, long energy) =>
        context with { Expressions = context.Expressions with
            { Results = context.Expressions.Results.SetItem("energy", energy) } };

    private static bool Applies(CompiledCardAbility ability, AbilityAdmissionContext context) =>
        ability.Cost.IsEmpty && EffectiveCards.Kind(context.Source, context.World.Facts) == CardKind.Event
        && AbilityEffectStructure.PaidResourceQueries(ability.Effect).Any();

    private static AbilityAdmissionContext WithReceipt(AbilityAdmissionContext context, string receipt) =>
        context with
        {
            Expressions = context.Expressions with { Payment = receipt },
            Reachability = context.Reachability with { PaymentReceiptKnown = true },
        };

    // Engine choice: enumerate distinct resource multisets, not source subsets.
    // Unused icons model overpayment; wild declarations are explicit resource types.
    private static IEnumerable<string> Receipts(string generated, int cost)
    {
        var receipts = new HashSet<string>(StringComparer.Ordinal) { string.Empty };
        foreach (char icon in generated)
        {
            var next = new HashSet<string>(receipts, StringComparer.Ordinal);
            foreach (string receipt in receipts.Where(value => value.Length < cost))
                foreach (char type in icon == Resources.Wild ? Resources.Types : [icon])
                    next.Add(new string((receipt + type).Order().ToArray()));
            receipts = next;
        }
        return receipts.Where(receipt => receipt.Length == cost).Order(StringComparer.Ordinal);
    }
}
