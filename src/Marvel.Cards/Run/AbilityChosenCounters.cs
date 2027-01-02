using System.Collections.Immutable;
using System.Globalization;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>A number of counters the payer chooses while paying a cost.</summary>
/// <remarks>
/// <para>
/// rr:cost.9: "If a cost requires a number of game elements equal to 'any number' or 'up to' a
/// given number, a minimum of one such game element is required to pay the cost." The payer
/// defines the number in the payment decision, as a printed X is defined, and from then on the
/// cost is the removal of exactly that many: <see cref="Numbered(ImmutableArray{AbilityEffect}, long)"/>.
/// Nothing that prices, admits, validates or commits a cost sees a range; each is asked about
/// one number at a time (rr:cost.6, rr:cost.10).
/// </para>
/// <para>
/// The request is named for what is counted, so a client that shows only the name and the range
/// has told the player what the number is. The name is ours.
/// </para>
/// </remarks>
internal static class AbilityChosenCounters
{
    /// <summary>The chosen removal of a cost, or null; the load admits at most one.</summary>
    internal static AbilityCostEffect.RemoveChosenCounters? Part(ImmutableArray<AbilityEffect> cost) =>
        cost.IsDefaultOrEmpty ? null : cost.OfType<AbilityCostEffect.RemoveChosenCounters>().SingleOrDefault();

    /// <summary>The name the payment decision defines the number under.</summary>
    internal static string Name(AbilityCostEffect.RemoveChosenCounters removal) =>
        (removal.Counter == "allPurpose" ? "all-purpose" : removal.Counter) + " counters";

    /// <summary>The numbers the board lets the payer choose, or null when the cost cannot be paid.</summary>
    /// <remarks>
    /// At least one (rr:cost.9), at most the printed ceiling, and never more than the card holds
    /// (rr:cost-arrow-icon: the whole of the chosen count is owed).
    /// </remarks>
    internal static VariableRequest? Payable(World world, Card card, int player, ImmutableArray<AbilityEffect> cost)
    {
        if (Part(cost) is not { } removal
            || AbilityPaymentRules.CostTarget(world, card, player, removal.Card) is not { } holder) return null;
        long held = AbilityExpressionEvaluation.CounterCount(holder.InstanceState, removal.Counter);
        long most = removal.Ceiling is { } ceiling ? Math.Min(ceiling, held) : held;
        return most >= 1 ? new VariableRequest(Name(removal), 1, most) : null;
    }

    /// <summary>The cost once the payer has defined the number: the removal of exactly that many.</summary>
    internal static ImmutableArray<AbilityEffect> Numbered(ImmutableArray<AbilityEffect> cost, long number) =>
        [.. cost.Select(part => part is AbilityCostEffect.RemoveChosenCounters removal ? removal.Of(number) : part)];

    /// <summary>The ability whose cost removes exactly this many.</summary>
    /// <remarks>A copy for pricing, admission and payment. The program's own record still names the ability.</remarks>
    internal static CompiledCardAbility Numbered(CompiledCardAbility ability, long number) =>
        ability with { Cost = Numbered(ability.Cost, number) };

    /// <summary>The number the answer defines, held to what the board lets the payer choose; null for a cost that chooses none.</summary>
    /// <remarks>
    /// rr:cost.10: "A player must be able to pay all of the costs of a card or ability, or none of
    /// them." An answer with no number, or with one outside the range, pays nothing.
    /// </remarks>
    internal static long? Answered(World world, Card card, int player, ImmutableArray<AbilityEffect> cost,
        IReadOnlyDictionary<string, long>? values)
    {
        if (Part(cost) is not { } removal) return null;
        long number = AbilityPaymentValidation.DefinedVariable(values, Name(removal), card);
        if (Payable(world, card, player, cost) is not { } request || !request.Allows(number))
            throw new RulesNotImplementedException(
                $"'{card.FaceId}' removes {number.ToString(CultureInfo.InvariantCulture)} {Name(removal)}, which its cost cannot be paid with");
        return number;
    }

    /// <summary>The ability the answer pays for: its cost numbered by the answer, or itself when it chooses no number.</summary>
    internal static CompiledCardAbility Answered(World world, Card card, int player, CompiledCardAbility ability,
        IReadOnlyDictionary<string, long>? values) =>
        Answered(world, card, player, ability.Cost, values) is { } number ? Numbered(ability, number) : ability;

    /// <summary>The price with the request for the number, when the cost chooses one.</summary>
    /// <remarks>
    /// The number is no resource amount, so it adds nothing to the price: an ability with no
    /// resource cost is offered at a price of zero that carries only the request. That spelling
    /// of "no resources, one number" is ours.
    /// </remarks>
    internal static CostOption? Priced(CostOption? price, World world, Card card, int player, ImmutableArray<AbilityEffect> cost)
    {
        if (Payable(world, card, player, cost) is not { } request) return price;
        price ??= new CostOption(card.ObjectId, "0");
        return price with { Variables = [.. price.VariableRequests, request] };
    }

    /// <summary>Admits the ability under the first number that pays and leaves its effect something to do.</summary>
    /// <remarks>
    /// rr:cost.6 and rr:target.2: a cost is paid only for an ability that can be initiated. Each
    /// number is asked as the fixed removal it would be, with <c>removed</c> already that number,
    /// so a card leaving play on its last counter and an effect that counts what was removed are
    /// both judged as they will resolve. <paramref name="only"/> asks one number: the answered one.
    /// </remarks>
    internal static AbilityAdmissionResult? Admit(CompiledCardAbility ability, AbilityAdmissionContext context,
        Func<CompiledCardAbility, AbilityAdmissionContext, AbilityAdmissionResult?> admit, long? only = null)
    {
        foreach (long number in Numbers(context.World, context.Source, context.Query.Player, ability.Cost, only))
        {
            var numbered = Numbered(ability, number);
            if (!AbilityPaymentRules.CounterCostsPayable(context.World, context.Source, context.Query.Player, numbered.Cost)) continue;
            if (admit(numbered, Numbered(context, numbered.Cost)) is { } result) return result;
        }
        return null;
    }

    /// <summary>The least and greatest number under which the ability is admitted, or null when none is.</summary>
    /// <remarks>
    /// The offer carries this range. Nothing shows the numbers between admit as well, so the
    /// answered number is admitted again before anything is paid.
    /// </remarks>
    internal static VariableRequest? Admitted(CompiledCardAbility ability, AbilityAdmissionContext context,
        Func<CompiledCardAbility, AbilityAdmissionContext, AbilityAdmissionResult?> admit)
    {
        if (Payable(context.World, context.Source, context.Query.Player, ability.Cost) is not { } request) return null;
        long[] admitted = [.. Numbers(context.World, context.Source, context.Query.Player, ability.Cost, null)
            .Where(number => Admit(ability, context, admit, number) is not null)];
        return admitted.Length == 0 ? null : request with { Min = admitted[0], Max = admitted[^1] };
    }

    private static IEnumerable<long> Numbers(World world, Card card, int player, ImmutableArray<AbilityEffect> cost, long? only)
    {
        if (Payable(world, card, player, cost) is not { } request) yield break;
        for (long number = request.Min; number <= request.Max; number++)
            if (only is null || only == number) yield return number;
    }

    private static AbilityAdmissionContext Numbered(AbilityAdmissionContext context, ImmutableArray<AbilityEffect> cost) =>
        AbilityTallies.BeforePayment(context.WithReachability(context.Reachability with { PaymentCost = cost }), cost);
}
