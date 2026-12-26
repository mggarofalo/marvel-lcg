using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Takes a deck's top card for a reveal, and removes top or random cards from the game.</summary>
internal static class AbilityTakenCardsExecution
{
    /// <summary>Takes the top card of <paramref name="deck"/> by that deck's own rule.</summary>
    /// <remarks>
    /// <c>rr:encounter-deck.1</c>: "If the encounter deck is empty, the encounter discard
    /// pile is immediately shuffled to create a new encounter deck." Each deck's take
    /// applies its own empty-deck rule before the reveal sees the card.
    /// </remarks>
    internal static Card? TakeTop(AbilityDeck deck, AbilityDeckAndRevealContext context) => deck switch
    {
        AbilityDeck.Encounter => EncounterDeck.TakeTop(context.World, context.Trigger, context.Events),
        AbilityDeck.Auxiliary auxiliary => AuxiliaryDeck.TakeTop(
            context.World, auxiliary.Kind, context.Trigger, context.Events),
        AbilityDeck.VillainDeckOf villain => Find(villain.Villain, context) is { } card
            ? EncounterDeck.TakeTopFromVillain(context.World, card, context.Trigger, context.Events) : null,
        _ => throw new InvalidOperationException("Unknown compiled revealed deck"),
    };

    /// <summary>Removes the top card of your deck, or random cards from players' hands, from the game.</summary>
    /// <remarks>
    /// <c>rr:player-deck.1</c>: "If a player deck empties, the player shuffles their
    /// discard pile to make a new deck." <see cref="PlayerCardRemoval"/> resets the deck
    /// after the removal and draws random cards from the seeded stream one at a time.
    /// </remarks>
    internal static AbilityDeckAndRevealResult Remove(AbilityEffect.MoveCard move, AbilityDeckAndRevealContext context)
    {
        if (move.Cards is AbilityCardSelection.AtRandom random)
        {
            var evaluation = Evaluation(context);
            long count = Publish(evaluation.Result(evaluation.Amount(random.Count)), context.World);
            foreach (int player in Players(random.Players, context))
                PlayerCardRemoval.RandomFromHand(context.World, player, count, context.Trigger, context.Events);
        }
        else
        {
            PlayerCardRemoval.TopOfDeck(context.World, context.Player, 1, context.Trigger, context.Events);
        }
        return AbilityDeckAndRevealResult.Handled;
    }

    private static Card? Find(AbilityCardSelection selection, AbilityDeckAndRevealContext context)
    {
        var evaluation = new AbilitySelectorEvaluation(context.Expressions.Bindings);
        return Publish(evaluation.Result(evaluation.Find(selection)), context.World);
    }

    private static AbilityExpressionEvaluation Evaluation(AbilityDeckAndRevealContext context) =>
        new(context.Expressions, new AbilitySelectorEvaluation(context.Expressions.Bindings));

    private static IEnumerable<int> Players(AbilityPlayerSelection players, AbilityDeckAndRevealContext context) =>
        players switch
        {
            AbilityPlayerSelection.AllPlayers => EachPlayerEffects.Players(context.World, context.Source),
            AbilityPlayerSelection.OnePlayer one => [Evaluation(context).Seat(one.Player)],
            _ => throw new InvalidOperationException("Unknown compiled player selection"),
        };

    private static T Publish<T>(AbilityQueryResult<T> result, World world)
    {
        foreach (var observation in result.Information) world.RecordInformation(observation);
        return result.Value;
    }
}
