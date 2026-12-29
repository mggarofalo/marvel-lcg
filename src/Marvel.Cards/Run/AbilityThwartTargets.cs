using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The schemes a card ability's thwart may target: the thwart effect's one answer.</summary>
/// <remarks>
/// A card selector names schemes by what they are; whether one may be thwarted is decided here,
/// for the thwart that would target it. rr:patrol.1: "The engaged player cannot thwart the main
/// scheme." rr:crisis-icon.1: "Player cards cannot remove threat from the main scheme."
/// rr:thwart.1.1 asks for "a scheme with at least one threat". <see cref="BasicPowers.Thwartable(World, Marvel.Rules.State.ICardFacts, int, IReadOnlySet{string})"/>
/// holds those three for a basic thwart and for a card's. A choice keeps only the candidates its
/// thwart may target, and a thwart that takes a pool of schemes narrows the pool here, so no
/// selector repeats the rule. Threat removed without a thwart is not bound by patrol:
/// <c>removeThreat</c> applies the crisis icon itself.
/// </remarks>
internal static class AbilityThwartTargets
{
    /// <summary>The schemes of a pool that a thwart <paramref name="source"/>'s ability makes for <paramref name="player"/> may target, in the pool's order.</summary>
    internal static IReadOnlyList<Card> Among(IEnumerable<Card> pool, World world, int player, Card source)
    {
        var legal = Legal(world, player, source);
        return [.. pool.Where(card => legal.Contains(card.ObjectId))];
    }

    /// <summary>The schemes of a projected pool the thwart may target on the board an ability's earlier steps leave.</summary>
    /// <remarks>
    /// A scheme in play is judged as the board holds it, which no projected step changes here. A
    /// side scheme a projected step puts into play is kept: patrol and the crisis icon bind only
    /// the main scheme.
    /// </remarks>
    internal static IReadOnlyList<Card> Projected(
        IEnumerable<Card> pool, AreaProjectionState state, World world, int player, Card source)
    {
        var legal = Legal(world, player, source);
        return [.. pool.Where(card => legal.Contains(card.ObjectId)
            || state.Entered.Contains(card.ObjectId)
                && EffectiveCards.Kind(card, world.Facts) == CardKind.EncounterSideScheme)];
    }

    /// <summary>The schemes a thwart <paramref name="source"/>'s ability makes may target, less what its performer ignores.</summary>
    internal static HashSet<int> Legal(World world, int player, Card source) =>
        [.. BasicPowers.Thwartable(world, world.Facts, player,
            AbilityIgnores.Performed(world, player, source, Ignorable.None)).Select(card => card.ObjectId)];
}
