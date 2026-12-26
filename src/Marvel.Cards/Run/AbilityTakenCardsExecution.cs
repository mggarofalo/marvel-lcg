using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Takes an action's cards: the one place a deck's top card is read or the seeded stream drawn for random hand cards.</summary>
internal static class AbilityTakenCardsExecution
{
    /// <summary>The cards a <c>moveCard</c>, <c>discard</c> or <c>reveal</c> takes, each taken when the action is ready for it.</summary>
    /// <remarks>
    /// <c>rr:encounter-deck.1</c>: "If the encounter deck is empty, the encounter discard
    /// pile is immediately shuffled to create a new encounter deck." An encounter, villain
    /// or side-scheme deck's take applies its reset before and after the card leaves. A
    /// player deck resets once the card has left it, so its take leaves the card in
    /// place: a move then calls <see cref="Settle"/>, and a discard resets it as it discards.
    /// </remarks>
    internal static IEnumerable<Card> Take(
        AbilityCardSelection cards, bool each, AbilityExpressionContext context, string trigger, List<GameEvent> events) => cards switch
    {
        AbilityCardSelection.TopOf top => TakeTop(top.Deck, context, trigger, events) is { } card ? [card] : [],
        AbilityCardSelection.AtRandom random => Random(random, context),
        _ when each => Read(context, selectors => selectors.Every(cards)),
        _ => Find(cards, context) is { } card ? [card] : [],
    };

    /// <summary>Applies the empty-deck rule of the player deck a moved card left.</summary>
    /// <remarks><c>rr:player-deck.1</c>: "If a player deck empties, the player shuffles their discard pile to make a new deck."</remarks>
    internal static void Settle(AbilityCardSelection cards, AbilityExpressionContext context, List<GameEvent> events)
    {
        if (cards is AbilityCardSelection.TopOf { Deck: AbilityDeck.Yours })
            PlayerDeck.Reset(context.World, context.Player, events);
    }

    private static Card? TakeTop(AbilityDeck deck, AbilityExpressionContext context, string trigger, List<GameEvent> events) => deck switch
    {
        AbilityDeck.Yours => context.World.Seats[context.Player].Deck.Cards is [.., var top] ? top : null,
        AbilityDeck.Encounter => EncounterDeck.TakeTop(context.World, trigger, events),
        AbilityDeck.Auxiliary auxiliary => AuxiliaryDeck.TakeTop(context.World, auxiliary.Kind, trigger, events),
        AbilityDeck.VillainDeckOf villain => Find(villain.Villain, context) is { } card
            ? EncounterDeck.TakeTopFromVillain(context.World, card, trigger, events) : null,
        _ => throw new InvalidOperationException("Unknown compiled deck"),
    };

    // Each draw is Choice over the hand's cards not yet taken, in their current order,
    // player by player; a card is drawn only when the action is ready for it.
    private static IEnumerable<Card> Random(AbilityCardSelection.AtRandom random, AbilityExpressionContext context)
    {
        var evaluation = new AbilityExpressionEvaluation(context, new(context.Bindings));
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

    private static Card? Find(AbilityCardSelection selection, AbilityExpressionContext context) =>
        Read(context, selectors => selectors.Find(selection));

    // Publishes what the selection showed while it was read.
    private static T Read<T>(AbilityExpressionContext context, Func<AbilitySelectorEvaluation, T> read)
    {
        var selectors = new AbilitySelectorEvaluation(context.Bindings);
        return Publish(selectors.Result(read(selectors)), context.World);
    }

    private static T Publish<T>(AbilityQueryResult<T> result, World world)
    {
        foreach (var observation in result.Information) world.RecordInformation(observation);
        return result.Value;
    }
}
