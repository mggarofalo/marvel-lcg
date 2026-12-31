using System.Globalization;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;

namespace Marvel.Cards.Run;

/// <summary>Spending resources as an option of a choice: what can be paid, and what must be.</summary>
/// <remarks>
/// <para>
/// rr:choose-option.2.1: a player card's option cannot be chosen when it would "Have a cost the
/// player cannot pay." Ruling 83a89ecd98c0099b says as much of an encounter card: "you must
/// choose an option that you can fulfill". So the option is legal when the whole price can be
/// paid from what the resolving player can generate (rr:cost.3: "a player spends resources that
/// they generate by discarding cards from their hand or by using "Resource" card abilities").
/// </para>
/// <para>
/// Ruling 304a4798e0b453b4: on an encounter card a player "must choose the option they can fully
/// resolve; if there isn't one, they must choose what they can most fully resolve". Ruling
/// 83a89ecd98c0099b says what that means for a price: "you must do as much as you can, which
/// typically means discarding one or two different resource icons from your hand." So when no
/// option of an encounter card's choice is legal, a spend of which something can be paid is
/// offered at the largest part of its price that can be paid. That only a spend is offered in
/// part, and that among several largest parts the first in written order is charged, is ours.
/// </para>
/// </remarks>
internal static class AbilitySpendOption
{
    /// <summary>What the option is called; a client draws the resources from the offered cost. The wording is ours.</summary>
    internal const string Label = "Spend resources";

    /// <summary>Whether the whole price can be paid.</summary>
    internal static bool CanSpend(AbilityEffect node, AbilityAdmissionScope cast) =>
        node is AbilityEffect.Spend { PrintedOnly: false, DistinctTypes: false } spend
            ? Pays(Generated(cast.World, cast.Player, cast.Context.ResourceAbilities, cast.Source), spend)
            : throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' offers a price of printed or different resource types as an option; such a price is paid only before the arrow");

    /// <summary>The price charged for a spend option now, or null when the option is not offered.</summary>
    /// <remarks>The whole price when the option is legal; a part of it only as <see cref="Fallback"/> says.</remarks>
    internal static AbilityEffect.Spend? Price(AbilityStructuralContext context, AbilityEffect.Choose choice, int option)
    {
        if (choice.Options[option] is not AbilityEffect.Spend spend) return null;
        return IsOptionLegal(spend, context.Admission()) ? spend
            : Fallback(context, choice).Where(part => part.Option == option).Select(part => part.Price).FirstOrDefault();
    }

    /// <summary>The spends an encounter card's choice offers in part, when none of its options is legal.</summary>
    internal static IReadOnlyList<(int Option, AbilityEffect.Spend Price)> Fallback(
        AbilityStructuralContext context, AbilityEffect.Choose choice)
    {
        var world = context.Expressions.World;
        if (AbilityCardQueries.IsPlayerCard(world.Facts, context.Expressions.Source)
            || !choice.Options.Any(option => option is AbilityEffect.Spend)
            || choice.Options.Any(option => IsOptionLegal(option, context.Admission()))) return [];
        string generated = Generated(world, context.Player, context.ResourceAbilities, context.Expressions.Source);
        return [.. choice.Options.Select((option, index) => (Option: index,
                Price: option is AbilityEffect.Spend spend ? Largest(generated, spend) : null))
            .Where(part => part.Price is not null).Select(part => (part.Option, part.Price!))];
    }

    /// <summary>The price as the prompt offers it, with the sources that can pay it.</summary>
    internal static CostOption Cost(AbilityStructuralContext context, AbilityEffect.Spend price)
    {
        var world = context.Expressions.World;
        var source = context.Expressions.Source;
        return new CostOption(source.ObjectId, Amount(price).ToString(CultureInfo.InvariantCulture),
            price.Resources.Length == 0 ? [] : [price.Resources],
            Sources: Sources(world, context.Player, context.ResourceAbilities, source));
    }

    internal static int Amount(AbilityEffect.Spend price) => checked(price.Resources.Length + price.Generic);

    /// <summary>The largest part of the price that can be paid, or null when none of it can.</summary>
    internal static AbilityEffect.Spend? Largest(string generated, AbilityEffect.Spend spend)
    {
        if (spend.Resources.Length > 0 && spend.Generic > 0)
            throw new RulesNotImplementedException("part of a price of both named types and a number of any type");
        for (int count = spend.Generic - 1; count > 0; count--)
        {
            if (Resources.Pays(generated, count)) return spend with { Generic = count };
        }
        for (int size = spend.Resources.Length - 1; size > 0; size--)
        {
            foreach (string part in Parts(spend.Resources, size))
            {
                if (Resources.Pays(generated, size, part)) return spend with { Resources = part };
            }
        }
        return null;
    }

    // Each way to keep this many of the written types, in written order.
    private static IEnumerable<string> Parts(string written, int size) =>
        Enumerable.Range(0, 1 << written.Length)
            .Where(mask => System.Numerics.BitOperations.PopCount((uint)mask) == size)
            .Select(mask => new string([.. written.Where((_, index) => (mask & (1 << index)) != 0)]))
            .OrderBy(part => Order(written, part), StringComparer.Ordinal).Distinct();

    // Parts that keep earlier written types sort first.
    private static string Order(string written, string part)
    {
        var kept = new List<char>(part);
        return new string([.. written.Select(type => kept.Remove(type) ? '0' : '1')]);
    }

    private static bool Pays(string generated, AbilityEffect.Spend spend) =>
        Resources.Pays(generated, Amount(spend), spend.Resources);

    private static string Generated(World world, int player, IResourceCardAbilities abilities, Card source) =>
        string.Concat(Sources(world, player, abilities, source).SelectMany(generator => generator.Generates));

    private static IReadOnlyList<ResourceSource> Sources(World world, int player, IResourceCardAbilities abilities, Card source) =>
        CardPayment.Generators(world, world.Facts, world.Seats[player], abilities, abilitySource: source);
}
