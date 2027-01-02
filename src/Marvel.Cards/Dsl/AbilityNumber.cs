using System.Collections.Immutable;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>A numeric expression whose structure has been checked before evaluation.</summary>
/// <remarks>
/// These types describe reusable language operations, not cards. Authored JSON
/// remains inert data; adding a card composes the operations the engine implements.
/// </remarks>
public abstract record AbilityNumber
{
    private AbilityNumber() { }

    /// <summary>A printed integer.</summary>
    public sealed record Constant(long Value) : AbilityNumber;

    /// <summary>A printed integer multiplied by the game's original player count.</summary>
    public sealed record PerPlayer(long Value) : AbilityNumber;

    /// <summary>A result recorded earlier in the same ability resolution.</summary>
    public sealed record Result(string Name) : AbilityNumber;

    /// <summary>The sum of the ordered operands; an empty sum is zero.</summary>
    public sealed record Sum(ImmutableArray<AbilityNumber> Operands) : AbilityNumber;

    /// <summary>The product of the ordered operands; an empty product is one.</summary>
    public sealed record Product(ImmutableArray<AbilityNumber> Operands) : AbilityNumber;

    /// <summary>The least of a nonempty ordered collection of operands.</summary>
    public sealed record Minimum(ImmutableArray<AbilityNumber> Operands) : AbilityNumber;

    /// <summary>Integer division rounded down by a positive fixed divisor.</summary>
    public sealed record FloorDivide(ImmutableArray<AbilityNumber> Operands) : AbilityNumber;

    /// <summary>A named counter pool on a selected card.</summary>
    public sealed record Counters(AbilityCardSelection Card, string Counter) : AbilityNumber;
    /// <summary>The number of selected cards.</summary>
    public sealed record Count(AbilityCardSelection Cards) : AbilityNumber;
    /// <summary>A conditional number with both branches validated.</summary>
    public sealed record Conditional(AbilityCondition Test, AbilityNumber Then, AbilityNumber Else) : AbilityNumber;
    /// <summary>One statistic read from each card of a selection or a receipt, totalled or counted by distinct value.</summary>
    /// <param name="Of">The cards read: a selection, or a receipt of this resolution.</param>
    /// <param name="Field">What is read from each card.</param>
    /// <param name="Reading">How the values are combined.</param>
    /// <param name="Matching">The one value kept, where the row names a resource or a trait.</param>
    public sealed record Measure(
        AbilityCardSelection Of, AbilityStatistic Field, AbilityMeasureReading Reading, string? Matching) : AbilityNumber
    {
        /// <summary>The receipt whose cards are read, or null when a selection of the board is.</summary>
        public AbilityReceipt? Receipt => Of is AbilityCardSelection.Receipt receipt ? receipt.Of : null;

        /// <summary>
        /// The receipt whose every recorded card is read, moved or not: a receipt read for the cards
        /// themselves or for a fact they print. Any other statistic reads the receipt's cards that are
        /// still the copies acted on, as a card position does. That split is ours.
        /// </summary>
        public AbilityReceipt? Recorded => Field is AbilityStatistic.Cards or AbilityStatistic.Printed ? Receipt : null;

        /// <summary>The token quantity read, or null when the statistic is not one.</summary>
        public AbilityCardQuantity? Quantity => Field is AbilityStatistic.Quantity quantity ? quantity.Kind : null;
    }
    /// <summary>The number of resources in one part of a payment, of one type when a type is named.</summary>
    /// <remarks>A payment holds resources, not cards; each counts as the type its payer declared (rr:wild-resource.1).</remarks>
    public sealed record Payment(AbilityPaymentPart Part, char? Resource) : AbilityNumber;
    /// <summary>The number of tokens an earlier part of the same ability acted on "this way".</summary>
    public sealed record Tallied(AbilityTally Of) : AbilityNumber;
    /// <summary>One fact of finished enemy activations: those this ability made, or the one it resolves after.</summary>
    /// <param name="Of">Which activations are read.</param>
    /// <param name="Fact">What is read of them.</param>
    /// <param name="Kinds">For defeats, the kinds of defeated character counted; empty counts every one.</param>
    /// <param name="AgainstYou">Whether only activations made against the resolving player are counted.</param>
    public sealed record Activations(
        AbilityActivationReceipt Of, AbilityActivationFact Fact, ImmutableArray<CardKind> Kinds, bool AgainstYou) : AbilityNumber;
    /// <summary>A numeric value supplied directly by the resolution.</summary>
    public sealed record ResolutionValue(AbilityResolutionNumber Kind) : AbilityNumber;
}
