using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Recognises the reveal and discard that take a deck's top card or random cards from a hand.</summary>
/// <remarks>
/// A <see cref="AbilityCardSelection.TopOf"/> or <see cref="AbilityCardSelection.AtRandom"/>
/// selection is read only by the action that takes its cards: reading a hidden top card
/// would answer from what nobody may see, and drawing early would consume the seeded
/// stream. Every check and projection asks here instead of evaluating the selection;
/// a <c>moveCard</c> asks <see cref="AbilityTakenCardsAdmission"/>.
/// </remarks>
internal static class AbilityTakenCards
{
    /// <summary>The deck whose top card a <c>reveal</c> takes.</summary>
    internal static AbilityDeck? RevealedTop(AbilityEffect effect) =>
        effect is AbilityEffect.CardAction
        {
            Instruction: AbilityCardInstruction.Reveal, Selection: AbilityCardSelection.TopOf top,
        } ? top.Deck : null;

    /// <summary>Whether a <c>reveal</c> takes the top card of a deck that belongs to a chosen villain.</summary>
    internal static bool RevealsVillainDeck(AbilityEffect effect) => RevealedTop(effect) is AbilityDeck.VillainDeckOf;

    /// <summary>Whether a <c>reveal</c> takes the top card of the encounter deck.</summary>
    internal static bool RevealsEncounterTop(AbilityEffect effect) => RevealedTop(effect) is AbilityDeck.Encounter;

    /// <summary>Whether a <c>reveal</c> takes the top card of an auxiliary deck.</summary>
    internal static bool RevealsAuxiliaryTop(AbilityEffect effect) => RevealedTop(effect) is AbilityDeck.Auxiliary;

    /// <summary>The random cards a <c>discard</c> takes.</summary>
    internal static AbilityCardSelection.AtRandom? DiscardedAtRandom(AbilityEffect effect) =>
        effect is AbilityEffect.CardAction
        {
            Instruction: AbilityCardInstruction.Discard, Selection: AbilityCardSelection.AtRandom random,
        } ? random : null;

    /// <summary>Whether an action reads a selection that only it may read.</summary>
    internal static bool Takes(AbilityEffect effect) =>
        RevealedTop(effect) is not null || DiscardedAtRandom(effect) is not null;
}
