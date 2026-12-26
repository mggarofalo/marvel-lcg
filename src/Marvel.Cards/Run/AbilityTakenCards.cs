using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Finds the deck top or random hand cards a <c>reveal</c> or a <c>discard</c> takes.</summary>
/// <remarks>
/// A <see cref="AbilityCardSelection.TopOf"/> or <see cref="AbilityCardSelection.AtRandom"/>
/// selection is read only by the action that takes its cards: reading a hidden top card
/// would answer from what nobody may see, and drawing early would consume the seeded
/// stream. Every check and projection asks <see cref="AbilityTakenCardsAdmission"/>
/// about the taken selection instead of evaluating it; a <c>moveCard</c> asks it of
/// its own cards.
/// </remarks>
internal static class AbilityTakenCards
{
    /// <summary>The hidden cards a <c>reveal</c> or <c>discard</c> takes, or null.</summary>
    internal static AbilityCardSelection? Taken(AbilityEffect effect) =>
        effect is AbilityEffect.CardAction
        {
            Instruction: AbilityCardInstruction.Reveal or AbilityCardInstruction.Discard,
        } action && AbilityTakenCardsAdmission.ReadOnTake(action.Selection) ? action.Selection : null;

    /// <summary>The hidden cards any action takes, a <c>moveCard</c>'s included, or null.</summary>
    internal static AbilityCardSelection? TakenByAnyAction(AbilityEffect effect) =>
        Taken(effect) ?? (effect is AbilityEffect.MoveCard move && AbilityTakenCardsAdmission.ReadOnTake(move.Cards) ? move.Cards : null);

    /// <summary>Whether a <c>reveal</c> or <c>discard</c> takes hidden cards.</summary>
    internal static bool Takes(AbilityEffect effect) => Taken(effect) is not null;

    /// <summary>Whether a <c>reveal</c> takes the top of a deck that a chosen card names.</summary>
    /// <remarks>Revealing resolves the card, so a check cannot follow it past a deck it cannot name.</remarks>
    internal static bool RevealsNamedDeck(AbilityEffect effect) =>
        effect is AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Reveal }
        && Taken(effect) is { } cards && AbilityTakenCardsAdmission.NamesCard(cards);
}
