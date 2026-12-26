using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Takes a deck's top card or random hand cards: the one place such a card is read or the seeded stream drawn.</summary>
internal static class AbilityTakenCardsExecution
{
    /// <summary>Takes the top card of <paramref name="deck"/> by that deck's own rule.</summary>
    /// <remarks>
    /// <c>rr:encounter-deck.1</c>: "If the encounter deck is empty, the encounter discard
    /// pile is immediately shuffled to create a new encounter deck." An encounter deck's
    /// take applies that rule before the card is seen. A player deck resets once the
    /// card has left it (<see cref="Settle"/>), so its take leaves the card in place.
    /// </remarks>
    internal static Card? TakeTop(AbilityDeck deck, AbilityDeckAndRevealContext context) => deck switch
    {
        AbilityDeck.Yours => context.World.Seats[context.Player].Deck.Cards is [.., var top] ? top : null,
        AbilityDeck.Encounter => EncounterDeck.TakeTop(context.World, context.Trigger, context.Events),
        AbilityDeck.Auxiliary auxiliary => AuxiliaryDeck.TakeTop(
            context.World, auxiliary.Kind, context.Trigger, context.Events),
        AbilityDeck.VillainDeckOf villain => Find(villain.Villain, context) is { } card
            ? EncounterDeck.TakeTopFromVillain(context.World, card, context.Trigger, context.Events) : null,
        _ => throw new InvalidOperationException("Unknown compiled revealed deck"),
    };

    /// <summary>The cards a <c>moveCard</c> moves, each taken when the move is ready for it.</summary>
    internal static IEnumerable<Card> Take(AbilityEffect.MoveCard move, AbilityDeckAndRevealContext context) => move.Cards switch
    {
        AbilityCardSelection.TopOf top => TakeTop(top.Deck, context) is { } card ? [card] : [],
        AbilityCardSelection.AtRandom random => Random(random, context),
        _ when move.Each => Read(context, selectors => selectors.Every(move.Cards)),
        _ => Find(move.Cards, context) is { } card ? [card] : [],
    };

    /// <summary>Applies the empty-deck rule of the player deck a moved card left.</summary>
    /// <remarks><c>rr:player-deck.1</c>: "If a player deck empties, the player shuffles their discard pile to make a new deck."</remarks>
    internal static void Settle(AbilityCardSelection cards, AbilityDeckAndRevealContext context)
    {
        if (cards is AbilityCardSelection.TopOf { Deck: AbilityDeck.Yours })
            PlayerDeck.Reset(context.World, context.Player, context.Events);
    }

    // Each draw is Choice over the hand's cards not yet taken, in their current order,
    // player by player; a card is drawn only when the move is ready for it.
    private static IEnumerable<Card> Random(AbilityCardSelection.AtRandom random, AbilityDeckAndRevealContext context)
    {
        var evaluation = new AbilityExpressionEvaluation(context.Expressions, new(context.Expressions.Bindings));
        long count = Publish(evaluation.Result(evaluation.Amount(random.Count)), context.World);
        IEnumerable<int> players = random.Players switch
        {
            AbilityPlayerSelection.AllPlayers => EachPlayerEffects.Players(context.World, context.Source),
            AbilityPlayerSelection.OnePlayer one => [evaluation.Seat(one.Player)],
            _ => throw new InvalidOperationException("Unknown compiled player selection"),
        };
        foreach (int player in players)
        {
            var hand = context.World.Seats[player].Hand.Cards.ToList();
            for (long taken = 0; taken < count && hand.Count > 0; taken++)
            {
                var card = context.World.Random.Choice(hand);
                hand.Remove(card);
                yield return card;
            }
        }
    }

    private static Card? Find(AbilityCardSelection selection, AbilityDeckAndRevealContext context) =>
        Read(context, selectors => selectors.Find(selection));

    // Publishes what the selection showed while it was read.
    private static T Read<T>(AbilityDeckAndRevealContext context, Func<AbilitySelectorEvaluation, T> read)
    {
        var selectors = new AbilitySelectorEvaluation(context.Expressions.Bindings);
        return Publish(selectors.Result(read(selectors)), context.World);
    }

    private static T Publish<T>(AbilityQueryResult<T> result, World world)
    {
        foreach (var observation in result.Information) world.RecordInformation(observation);
        return result.Value;
    }
}
