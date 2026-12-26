using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The cards a receipt holds, in the order a measure reads them.</summary>
internal static class AbilityReceiptCards
{
    internal static IEnumerable<Card> Of(
        AbilityReceipt receipt, IEnumerable<Card> discarded, IEnumerable<int> exhausted, World world) => receipt switch
    {
        AbilityReceipt.Discarded => discarded,
        // Engine choice: object-id order, so the read never depends on set order.
        AbilityReceipt.Exhausted => exhausted.Order().Select(id => world.Cards[id]),
        _ => throw new InvalidOperationException("Unknown compiled receipt"),
    };
}
