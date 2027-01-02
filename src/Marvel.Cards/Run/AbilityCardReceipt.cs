using System.Collections;
using System.Collections.Immutable;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The cards one resolving ability has acted on one way, as it records them.</summary>
/// <remarks>
/// Each card is captured where it lay and as the copy it was when it was added, so a later card
/// position can tell that card from a later copy of it (<see cref="AbilityCardReference.Current"/>).
/// Read as a list it gives every physical card added, which is what a measure counts.
/// </remarks>
/// <param name="once">Whether a copy already held is not added again.</param>
internal sealed class AbilityCardReceipt(bool once) : IReadOnlyList<Card>
{
    private readonly List<AbilityCardReference> held = [];

    public int Count => held.Count;

    public Card this[int index] => held[index].Card;

    public void Add(Card card)
    {
        if (once && held.Any(reference => ReferenceEquals(reference.Card, card) && reference.Incarnation == card.Incarnation))
            return;
        held.Add(new(card, card.Area.Id, card.Incarnation));
    }

    public void AddRange(IEnumerable<Card> cards)
    {
        foreach (var card in cards) Add(card);
    }

    /// <summary>Drops the copy a discard named, when that discard turned out to discard nothing.</summary>
    internal void Remove(Marvel.Rules.Play.PendingDiscard discard) =>
        held.RemoveAll(reference => reference.Card.ObjectId == discard.Card && reference.Incarnation == discard.Incarnation);

    /// <summary>The captured cards, in the order they were added.</summary>
    internal ImmutableArray<AbilityCardReference> Capture() => [.. held];

    /// <summary>Replaces what is held with a capture a suspension kept.</summary>
    internal void Restore(ImmutableArray<AbilityCardReference> captured)
    {
        held.Clear();
        held.AddRange(captured);
    }

    public IEnumerator<Card> GetEnumerator() => held.Select(reference => reference.Card).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
