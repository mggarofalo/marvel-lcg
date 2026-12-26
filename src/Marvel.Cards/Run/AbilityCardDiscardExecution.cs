using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityCardStateExecution;

namespace Marvel.Cards.Run;

/// <summary>Executes one explicit multi-card discard instruction and records its receipt.</summary>
internal static class AbilityCardDiscardExecution
{
    // Each card is discarded before the next is taken, so a random draw sees the hand that
    // remains (docs/rng-contract.md). The receipt of each hand or deck the cards left is
    // completed as the take moves on; that grouping is ours. Discard.Card applies an
    // emptied player deck's rule itself (rr:player-deck.1).
    internal static void DiscardTaken(AbilityCardSelection cards, AbilityCardStateContext context)
    {
        long discarded = 0; var types = new SortedSet<char>();
        int start = context.Events.Count;
        Area? from = null;
        foreach (var card in AbilityTakenCardsExecution.Take(cards, each: false, context.Expressions, context.Trigger, context.Events))
        {
            if (from is not null && !ReferenceEquals(card.Area, from))
            {
                ActivityBatches.Complete(context.Events, start, "Discard", from.PlayArea.Player);
                start = context.Events.Count;
            }
            from = card.Area;
            types.UnionWith(Resources.GeneratedBy(card.FaceId, context.World.Facts));
            Rules.Play.Discard.Card(context.World, card, context.Trigger, context.Events);
            context.Result.Discarded.Add(card);
            discarded++;
        }
        if (from is not null) ActivityBatches.Complete(context.Events, start, "Discard", from.PlayArea.Player);
        context.Result.Values["discarded"] = discarded; context.Result.Values["resourceTypes"] = types.Count;
    }

    internal static void DiscardTop(AbilityEffect.DiscardTop discard, AbilityCardStateContext context)
    {
        // One instruction fixes its quantity before any deck changes or reset work.
        long count = Amount(discard.Count, context);
        if (discard.Players is null && discard.From == AbilitySearchArea.EncounterDeck)
        {
            context.Result.Discarded.AddRange(EncounterDeck.DiscardTop(
                context.World, count, context.Trigger, context.Events));
            return;
        }
        IEnumerable<Area> decks = discard.Players is { } players
            ? Players(players, context).Select(player => context.World.Seats[player].Deck)
            : [Area(discard.From, context)];
        foreach (var deck in decks)
        {
            if (deck.Type == DeckType.PlayerDeck && deck.PlayArea.IsPlayers)
            {
                context.Result.Discarded.AddRange(PlayerDeck.DiscardTop(
                    context.World, deck.PlayArea.Player, count, context.Trigger, context.Events));
                continue;
            }
            throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' discards from unsupported deck {deck.Type}");
        }
    }

    internal static void DiscardHandWithResource(AbilityEffect.DiscardHandWithResource discard, AbilityCardStateContext context) =>
        DiscardHandWhere(card => Resources.GeneratedBy(card.FaceId, context.World.Facts).Contains(discard.Resource), context);

    internal static void DiscardHandOfKind(AbilityEffect.DiscardHandOfKind discard, AbilityCardStateContext context) =>
        DiscardHandWhere(card => context.World.Facts.Kind(card.FaceId) == discard.Kind, context);

    private static void DiscardHandWhere(Func<Card, bool> matches, AbilityCardStateContext context)
    {
        int start = context.Events.Count;
        foreach (var card in context.World.Seats[context.Player].Hand.Cards.Where(matches).ToList())
        { Rules.Play.Discard.Card(context.World, card, context.Trigger, context.Events); context.Result.Discarded.Add(card); }
        ActivityBatches.Complete(context.Events, start, "Discard", context.Player);
        // `result.discarded` is resolution evidence: cards discarded by an
        // earlier node remain visible to later nodes. The owner sees that
        // immutable prior evidence through its expression context and adds
        // only this operation's new discards.
        context.Result.Values["discarded"] = context.Expressions.Discarded.Length
            + context.Result.Discarded.Count;
    }
}
