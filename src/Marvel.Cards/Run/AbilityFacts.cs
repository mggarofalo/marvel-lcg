namespace Marvel.Cards.Run;

/// <summary>The kinds of game fact a cost's payment may change and a test or amount may read.</summary>
/// <remarks>
/// The division is ours: it is as fine as the costs that change one kind of fact and nothing
/// else. <see cref="AbilityPaymentFacts"/> states both sides for every record.
/// </remarks>
[Flags]
internal enum AbilityFacts
{
    /// <summary>No fact a payment can change.</summary>
    None = 0,

    /// <summary>Whether a card is ready or exhausted.</summary>
    Readiness = 1,

    /// <summary>The damage on a card.</summary>
    Damage = 2,

    /// <summary>The card a cost chose, which <c>chosen</c> then names.</summary>
    Binding = 4,

    /// <summary>The resources paid.</summary>
    Payment = 8,

    /// <summary>The counters and threat on a card.</summary>
    Tokens = 16,

    /// <summary>The status cards on a card.</summary>
    Statuses = 128,

    /// <summary>Which cards are in play, what each is attached to and who controls or is engaged with it.</summary>
    Play = 32,

    /// <summary>Which cards each hand holds.</summary>
    Hands = 64,

    /// <summary>Which cards each player's deck and discard pile hold.</summary>
    PlayerPiles = 256,

    /// <summary>Which cards the encounter deck and its discard pile hold.</summary>
    EncounterPiles = 512,

    /// <summary>Which cards any other area outside play holds.</summary>
    Elsewhere = 1024,

    /// <summary>A card's current traits.</summary>
    /// <remarks>
    /// No payment writes this directly: a current trait is derived from the facts
    /// <see cref="AbilityConstantReads"/> names, and a reader of it reads those.
    /// </remarks>
    Traits = 2048,

    /// <summary>Every fact, for a payment or a reader whose reach is not narrowed here.</summary>
    Everything = ~0,
}
