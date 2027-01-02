using System.Globalization;
using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Describes checked arrow costs independently of their post-arrow effects.</summary>
internal static class AbilityCostDescription
{
    /// <summary>Describes an ability's cost, using a macro's caption for any part a captioned macro wrote.</summary>
    internal static string? Summary(World world, Card source, int player, CompiledCardAbility ability, AbilityProgram program) =>
        Summary(world, source, player, ability.Cost,
            path => program.ExpansionAt(ability.Address.Card, ability.Address.Ability, path)?.Caption, "cost");

    private static string? Summary(
        World world, Card source, int player, ImmutableArray<AbilityEffect> cost, Func<string, string?> caption, string path)
    {
        if (cost.IsEmpty) return null;
        if (cost is [var only]) return Part(world, source, player, only, caption(path));
        if (caption(path) is { } captioned) return captioned;
        string[] parts = [.. cost.Select((step, index) => Part(world, source, player, step,
                caption($"{path}/and/{index.ToString(CultureInfo.InvariantCulture)}")))
            .Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!)];
        return parts.Length == 0 ? null : string.Join("; ", parts);
    }

    private static string? Part(World world, Card source, int player, AbilityEffect cost, string? captioned)
    {
        if (captioned is not null) return captioned;
        if (cost is AbilityCostEffect.InvocationTop) return AbilityInvocationDescription.Cost(world, player);
        // Resource amounts and canonical symbols are already offered in
        // CostOptions. This contract supplies the other mandatory commitments.
        if (cost is AbilityEffect.Spend { DistinctTypes: true } spend)
            return $"Spend {Number(AbilitySpendOption.Amount(spend))} resources of different types";
        if (cost is AbilityEffect.Spend or AbilityCostEffect.SpendChosen) return null;
        return Bound(world, source, player, cost) ?? Chosen(cost);
    }

    private static string? Bound(World world, Card source, int player, AbilityEffect cost) => cost switch
    {
        AbilityEffect.CardAction { Selection: AbilityCardSelection.AtRandom } => null,
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust, Selection: var card } => $"Exhaust {Name(world, source, player, card)}",
        AbilityEffect.CardAction { Selection: var card } => $"Discard {Name(world, source, player, card)}",
        AbilityEffect.MoveCard move => $"Return {Name(world, source, player, move.Cards)} to its owner's hand",
        AbilityEffect.DiscardTop discard => $"Discard {AbilityCostShape.Count(discard.Count)} from the top of "
            + (discard.From == AbilitySearchArea.YourDeck ? "your deck" : "the encounter deck"),
        AbilityCostEffect.DiscardUntilMinionEngaged => "Discard encounter cards until a minion is discarded; put it into play engaged with you",
        AbilityCostEffect.DealEncounterToYou => "Deal yourself a facedown encounter card",
        AbilityEffect.PlaceThreat threat => $"Place {Number(AbilityCostShape.Amount(threat.Amount))} threat on the main scheme",
        AbilityCostEffect.ConsumeCampaignCard consume => $"Discard {Name(world, source, player, consume.Card)} and remove it from the campaign",
        AbilityCounterEffect.RemoveCounters counters =>
            (counters.Every ? $"Remove each {Counter(counters.Counter)} counter "
                : $"Remove {Number(AbilityCostShape.Amount(counters.Count))} {Counter(counters.Counter)} counter{Plural(AbilityCostShape.Amount(counters.Count))} ")
                + $"from {Name(world, source, player, counters.Card)}",
        AbilityCostEffect.RemoveChosenCounters counters =>
            $"Remove {Range(counters.Count)} {Counter(counters.Counter)} counters from {Name(world, source, player, counters.Card)}",
        AbilityEffect.Heal heal => $"Heal {Number(AbilityCostShape.Amount(heal.Amount))} damage from {Name(world, source, player, heal.Card)}",
        AbilityEffect.Damage damage => Damage(world, source, player, damage),
        _ => null,
    };

    private static string Chosen(AbilityEffect cost) => cost switch
    {
        AbilityEffect.CardAction action => $"Discard {AbilityCostShape.RandomDiscards(action)} card(s) at random from your hand",
        AbilityCostEffect.ChooseCards { Discards: true, Filter.Resource: { } printed } =>
            $"Discard a card with a printed {AbilityValuePhrase.Resource(printed)} resource from your hand",
        AbilityCostEffect.ChooseCards { Discards: true, Filter.Classes: [var printed] } =>
            $"Discard a {CardClassification.Describe(printed)} card from your hand",
        AbilityCostEffect.ChooseCards { Discards: true } discard => $"Discard {Range(discard.Count)} {(discard.Count is AbilityCostRange.Exact { Count: 1 } ? "card" : "cards")} from your hand",
        AbilityCostEffect.ChooseCards { ChoosesScheme: true } => "Choose one scheme before paying for the thwart",
        AbilityCostEffect.ChooseCards { Effect: null } choice => $"Choose one {choice.Filter.Trait} card in your discard pile",
        AbilityCostEffect.ChooseCards exhaust => $"Exhaust {Range(exhaust.Count)} {exhaust.Filter.Trait + (exhaust.Filter.Trait is null ? "" : " ")}{Relation(exhaust.Filter)}",
        _ => throw new RulesNotImplementedException($"Cost description for {cost.GetType().Name}"),
    };

    private static string Damage(World world, Card source, int player, AbilityEffect.Damage damage) =>
        damage.Taken
            ? $"{Name(world, source, player, damage.Cards)} must take all {Number(AbilityCostShape.Amount(damage.Amount))} damage to pay"
            : $"Deal {Number(AbilityCostShape.Amount(damage.Amount))} damage to {Name(world, source, player, damage.Cards)} as a cost";

    // A titled card is named by the title its cost prints; this card and your identity by their own.
    private static string Name(World world, Card source, int player, AbilityCardSelection card) =>
        AbilityCostShape.Title(card) ?? world.Facts.Title((AbilityCostShape.IsYou(card) ? world.Seats[player].IdentityCard : source).FaceId);

    private static string Range(AbilityCostRange range) => range switch
    {
        AbilityCostRange.Exact exact => exact.Count.ToString(CultureInfo.InvariantCulture),
        AbilityCostRange.UpTo upTo => $"1–{upTo.Count.ToString(CultureInfo.InvariantCulture)}",
        AbilityCostRange.Any => "one or more",
        _ => throw new RulesNotImplementedException($"Cost range description for {range.GetType().Name}"),
    };

    private static string Relation(AbilityCardFilter filter) =>
        (filter with { Trait = null }) switch
        {
            { SelectsUpgradesOnYourHero: true } => "upgrades attached to your hero",
            { SelectsCharactersYouControl: true } => "characters you control",
            { SelectsAlliesYouControl: true } => "allies you control",
            _ => throw new RulesNotImplementedException("Cost relation description for this select"),
        };

    private static string Counter(string counter) => counter == "allPurpose" ? "all-purpose" : counter;
    private static string Plural(long count) => count == 1 ? string.Empty : "s";
    private static string Number(long number) => number.ToString(CultureInfo.InvariantCulture);
}
