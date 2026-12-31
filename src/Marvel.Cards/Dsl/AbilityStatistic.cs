namespace Marvel.Cards.Dsl;

/// <summary>One thing an ability reads of a card: a number, or the values a count tells apart.</summary>
/// <remarks>
/// The set is closed, and one reader answers each member on every board an ability is asked about.
/// What each member reads is a rule's; that an amount, a ranking and a criterion draw on one set
/// is ours.
/// </remarks>
public abstract record AbilityStatistic
{
    private AbilityStatistic()
    {
    }

    /// <summary>The card itself: one value per card, so a total is the number of cards.</summary>
    public sealed record Cards : AbilityStatistic;

    /// <summary>A fact the card prints, which no modifier changes.</summary>
    public sealed record Printed(AbilityPrintedStatistic Kind) : AbilityStatistic;

    /// <summary>Tokens on the card, or what they leave of its hit points.</summary>
    public sealed record Quantity(AbilityCardQuantity Kind) : AbilityStatistic;

    /// <summary>A value the card prints and modifiers change, named as the engine's field catalog names it.</summary>
    /// <param name="Field">The engine field, or the basic power in use.</param>
    /// <param name="Base">
    /// The base value alone. rr:base-value: "the value of an element before any modifiers are
    /// applied", which for most elements "is the value printed on the card" (rr:printed).
    /// </param>
    public sealed record Characteristic(string Field, bool Base) : AbilityStatistic;
}
