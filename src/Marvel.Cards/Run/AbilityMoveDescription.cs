using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Readable phrases for a <c>moveCard</c>, for every consumer that names a move.</summary>
/// <remarks>
/// A consumer supplies the moved card's name, or asks for the phrase without
/// one, and never inspects the destination itself. The wording is ours.
/// </remarks>
internal static class AbilityMoveDescription
{
    /// <summary>The instruction for moving <paramref name="card"/>, as in "Return Mjolnir to its owner's hand".</summary>
    internal static string Instruction(AbilityEffect.MoveCard move, string card)
    {
        var (verb, destination) = Parts(move);
        return $"{verb} {card} {destination}";
    }

    /// <summary>The instruction with the card named from the selection alone, or null when only the board could name it.</summary>
    internal static string? Summary(AbilityEffect.MoveCard move) => move.Cards switch
    {
        AbilityCardSelection.Bound { Binding: AbilityCardBinding.This } => Instruction(move, "this card"),
        AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen } => Instruction(move, "the chosen card"),
        _ => null,
    };

    /// <summary>What a chosen card is for, as in "choose a card to add to your hand".</summary>
    internal static string Purpose(AbilityEffect.MoveCard move)
    {
        var (verb, destination) = Parts(move);
        return $"{char.ToLowerInvariant(verb[0])}{verb[1..]} {destination}";
    }

    private static (string Verb, string Destination) Parts(AbilityEffect.MoveCard move) => move.To switch
    {
        AbilityMoveDestination.RemovedFromGame => ("Remove", "from the game"),
        AbilityMoveDestination.YourHand => ("Add", "to your hand"),
        AbilityMoveDestination.OwnerHand => ("Return", "to its owner's hand"),
        AbilityMoveDestination.OwnerDiscardPile => ("Place", "in its owner's discard pile"),
        AbilityMoveDestination.YourDeck => Deck(move, "your deck"),
        AbilityMoveDestination.OwnerDeck => Deck(move, "its owner's deck"),
        AbilityMoveDestination.EncounterDeck => Deck(move, "the encounter deck"),
        AbilityMoveDestination.Beneath => ("Place", $"facedown beneath {Host(move)}"),
        AbilityMoveDestination.AttachedTo => ("Attach", $"facedown to {Host(move)}"),
        _ => throw new InvalidOperationException("Unknown compiled move destination"),
    };

    private static string Host(AbilityEffect.MoveCard move) => move.Host switch
    {
        AbilityCardSelection.Bound { Binding: AbilityCardBinding.This } => "this card",
        AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen } => "the chosen card",
        { } host => AbilitySelectionPhrase.Of(host),
        null => "its host",
    };

    private static (string Verb, string Destination) Deck(AbilityEffect.MoveCard move, string deck) => move.Position switch
    {
        AbilityDeckPosition.Top => ("Place", $"on top of {deck}"),
        AbilityDeckPosition.Bottom => ("Place", $"on the bottom of {deck}"),
        AbilityDeckPosition.Shuffled => ("Shuffle", $"into {deck}"),
        _ => throw new InvalidOperationException("A move into a deck has a position"),
    };
}
