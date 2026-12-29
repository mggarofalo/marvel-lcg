using Marvel.Cards.Run;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Dsl;

/// <summary>The general selector's criteria, asked of one card the rules layer already names.</summary>
/// <remarks>
/// Kind, title, set, classification and traits are read of the card wherever it is: the card an
/// attack is made with may be an event, which is never in play (rr:in-play-and-out-of-play.7).
/// The loader admits only those criteria here (<see cref="AbilityCardFilterLowering.Source"/>).
/// </remarks>
public sealed record AbilityCardTest(AbilityCardFilter Filter) : ICardTest
{
    /// <inheritdoc/>
    public bool Meets(World world, Card card) =>
        AbilityCardFilters.Printed(Filter, card, world) && AbilityCardFilters.HasTraits(Filter, card, world);
}
