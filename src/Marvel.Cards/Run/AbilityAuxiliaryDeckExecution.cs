using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

internal static class AbilityAuxiliaryDeckExecution
{
    internal static AbilityDeckAndRevealResult Run(AbilityEffect.InitializeAuxiliaryDeck initialize, AbilityDeckAndRevealContext context)
    {
        // The one read of the cards: a selection outside play is searched here (rr:search).
        Card[] cards = [.. AbilityTakenCardsExecution.Take(initialize.Cards, each: true, context.Expressions, context.Trigger, context.Events)];
        AuxiliaryDeck.Initialize(context.World, initialize.Deck, cards, context.Trigger, context.Events);
        return new(true, true, null, ImmutableDictionary<string, long>.Empty);
    }
}
