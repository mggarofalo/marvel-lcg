using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>What the relations of the general card selector ask of a candidate.</summary>
/// <remarks>
/// The one place a relation's kind is read. Each reference is evaluated once, before any candidate
/// (<see cref="AbilityCardFilterReferences"/>), and a candidate is then tested for membership
/// against the cards it named; the candidate is never visible to a reference. A relation only
/// removes cards, so the selector's one order (<see cref="AbilityCardOrder"/>) is untouched.
/// </remarks>
internal static class AbilityCardRelations
{
    /// <summary>The test the filter's relations make of a card on the live board; every relation must hold.</summary>
    internal static Func<Card, bool> Live(AbilityCardFilter filter, AbilityQueryContext context)
    {
        if (filter.Relations.IsEmpty) return static _ => true;
        var facts = context.World.Facts;
        var tests = filter.Relations
            .Select(relation => (relation.Kind, Named: AbilityCardFilterReferences.Every(relation.Reference, context)))
            .ToArray();
        return card => tests.All(test => Holds(test.Kind, card, test.Named, facts));
    }

    // Each switch over a closed enum has no discard, so a new member is a CS8509
    // build error. CS8524 (an unnamed numeric value) is waived: no lowering makes one.
#pragma warning disable CS8524
    private static bool Holds(AbilityCardRelationKind kind, Card card, IReadOnlyList<Card> named, ICardFacts facts) => kind switch
    {
        AbilityCardRelationKind.NotSameCopy => !named.Any(other => AbilityCardCopies.IsCopy(facts, other, card)),
    };
#pragma warning restore CS8524
}
