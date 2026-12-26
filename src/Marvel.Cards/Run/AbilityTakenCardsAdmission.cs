using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;

namespace Marvel.Cards.Run;

/// <summary>Whether an action that takes a deck top or random cards has a card to take.</summary>
/// <remarks>
/// The check reads only public facts: whether a hand or a deck holds a card, and
/// which villain a selection names. It never reads the hidden card and never draws.
/// </remarks>
internal static class AbilityTakenCardsAdmission
{
    /// <summary>Whether <paramref name="effect"/> would take a card on the current board.</summary>
    internal static bool HasCards(AbilityEffect effect, AbilityAdmissionScope cast)
    {
        // A random hand discard or removal affects a card only while one is in hand.
        if ((AbilityTakenCards.DiscardedAtRandom(effect) ?? AbilityTakenCards.RemovedAtRandom(effect)) is { } random)
            return Amount(random.Count, cast) > 0
                && Seats(random.Players, cast).Any(seat => cast.World.Seats[seat].Hand.Cards.Count > 0);
        // Removing a deck's top card from the game affects a card only while the deck holds one.
        if (AbilityTakenCards.RemovesDeckTop(effect))
            return cast.World.Seats[Seat(AbilityPlayer.You, cast)].Deck.Cards.Count > 0;
        return AbilityTakenCards.RevealedTop(effect) switch
        {
            // rr:encounter-deck.1: an empty encounter deck is reset before the reveal takes its top card.
            AbilityDeck.Encounter => true,
            AbilityDeck.VillainDeckOf villain => AbilitySelectedDeckReveal.HasTarget(villain, cast),
            AbilityDeck.Auxiliary => throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' asks whether an auxiliary deck's top card can be revealed, which is not implemented"),
            _ => throw new InvalidOperationException("Not an action that takes a deck top or random cards"),
        };
    }

    /// <summary>The targets of an action that takes a deck top or random cards.</summary>
    /// <remarks>
    /// A random hand discard, a removal of your deck's top card and a reveal from a
    /// villain's deck affect a card only while there is one to take. Ruling
    /// 304a4798e0b453b4: an encounter choice must be an option the player can fully
    /// resolve (<c>rr:choose-option.1</c>). A reveal from the encounter deck or an
    /// auxiliary deck, and a random removal from the game, have no target, which is
    /// our choice.
    /// </remarks>
    internal static TargetLegality Legality(AbilityEffect effect, AbilityAdmissionScope cast) =>
        AbilityTakenCards.RevealedTop(effect) is AbilityDeck.Encounter or AbilityDeck.Auxiliary
            || AbilityTakenCards.RemovedAtRandom(effect) is not null
            ? TargetLegality.None
            : HasCards(effect, cast) ? TargetLegality.Valid : TargetLegality.Invalid;
}
