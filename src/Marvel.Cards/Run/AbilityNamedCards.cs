using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The cards one resolving ability has named with <c>as</c>, by name.</summary>
/// <remarks>
/// <para>
/// A name is bound when its choice is answered, or when the power it names begins to resolve
/// against its targets, and is read only inside that binder's effect
/// (<see cref="Marvel.Cards.Dsl.AbilityNameScopes"/>), so the map only grows along one path of
/// the ability and a read never meets a name bound on another path. The map is sorted so that
/// nothing depends on the order names were written in.
/// </para>
/// <para>
/// A name holds a set of cards: one for a choice, the targets for a power (rr:target: a chosen
/// element "becomes the target of that function or ability for the duration of that function's
/// or ability's resolution"). The set keeps the order its cards were given in and holds each card
/// once. That one word reads both is ours, as it is for the receipts <c>discarded</c> and
/// <c>exhausted</c>.
/// </para>
/// <para>
/// rr:leaves-play.1: a card that leaves play and returns is "a new copy of the card". A named
/// card is in play when it is named, so a name names nothing once its card is out of play or is
/// a later copy; a villain's next stage is still that character (rr:villain-defeat.3.1).
/// <see cref="AbilityCardReference.Current"/> is that rule.
/// </para>
/// </remarks>
internal sealed record AbilityNamedCards(ImmutableSortedDictionary<string, ImmutableArray<AbilityCardReference>> Cards)
{
    /// <summary>No names: what a resolution holds before any named choice is answered.</summary>
    internal static AbilityNamedCards None =>
        new(ImmutableSortedDictionary.Create<string, ImmutableArray<AbilityCardReference>>(StringComparer.Ordinal));

    // Two sets of names are equal when they bind the same names to the same captured cards,
    // so a query context compares by what it holds and not by which map object holds it.
    public bool Equals(AbilityNamedCards? other) => other is not null && Cards.Count == other.Cards.Count
        && Cards.Zip(other.Cards).All(pair => pair.First.Key == pair.Second.Key
            && pair.First.Value.SequenceEqual(pair.Second.Value));

    public override int GetHashCode() => Cards.Count;

    /// <summary>These names with <paramref name="name"/> naming <paramref name="card"/>, or nothing when it is null.</summary>
    internal AbilityNamedCards With(string name, Card? card) => card is null ? Without(name) : With(name, [card]);

    /// <summary>These names with <paramref name="name"/> naming each of <paramref name="cards"/> once.</summary>
    internal AbilityNamedCards With(string name, IEnumerable<Card> cards) => new(Cards.SetItem(name,
        [.. cards.DistinctBy(card => card.ObjectId).Select(card => new AbilityCardReference(card, card.Area.Id, card.Incarnation))]));

    /// <summary>These names with <paramref name="name"/> bound by nothing.</summary>
    internal AbilityNamedCards Without(string name) => new(Cards.Remove(name));

    /// <summary>The one card a name names now, or null when it names nothing.</summary>
    /// <exception cref="RulesNotImplementedException">
    /// No answer has bound the name on this path, or the name holds several cards where one is read.
    /// </exception>
    internal Card? Named(AbilityCardSelection.Named name, World world, Card source) => Every(name, world, source) switch
    {
        [] => null,
        [var card] => card,
        _ => throw new RulesNotImplementedException(
            $"'{source.FaceId}' reads one card from '{name.Name}', which names several"),
    };

    /// <summary>Every card a name names now, in the order they were named.</summary>
    /// <remarks>
    /// A power's effect is judged before the power is aimed, when an ability is offered: its name
    /// then names no cards, since nothing is yet its target (rr:target). A choice's name is bound
    /// with each candidate wherever its effect is judged, so reading one unbound is a fault.
    /// </remarks>
    /// <exception cref="RulesNotImplementedException">No answer has bound a choice's name on this path.</exception>
    internal IReadOnlyList<Card> Every(AbilityCardSelection.Named name, World world, Card source)
    {
        if (!Cards.TryGetValue(name.Name, out var bound))
            return name.Several ? [] : throw new RulesNotImplementedException(
                $"'{source.FaceId}' reads the choice named '{name.Name}' where no answer has bound it");
        return [.. bound.Select(reference => reference.Current(world, source, name.Name)).OfType<Card>()];
    }
}
