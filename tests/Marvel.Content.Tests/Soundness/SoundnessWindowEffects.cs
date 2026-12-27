using Marvel.Rules.State;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Compares the game that resolved a window ability with the game that did not.</summary>
internal static class SoundnessWindowEffects
{
    /// <summary>Checks what resolving the ability changed.</summary>
    /// <param name="program">The ability.</param>
    /// <param name="games">The finished game that resolved it, the finished game that did not, and whether resolving it searched.</param>
    /// <param name="declared">The areas the engine's query says the ability may change, or null when the query raised.</param>
    /// <param name="failures">Where each broken property is recorded.</param>
    internal static void Check(SoundnessWindowProgram program,
        (SoundnessWindowRun Resolved, SoundnessWindowRun Other, bool Searched) games,
        IReadOnlySet<DeckType>? declared, List<SoundnessFailure> failures)
    {
        var (resolved, other, searched) = games;
        // rr:search: a search that finds nothing has still changed what the searching player knows.
        if (!program.Forced && !searched && SoundnessProbe.Observed(resolved.World) == SoundnessProbe.Observed(other.World))
            failures.Add(new("admission", "offered, and resolving it left the game where declining it does"));
        var cards = SoundnessProbe.PerCard(resolved.World);
        var others = SoundnessProbe.PerCard(other.World);
        if (cards.Any(card => others.TryGetValue(card.Key, out var without)
            && without.Unregistered != card.Value.Unregistered && without.Recorded == card.Value.Recorded))
            failures.Add(new("digest", "resolving it changed damage or tokens the state digest does not record"));
        if (Quiet(other)) CheckOwn(resolved.World, other.World, declared, failures);
    }

    // Whether the game moves no card and changes no damage or token after the window. Only then
    // is every difference the ability's own, and not what the occurrence went on to do.
    private static bool Quiet(SoundnessWindowRun other) =>
        Same(other.AreasAtStop, SoundnessWindowRun.Areas(other.World))
        && other.TokensAtStop == SoundnessProbe.Unregistered(other.World);

    private static void CheckOwn(World resolved, World other, IReadOnlySet<DeckType>? declared, List<SoundnessFailure> failures)
    {
        var cards = SoundnessProbe.PerCard(resolved);
        var others = SoundnessProbe.PerCard(other);
        var moved = Moved(resolved, other, SoundnessWindowRun.Areas(other));
        if (resolved.Cards.Any(card => !moved.Contains(card.ObjectId) && !DeckTypes.IsInPlay(card.Area.Type)
            && cards[card.ObjectId] != others[card.ObjectId]))
            failures.Add(new("play", "resolving it changed a card that stayed outside play"));
        var changed = new SortedSet<DeckType>(moved.SelectMany(card => Types(card, resolved, other)));
        var undeclared = changed.Except(declared ?? changed).ToList();
        if (undeclared.Count > 0)
            failures.Add(new("areas", "changed " + string.Join(",", undeclared) + ", which the query does not declare"));
    }

    // The cards that are somewhere else than in the other game, or that only this game has.
    private static HashSet<int> Moved(World resolved, World other, Dictionary<int, string> otherAreas)
    {
        var areas = SoundnessWindowRun.Areas(resolved);
        return [.. resolved.Cards.Select(card => card.ObjectId)
            .Where(card => !otherAreas.TryGetValue(card, out string? without) || without != areas[card])];
    }

    private static IEnumerable<DeckType> Types(int card, World resolved, World other)
    {
        yield return resolved.Cards[card].Area.Type;
        if (card < other.Cards.Count) yield return other.Cards[card].Area.Type;
    }

    private static bool Same(Dictionary<int, string> before, Dictionary<int, string> after) =>
        before.Count == after.Count && before.All(card => after.TryGetValue(card.Key, out string? area) && area == card.Value);
}
