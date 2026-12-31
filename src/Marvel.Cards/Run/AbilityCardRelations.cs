using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>What the relations of the general card selector ask of a candidate.</summary>
/// <remarks>
/// <para>
/// The one place a relation's kind is read. Each reference is evaluated once, before any candidate
/// (<see cref="AbilityCardFilterReferences"/>), and a candidate is then tested for membership
/// against the cards it named; the candidate is never visible to a reference. A relation only
/// removes cards, so the selector's one order (<see cref="AbilityCardOrder"/>) is untouched.
/// </para>
/// <para>
/// What is compared is printed: a card's set (rr:encounter-set, rr:identity-specific-card.2) and
/// its title and subtitle (rr:copy), read from the face the board, or a projection, holds for it.
/// A referenced card that lies facedown in play or beneath a card raises: no rule says its set or
/// title is known to compare (rr:in-play-and-out-of-play.10). A candidate keeps the filter's own
/// rule, which reads it by its face.
/// </para>
/// </remarks>
internal static class AbilityCardRelations
{
    /// <summary>The test the filter's relations make of a card on the live board; every relation must hold.</summary>
    internal static Func<Card, bool> Live(AbilityCardFilter filter, AbilityQueryContext context) =>
        Test(filter, context.World, context.Source,
            reference => AbilityCardFilterReferences.Every(reference, context), card => card.FaceId);

    /// <summary>The test on a projected board: a referenced card a projected step took out of play is named no longer.</summary>
    internal static Func<Card, bool> Projected(AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context) =>
        Test(filter, context.World, context.Source,
            reference => AbilityCardFilterReferences.ProjectedEvery(reference, state, context), state.FaceOf);

    /// <summary>The test on the board a trace holds.</summary>
    internal static Func<Card, bool> Traced(AbilityCardFilter filter, AbilitySelectorTraceContext trace) =>
        Test(filter, trace.Cast.World, trace.Cast.Source,
            reference => AbilityCardFilterReferences.TracedEvery(reference, trace), card => card.FaceId);

    private static Func<Card, bool> Test(
        AbilityCardFilter filter, World world, Card source, Func<AbilityCardSelection, IReadOnlyList<Card>> named, Func<Card, string> face)
    {
        if (filter.Relations.IsEmpty) return static _ => true;
        var tests = filter.Relations
            .Select(relation => (relation.Kind, Faces: Faces(named(relation.Reference), source, face)))
            .ToArray();
        return card => tests.All(test => Holds(test.Kind, face(card), test.Faces, world.Facts));
    }

    private static string[] Faces(IReadOnlyList<Card> named, Card source, Func<Card, string> face) =>
        named.Any(LiesFacedown)
            ? throw new RulesNotImplementedException(
                $"'{source.FaceId}' compares a card with one lying facedown, whose set and title no rule says are known")
            : [.. named.Select(face)];

    private static bool LiesFacedown(Card card) =>
        !card.FaceUp && (DeckTypes.IsInPlay(card.Area.Type) || card.Area.Type is DeckType.BeneathCardsArea or DeckType.BeneathCardsPile);

    // Each switch over a closed enum has no discard, so a new member is a CS8509
    // build error. CS8524 (an unnamed numeric value) is waived: no lowering makes one.
#pragma warning disable CS8524
    private static bool Holds(AbilityCardRelationKind kind, string face, string[] named, ICardFacts facts) => kind switch
    {
        AbilityCardRelationKind.SameSet => named.Any(other => SameSet(facts, face, other)),
        AbilityCardRelationKind.NotSameSet => !named.Any(other => SameSet(facts, face, other)),
        AbilityCardRelationKind.SameCopy => named.Any(other => AbilityCardCopies.IsCopy(facts, face, other)),
        AbilityCardRelationKind.NotSameCopy => !named.Any(other => AbilityCardCopies.IsCopy(facts, face, other)),
    };
#pragma warning restore CS8524

    // A card printed in no set is in none, so it shares a set with no card, itself included. Ours.
    private static bool SameSet(ICardFacts facts, string face, string other) =>
        facts.EncounterSet(face) is { Length: > 0 } set && string.Equals(set, facts.EncounterSet(other), StringComparison.Ordinal);
}
