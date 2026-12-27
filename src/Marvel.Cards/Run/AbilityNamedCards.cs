using System.Collections.Immutable;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The cards one resolving ability has named with <c>as</c>, by name.</summary>
/// <remarks>
/// <para>
/// A name is bound when its choice is answered and read only inside that choice's effect
/// (<see cref="Marvel.Cards.Dsl.AbilityNameScopes"/>), so the map only grows along one path of
/// the ability and a read never meets a name bound on another path. The map is sorted so that
/// nothing depends on the order names were written in.
/// </para>
/// <para>
/// rr:leaves-play.1: a card that leaves play and returns is "a new copy of the card". A named
/// choice is made among cards in play (the loader refuses any other), so a name names nothing
/// once its card is out of play or is a later copy; a villain's next stage is still that
/// character (rr:villain-defeat.3.1). Applying the trigger roles' rule to names is ours.
/// </para>
/// </remarks>
internal sealed record AbilityNamedCards(ImmutableSortedDictionary<string, AbilityCardReference> Cards)
{
    /// <summary>No names: what a resolution holds before any named choice is answered.</summary>
    internal static AbilityNamedCards None =>
        new(ImmutableSortedDictionary.Create<string, AbilityCardReference>(StringComparer.Ordinal));

    // Two sets of names are equal when they bind the same names to the same captured cards,
    // so a query context compares by what it holds and not by which map object holds it.
    public bool Equals(AbilityNamedCards? other) => other is not null && Cards.SequenceEqual(other.Cards);

    public override int GetHashCode() => Cards.Count;

    /// <summary>These names with <paramref name="name"/> naming <paramref name="card"/>, or nothing when it is null.</summary>
    internal AbilityNamedCards With(string name, Card? card) => new(card is null
        ? Cards.Remove(name)
        : Cards.SetItem(name, new AbilityCardReference(card, card.Area.Id, card.Incarnation)));

    /// <summary>The card a name names now, or null when it names nothing.</summary>
    /// <exception cref="RulesNotImplementedException">No answer has bound the name on this path.</exception>
    internal Card? Named(string name, World world, Card source)
    {
        if (!Cards.TryGetValue(name, out var bound))
            throw new RulesNotImplementedException(
                $"'{source.FaceId}' reads the choice named '{name}' where no answer has bound it");
        return bound.Resolve(world, source, name) is { } card && DeckTypes.IsInPlay(card.Area.Type) ? card : null;
    }
}
