using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Settles the order in which one instruction's cards are discarded from play while an interrupt waits.</summary>
/// <remarks>
/// <para>
/// <c>rr:discard.3</c>: "If multiple cards are discarded ... from play by a
/// singular effect, place those cards in the appropriate discard pile in any
/// order." The clause names nobody. The project owner chose who orders: each
/// player orders the cards they control, and the first player orders the
/// encounter cards.
/// </para>
/// <para>
/// Engine choices: nobody is asked unless an interrupt waits for one of the
/// discards and there is more than one card, because only then can the order
/// change what an interrupt does; a player with a single card is not asked; the
/// first player's own cards and the encounter cards are one ordering; and the
/// players' orderings follow one another in player order
/// (<c>rr:in-player-order</c>).
/// </para>
/// </remarks>
internal static class CardDiscardOrder
{
    /// <summary>Engine name of the step in which a player orders an instruction's discards from play.</summary>
    internal const string Ordering = "OrderDiscards";

    internal static bool Needed(World world, IReadOnlyList<PendingDiscard> pendings) =>
        pendings.Count > 1 && pendings.Any(pending => CardDiscarding.Awaited(world, pending));

    internal static PhaseStep Step(World world, CardDiscardOrderOperation operation) =>
        new(operation, world.Agenda.Current?.Round ?? 0, world.Agenda.Current?.Number ?? 0,
            Subject: operation.Pendings[0].Card)
        { OccurrenceId = world.Agenda.nextPlayerActionOccurrence-- };

    internal static Prompt? Apply(World world, PhaseStep step)
    {
        var operation = step.Require<CardDiscardOrderOperation>();
        if (Asked(world, operation) is var (seat, cards)) return Describe(world, seat, cards);
        // Then keeps the steps in the order chosen, ahead of whatever resumes
        // after the instruction. A card that has already left play is in nobody's
        // ordering; it keeps its step, which discards nothing and completes its
        // part of the receipt.
        int[] ordered = [.. Order(world, operation).Select(card => Part(operation, card))];
        foreach (int part in ordered.Concat(Enumerable.Range(0, operation.Pendings.Count).Except(ordered)))
            world.Agenda.Then(CardDiscarding.Step(world, operation.Pendings[part], operation.Completion, part));
        return null;
    }

    internal static void Answer(World world, PhaseStep step, Decision input)
    {
        var operation = step.Require<CardDiscardOrderOperation>();
        if (Asked(world, operation) is not var (_, cards) || input.IsDecline || input.Affordance != cards[0]
            || !Request(cards).Allows(input.Targets))
            throw new RulesNotImplementedException("the discards need an exact ordering of every card the player orders");
        world.Agenda.Then(Step(world, operation with { Chosen = [.. operation.Chosen, .. input.Targets] }));
    }

    // The next player with two or more cards whose places are not yet chosen.
    private static (int Seat, List<int> Cards)? Asked(World world, CardDiscardOrderOperation operation)
    {
        foreach (int seat in world.PlayerOrder)
        {
            var cards = Ordered(world, operation, seat).Where(card => !operation.Chosen.Contains(card)).ToList();
            if (cards.Count > 1) return (seat, cards);
        }
        return null;
    }

    private static IEnumerable<int> Order(World world, CardDiscardOrderOperation operation) =>
        world.PlayerOrder.SelectMany(seat => Ordered(world, operation, seat)
            .OrderBy(card => operation.Chosen.Contains(card) ? operation.Chosen.ToList().IndexOf(card) : int.MaxValue));

    // A discard a nested effect has already replaced or carried out is nobody's to order.
    private static IEnumerable<int> Ordered(World world, CardDiscardOrderOperation operation, int seat) =>
        operation.Pendings.Where(pending => pending.Imminent(world) && Orders(world, pending) == seat)
            .Select(pending => pending.Card);

    private static int Orders(World world, PendingDiscard pending)
    {
        int controller = CardControl.ControllerOf(world, world.Cards[pending.Card]);
        return controller >= 0 && controller < world.Seats.Count && !world.Seats[controller].Eliminated
            ? controller : world.FirstPlayer;
    }

    private static int Part(CardDiscardOrderOperation operation, int card)
    {
        for (int part = 0; part < operation.Pendings.Count; part++)
            if (operation.Pendings[part].Card == card) return part;
        throw new InvalidOperationException("an ordered card is not one of the instruction's discards");
    }

    private static TargetRequest Request(List<int> cards) => new(cards, cards.Count, cards.Count, Rule: "rr:discard.3");

    private static Prompt Describe(World world, int seat, List<int> cards)
    {
        string titles = string.Join(", ", cards.Select(card => EffectiveCards.Title(world.Cards[card], world.Facts)));
        return new Prompt(seat, Question.Order, TimingPriority.Untimed, Ordering,
            "order the cards being discarded from play", false,
            [new Affordance(cards[0], "Order", cards[0], seat, "cards being discarded", Request(cards))
            {
                DisplayLabel = "Choose the order",
                CommitLabel = "Discard in this order",
                Description = "Each card is discarded in turn. An interrupt to one card's discard resolves before that card is discarded.",
            }])
        {
            DisplayQuestion = "In what order are these cards discarded?",
            // rr:discard.3: "place those cards in the appropriate discard pile in any order".
            Description = $"{titles} would be placed into a discard pile from play, and an ability waits for that. "
                + $"{world.Seats[seat].Name} chooses the order in which these cards are discarded.",
            ContextCardIds = cards,
        };
    }
}
