using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;

namespace Marvel.Cards.Run;

/// <summary>How many cards a deck top or a random selection can yield, from public facts only.</summary>
/// <remarks>
/// The check reads only public facts: how many cards a hand or a deck holds, and
/// which villain a selection names. It never reads the hidden card and never draws.
/// </remarks>
internal static class AbilityTakenCardsAdmission
{
    /// <summary>Whether the selection's cards stay unknown until the action takes them.</summary>
    internal static bool Hidden(AbilityCardSelection cards) =>
        cards is AbilityCardSelection.TopOf or AbilityCardSelection.AtRandom;

    /// <summary>Whether the reveal or discard <paramref name="effect"/> would take a card on the current board.</summary>
    internal static bool HasCards(AbilityEffect effect, AbilityAdmissionScope cast) =>
        Available(((AbilityEffect.CardAction)effect).Selection, cast) > 0;

    /// <summary>How many cards a hidden selection can yield now.</summary>
    internal static long Available(AbilityCardSelection cards, AbilityAdmissionScope cast) => cards switch
    {
        AbilityCardSelection.TopOf { Deck: AbilityDeck.Yours } =>
            Math.Min(1, cast.World.Seats[Seat(AbilityPlayer.You, cast)].Deck.Cards.Count),
        // rr:encounter-deck.1: an empty encounter deck is reset before its top card is taken.
        AbilityCardSelection.TopOf { Deck: AbilityDeck.Encounter } => 1,
        AbilityCardSelection.TopOf { Deck: AbilityDeck.VillainDeckOf villain } =>
            AbilitySelectedDeckReveal.HasTarget(villain, cast) ? 1 : 0,
        AbilityCardSelection.TopOf { Deck: AbilityDeck.Auxiliary } => throw new RulesNotImplementedException(
            $"'{cast.Source.FaceId}' asks whether an auxiliary deck's top card can be revealed, which is not implemented"),
        AbilityCardSelection.AtRandom random => Amount(random.Count, cast) is var count and > 0
            ? Seats(random.Players, cast).Sum(seat => Math.Min(count, cast.World.Seats[seat].Hand.Cards.Count)) : 0,
        _ => throw new InvalidOperationException("Not a deck top or random cards"),
    };

    /// <summary>The areas a hidden take of a move reads, or its deck's empty-deck rule changes.</summary>
    /// <remarks>
    /// <c>rr:player-deck.1</c>: an emptied player deck is rebuilt from its discard pile
    /// and its player deals themself an encounter card.
    /// </remarks>
    internal static DeckType[] Areas(AbilityCardSelection cards) => cards switch
    {
        AbilityCardSelection.TopOf { Deck: AbilityDeck.Yours } => [DeckType.PlayerDeck, DeckType.DiscardPile,
            DeckType.EncounterDeck, DeckType.EncounterDiscardPile, DeckType.DealtEncounterCardsDeck],
        AbilityCardSelection.TopOf => [DeckType.EncounterDeck, DeckType.EncounterDiscardPile],
        _ => [DeckType.HandsArea],
    };

    /// <summary>The targets of an action that takes a deck top or random cards.</summary>
    /// <remarks>
    /// A random hand discard and a reveal from a villain's deck affect a card only
    /// while there is one to take. Ruling 304a4798e0b453b4: an encounter choice must
    /// be an option the player can fully resolve (<c>rr:choose-option.1</c>). A reveal
    /// from the encounter deck or an auxiliary deck has no target, which is our choice.
    /// </remarks>
    internal static TargetLegality Legality(AbilityEffect effect, AbilityAdmissionScope cast) =>
        AbilityTakenCards.RevealedTop(effect) is AbilityDeck.Encounter or AbilityDeck.Auxiliary
            ? TargetLegality.None
            : HasCards(effect, cast) ? TargetLegality.Valid : TargetLegality.Invalid;
}
