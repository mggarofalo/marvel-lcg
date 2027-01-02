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
/// <para>
/// <see cref="AbilityCardRelationKind.Hosts"/> and <see cref="AbilityCardRelationKind.NotHosts"/>
/// read which card each referenced card is attached to, in play only (rr:attach-to.1), as the reading holds it.
/// </para>
/// </remarks>
internal static class AbilityCardRelations
{
    // What one reading of the board answers: the cards a reference names, the face a card shows,
    // and whether one card is attached to another.
    private readonly record struct Reading(
        Func<AbilityCardSelection, IReadOnlyList<Card>> Named, Func<Card, string> Face, Func<Card, Card, bool> Attached);

    /// <summary>The test the filter's relations make of a card on the live board; every relation must hold.</summary>
    internal static Func<Card, bool> Live(AbilityCardFilter filter, AbilityQueryContext context) =>
        Test(filter, context.World, context.Source, new(
            reference => AbilityCardFilterReferences.Every(reference, context), card => card.FaceId,
            (attached, host) => DeckTypes.IsInPlay(attached.Area.Type) && attached.Area.Host == host.ObjectId));

    /// <summary>The test on a projected board: a referenced card a projected step took out of play is named no longer.</summary>
    internal static Func<Card, bool> Projected(AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context) =>
        Test(filter, context.World, context.Source, new(
            reference => AbilityCardFilterReferences.ProjectedEvery(reference, state, context), state.FaceOf,
            (attached, host) => ProjectedHost(attached, state, context) == host.ObjectId));

    /// <summary>The test on the board a trace holds.</summary>
    /// <remarks>
    /// A trace carries no hosts, so a relation that reads them raises once an earlier step may
    /// have attached a card, whether or not its reference names a card yet.
    /// </remarks>
    internal static Func<Card, bool> Traced(AbilityCardFilter filter, AbilitySelectorTraceContext trace)
    {
        if (filter.Relations.Any(relation => relation.Kind is AbilityCardRelationKind.NotHosts or AbilityCardRelationKind.Hosts))
            AbilityCardFilterTraces.RequireHostsKnown(trace);
        return Test(filter, trace.Cast.World, trace.Cast.Source, new(
            reference => AbilityCardFilterReferences.TracedEvery(reference, trace), card => card.FaceId,
            (attached, host) => AbilityCardFilterTraces.TraceAttachedTo(attached, host, trace)));
    }

    private static Func<Card, bool> Test(AbilityCardFilter filter, World world, Card source, Reading reading)
    {
        if (filter.Relations.IsEmpty) return static _ => true;
        var tests = filter.Relations.Select(relation => Holds(relation, world.Facts, source, reading)).ToArray();
        return card => tests.All(test => test(card));
    }

    // Each switch over a closed enum has no discard, so a new member is a CS8509
    // build error. CS8524 (an unnamed numeric value) is waived: no lowering makes one.
#pragma warning disable CS8524
    private static Func<Card, bool> Holds(AbilityCardRelation relation, ICardFacts facts, Card source, Reading reading)
    {
        var named = reading.Named(relation.Reference);
        return relation.Kind switch
        {
            AbilityCardRelationKind.SameSet => Shares(named, source, reading, (face, other) => SameSet(facts, face, other), kept: true),
            AbilityCardRelationKind.NotSameSet => Shares(named, source, reading, (face, other) => SameSet(facts, face, other), kept: false),
            AbilityCardRelationKind.SameCopy => Shares(named, source, reading, (face, other) => AbilityCardCopies.IsCopy(facts, face, other), kept: true),
            AbilityCardRelationKind.NotSameCopy => Shares(named, source, reading, (face, other) => AbilityCardCopies.IsCopy(facts, face, other), kept: false),
            AbilityCardRelationKind.NotHosts => card => !named.Any(attached => reading.Attached(attached, card)),
            AbilityCardRelationKind.Hosts => card => named.Any(attached => reading.Attached(attached, card)),
        };
    }
#pragma warning restore CS8524

    // Whether a card shares a printed characteristic with at least one referenced card, or with none.
    private static Func<Card, bool> Shares(
        IReadOnlyList<Card> named, Card source, Reading reading, Func<string, string, bool> shared, bool kept)
    {
        string[] faces = named.Any(LiesFacedown)
            ? throw new RulesNotImplementedException(
                $"'{source.FaceId}' compares a card with one lying facedown, whose set and title no rule says are known")
            : [.. named.Select(reading.Face)];
        return card => faces.Any(other => shared(reading.Face(card), other)) == kept;
    }

    private static bool LiesFacedown(Card card) =>
        !card.FaceUp && (DeckTypes.IsInPlay(card.Area.Type) || card.Area.Type is DeckType.BeneathCardsArea or DeckType.BeneathCardsPile);

    // The card a projection holds a card attached to: none once a step took it out of play, the
    // host a step gave it, else the board's. A projection records that a card entered play but
    // not where, so it raises rather than guess what such a card is attached to.
    private static int ProjectedHost(Card attached, AreaProjectionState state, AbilityAdmissionContext context)
    {
        if (state.Departed.Contains(attached.ObjectId)) return -1;
        if (state.Hosts.TryGetValue(attached.ObjectId, out int host)) return host;
        if (state.Entered.Contains(attached.ObjectId))
            throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' asks what a card a projected step puts into play is attached to");
        return DeckTypes.IsInPlay(attached.Area.Type) ? attached.Area.Host : -1;
    }

    // A card printed in no set is in none, so it shares a set with no card, itself included. Ours.
    private static bool SameSet(ICardFacts facts, string face, string other) =>
        facts.EncounterSet(face) is { Length: > 0 } set && string.Equals(set, facts.EncounterSet(other), StringComparison.Ordinal);
}
