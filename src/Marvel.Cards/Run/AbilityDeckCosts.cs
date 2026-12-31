using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Prices and commits exact deck movement, and other costs that ask nothing, before the post-arrow effect.</summary>
internal static class AbilityDeckCosts
{
    internal static bool CanPayTogether(World world, int player, IReadOnlyList<AbilityEffect> steps)
    {
        int encounter = steps.OfType<AbilityCostEffect.DealEncounterToYou>().Count();
        foreach (var group in steps.OfType<AbilityEffect.DiscardTop>().GroupBy(cost => cost.From))
        {
            int count = group.Sum(cost => AbilityCostShape.Count(cost.Count));
            if (group.Key == AbilitySearchArea.EncounterDeck) encounter += count;
            else if (!CanDiscard(world, player, group.Key, count)) return false;
        }
        return encounter == 0 || encounter <= EncounterAvailable(world);
    }

    internal static int EncounterAvailable(World world)
    {
        int count = world.Areas.FirstOrDefault(area => area.Type == DeckType.EncounterDeck)?.Cards.Count ?? 0;
        return count > 0 ? count
            : world.Areas.FirstOrDefault(area => area.Type == DeckType.EncounterDiscardPile)?.Cards.Count ?? 0;
    }

    /// <summary>Whether the deck holds the cards a deck-top discard takes.</summary>
    /// <remarks>
    /// rr:cost-arrow-icon: text before the arrow "must be paid and/or resolved in full", so a
    /// deck that cannot supply every card does not pay. This is the payment's own answer: the
    /// effect tables do not say what resolving a deck-top discard in full is.
    /// </remarks>
    internal static bool CanDiscard(World world, int player, AbilityEffect.DiscardTop cost) =>
        CanDiscard(world, player, cost.From, AbilityCostShape.Count(cost.Count));

    private static bool CanDiscard(World world, int player, AbilitySearchArea from, int count) =>
        from switch
        {
            AbilitySearchArea.EncounterDeck => EncounterAvailable(world) >= count,
            AbilitySearchArea.YourDeck => player >= 0 && world.Seats[player].Deck.Cards.Count >= count,
            _ => throw new InvalidOperationException("Unknown deck discard cost area"),
        };

    internal static IReadOnlyList<Card> Pay(World world, Card source, int player, AbilityEffect cost,
        string trigger, List<GameEvent> events)
    {
        if (cost is AbilityEffect.PlaceThreat threat)
        {
            AbilityThreatCost.Pay(world, source, threat, trigger, events);
            return [];
        }
        if (cost is AbilityEffect.DiscardTop discard)
        {
            // rr:cost-arrow-icon: text before the arrow "must be paid and/or resolved in full".
            if (!CanDiscard(world, player, discard))
                throw new RulesNotImplementedException("deck cannot pay its complete discard cost");
            return discard.From == AbilitySearchArea.EncounterDeck
                ? EncounterDeck.DiscardTop(world, AbilityCostShape.Count(discard.Count), trigger, events)
                : PlayerDeck.DiscardTop(world, player, AbilityCostShape.Count(discard.Count), trigger, events);
        }
        if (cost is not AbilityCostEffect.DealEncounterToYou)
            throw new InvalidOperationException("Unknown deck cost instruction");
        if (player < 0 || EncounterAvailable(world) == 0)
            throw new RulesNotImplementedException("no encounter card is available to pay the cost");
        Deal.EncounterCard(world, player, trigger, events);
        return [];
    }
}
