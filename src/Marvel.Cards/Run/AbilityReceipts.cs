using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The cards one resolving ability has discarded and exhausted "this way", as one read sees them.</summary>
/// <remarks>
/// <para>
/// rr:non-numerical-variable: a card ability defines X by what an earlier part of it did. A measure
/// reads every card of a receipt (<see cref="Cards"/>), because how many cards were discarded does
/// not change when one of them moves on.
/// </para>
/// <para>
/// A card position reads the cards that are still those cards (<see cref="Current"/>), under the
/// rule a choice's name follows: rr:leaves-play.1 makes a card that leaves play and returns "a new
/// copy of the card". A discarded card was captured outside play and is followed there; an
/// exhausted card was captured in play and is read only while it stays. Applying that rule to
/// receipts is ours.
/// </para>
/// </remarks>
internal sealed record AbilityReceipts(
    ImmutableArray<AbilityCardReference> Discarded, ImmutableArray<AbilityCardReference> Exhausted)
{
    /// <summary>No receipts: what an evaluation outside a resolution holds.</summary>
    internal static AbilityReceipts None => new([], []);

    // Two sets of receipts are equal when they hold the same captured cards in the same order,
    // so a query context compares by what it holds and not by which array holds it.
    public bool Equals(AbilityReceipts? other) => other is not null
        && Discarded.SequenceEqual(other.Discarded) && Exhausted.SequenceEqual(other.Exhausted);

    public override int GetHashCode() => HashCode.Combine(Discarded.Length, Exhausted.Length);

    /// <summary>Receipts holding these cards, each captured as it lies now.</summary>
    internal static AbilityReceipts Of(IEnumerable<Card> discarded, IEnumerable<Card> exhausted) =>
        new([.. discarded.Select(Captured)], [.. exhausted.Select(Captured)]);

    /// <summary>These receipts with the discarded cards replaced by <paramref name="cards"/>, each captured as it lies now.</summary>
    internal AbilityReceipts WithDiscarded(IEnumerable<Card> cards) => this with { Discarded = [.. cards.Select(Captured)] };

    /// <summary>These receipts with the exhausted cards replaced by <paramref name="cards"/>, each captured as it lies now.</summary>
    internal AbilityReceipts WithExhausted(IEnumerable<Card> cards) => this with { Exhausted = [.. cards.Select(Captured)] };

    /// <summary>Every physical card of a receipt, in the order a measure reads them.</summary>
    internal IEnumerable<Card> Cards(AbilityReceipt receipt) => receipt switch
    {
        AbilityReceipt.Discarded => Discarded.Select(reference => reference.Card),
        // Engine choice: object-id order, so the read never depends on the order of exhaustion.
        AbilityReceipt.Exhausted => Exhausted.Select(reference => reference.Card).OrderBy(card => card.ObjectId),
        _ => throw new InvalidOperationException("Unknown compiled receipt"),
    };

    /// <summary>The cards of a receipt that are still the cards the ability acted on, in the order <see cref="Cards"/> gives.</summary>
    internal IReadOnlyList<Card> Current(AbilityReceipt receipt, World world, Card source)
    {
        var held = receipt == AbilityReceipt.Discarded
            ? Discarded : [.. Exhausted.OrderBy(reference => reference.Card.ObjectId)];
        return [.. held.Select(reference => reference.Current(world, source, Word(receipt))).OfType<Card>().Distinct()];
    }

    /// <summary>Whether the ability exhausted this card this way, whatever has become of it since.</summary>
    internal bool ExhaustedCard(Card card) => Exhausted.Any(reference => ReferenceEquals(reference.Card, card));

    /// <summary>The word a row reads a receipt by.</summary>
    internal static string Word(AbilityReceipt receipt) => receipt switch
    {
        AbilityReceipt.Discarded => "discarded",
        AbilityReceipt.Exhausted => "exhausted",
        _ => throw new InvalidOperationException("Unknown compiled receipt"),
    };

    private static AbilityCardReference Captured(Card card) => new(card, card.Area.Id, card.Incarnation);
}
