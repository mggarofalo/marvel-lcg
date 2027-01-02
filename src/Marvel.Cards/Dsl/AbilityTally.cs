namespace Marvel.Cards.Dsl;

/// <summary>A number of tokens an earlier part of the same ability acted on "this way".</summary>
/// <remarks>
/// rr:non-numerical-variable: a card ability may assign a value to X, and rr:for-each counts a
/// game element an effect names. A tally is the part of the ability whose tokens define the
/// number, as an <see cref="AbilityReceipt"/> is the part whose cards do. It only grows while
/// its ability resolves: each cost and each effect of the ability adds what it actually acted
/// on. It is resolution memory, never on the board. That a tally accumulates is ours.
/// </remarks>
public enum AbilityTally
{
    /// <summary>Counters this ability removed, as a cost or by an effect: the number that left.</summary>
    Removed,
}
