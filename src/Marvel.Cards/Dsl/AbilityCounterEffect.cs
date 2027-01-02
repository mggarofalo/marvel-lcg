namespace Marvel.Cards.Dsl;

/// <summary>Effects that place, remove or move named counters on cards.</summary>
public abstract record AbilityCounterEffect : AbilityEffect
{
    private AbilityCounterEffect() { }

    /// <summary>Place named counters on a card.</summary>
    public sealed record PlaceCounters(AbilityCardSelection Card, string Counter, AbilityNumber Count) : AbilityCounterEffect;
    /// <summary>Remove named counters from a card.</summary>
    /// <param name="Card">The card the counters leave.</param>
    /// <param name="Counter">The name of the counters, or <c>allPurpose</c> for any the card holds.</param>
    /// <param name="Count">How many: a number, or an amount read when the removal is paid or resolves.</param>
    public sealed record RemoveCounters(AbilityCardSelection Card, string Counter, AbilityNumber Count) : AbilityCounterEffect
    {
        /// <summary>
        /// Whether the count is every counter of this name on this card: printed "remove each" or
        /// "remove all", written as <c>countersOn</c> of the same card and counter.
        /// </summary>
        public bool Every => Count == new AbilityNumber.Counters(Card, Counter);
    }
    /// <summary>Move named counters from one card to another.</summary>
    public sealed record MoveCounters(AbilityCardSelection From, AbilityCardSelection To, string Counter, long Count) : AbilityCounterEffect;
}
