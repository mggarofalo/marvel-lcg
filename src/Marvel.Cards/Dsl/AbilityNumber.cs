using System.Collections.Immutable;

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

    /// <summary>A value read from a selected card.</summary>
    public sealed record CardValue(AbilityCardSelection Card, AbilityCardNumberProperty Property) : AbilityNumber;
    /// <summary>A named counter pool on a selected card.</summary>
    public sealed record Counters(AbilityCardSelection Card, string Counter) : AbilityNumber;
    /// <summary>A modified engine field on a selected card.</summary>
    public sealed record Modified(AbilityCardSelection Card, string Field) : AbilityNumber;
    /// <summary>The number of selected cards.</summary>
    public sealed record Count(AbilityCardSelection Cards) : AbilityNumber;
    /// <summary>The sum of selected cards' printed resource costs.</summary>
    public sealed record SumPrintedCost(AbilityCardSelection Cards) : AbilityNumber;
    /// <summary>A conditional number with both branches validated.</summary>
    public sealed record Conditional(AbilityCondition Test, AbilityNumber Then, AbilityNumber Else) : AbilityNumber;
    /// <summary>One field read from each card of a receipt, totalled or counted by distinct value.</summary>
    /// <param name="Of">The receipt whose cards are read.</param>
    /// <param name="Field">What is read from each card.</param>
    /// <param name="Reading">How the values are combined.</param>
    /// <param name="Matching">When set, only values equal to this one are read.</param>
    public sealed record Measure(
        AbilityReceipt Of, AbilityReceiptField Field, AbilityMeasureReading Reading, string? Matching) : AbilityNumber;
    /// <summary>The number of resources in one part of a payment, of one type when a type is named.</summary>
    /// <remarks>A payment holds resources, not cards; each counts as the type its payer declared (rr:wild-resource.1).</remarks>
    public sealed record Payment(AbilityPaymentPart Part, char? Resource) : AbilityNumber;
    /// <summary>A numeric value supplied directly by the resolution.</summary>
    public sealed record ResolutionValue(AbilityResolutionNumber Kind) : AbilityNumber;
}
