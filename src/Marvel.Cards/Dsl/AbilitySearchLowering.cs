using Marvel.Cards.Run;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers <c>{"search": {"in", "top", "for", "then"}}</c>, and refuses what a search cannot do.</summary>
/// <remarks>
/// rr:search: "When a player is instructed to search for a card, that player is permitted to look
/// at each of the cards in the searched area." The areas are the search's own <c>in</c>, the
/// criteria its <c>for</c>, and <c>then</c> resolves with the card found bound as <c>chosen</c>.
/// A search takes one card: rr:search.1 gives the player the choice among several, and
/// <c>moveCard</c> with <c>cards</c> takes each card a selection outside play finds.
/// </remarks>
internal static class AbilitySearchLowering
{
    internal static AbilityEffect.Search Lower(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "in", "top", "for", "then");
        var filter = AbilityCardFilterLowering.Searched(
            Required(fields, "in", location), location.Child("in"),
            Required(fields, "for", location), location.Child("for"));
        int? top = fields.TryGetValue("top", out var count) ? Top(count, filter, location.Child("top")) : null;
        var then = AbilityEffectLowering.LowerEffect(Required(fields, "then", location), location.Child("then"));
        RefuseNested(then, location.Child("then"));
        return new(filter, top, then);
    }

    /// <summary>Refuses a written shuffle of a deck that the same resolution searches.</summary>
    /// <remarks>
    /// rr:search.3: "If any portion of a deck is searched, upon completion of that card ability,
    /// shuffle that entire deck." The engine shuffles each searched deck once when the ability
    /// completes, so a <c>shuffle</c> of the same deck would shuffle it twice and draw twice
    /// from the seeded stream. A shuffle on a branch that does not search is the card's own
    /// instruction and stays written.
    /// </remarks>
    internal static void Validate(AbilityEffect effect, AbilityLocation location)
    {
        if (Resolutions(effect).Any(decks => (decks.Searched & decks.Shuffled) != 0))
            throw (location with { Path = "effect" }).Error(
                "a searched deck is shuffled when the ability completes (rr:search.3); a written shuffle of it would shuffle it twice");
    }

    // The hidden decks one resolution may search and those it is written to shuffle, as bits
    // by area. The branches of an if and the options of a choose are alternatives; every other
    // step resolves with its children.
    private static IEnumerable<(int Searched, int Shuffled)> Resolutions(AbilityEffect effect) => effect switch
    {
        AbilityEffect.Conditional branch => new[] { branch.Then, branch.Else }
            .SelectMany(taken => taken is null ? [(0, 0)] : Resolutions(taken)).Distinct(),
        AbilityEffect.Choose choose => choose.Options.SelectMany(Resolutions).Distinct(),
        _ => AbilityEffectStructure.AllEffectChildren(effect).Aggregate(
            (IEnumerable<(int Searched, int Shuffled)>)[Own(effect)],
            (resolutions, child) => resolutions.SelectMany(_ => Resolutions(child),
                (so, more) => (so.Searched | more.Searched, so.Shuffled | more.Shuffled)).Distinct().ToList()),
    };

    private static (int Searched, int Shuffled) Own(AbilityEffect effect) => effect switch
    {
        AbilityEffect.Search search => (Hidden(search.For.Areas), 0),
        AbilityEffect.MoveCard { Cards: AbilityCardSelection.Filtered { Filter: var filter } } => (Hidden(filter.Areas), 0),
        AbilityEffect.InitializeAuxiliaryDeck { Cards: AbilityCardSelection.Filtered { Filter: var filter } } => (Hidden(filter.Areas), 0),
        AbilityEffect.Shuffle shuffle => (0, Hidden([shuffle.Area])),
        _ => (0, 0),
    };

    private static int Hidden(IEnumerable<AbilitySearchArea> areas) =>
        areas.Where(AbilityCardFilter.IsHidden).Aggregate(0, (bits, area) => bits | 1 << (int)area);

    // rr:search: the top cards of a deck are a portion of it, and only a deck has a top.
    // ruling:b216c9af67e04d26: the entire deck is still shuffled afterwards.
    private static int Top(AbilityValue value, AbilityCardFilter filter, AbilityLocation location)
    {
        if (filter.Areas is not [AbilitySearchArea.YourDeck or AbilitySearchArea.EncounterDeck])
            throw location.Error("only one deck has top cards to search; expected 'in' to name yourDeck or encounterDeck alone");
        return AbilityCostLowering.PositiveCount(value, location);
    }

    // A found card is chosen only while then resolves, and one resolution binds one chosen card,
    // so then holds no choice and no search of its own. The refusal is ours.
    private static void RefuseNested(AbilityEffect effect, AbilityLocation location)
    {
        if (effect is AbilityEffect.Search || AbilityChoiceAnalysis.IsChoice(effect))
            throw location.Error($"a search's then holds no choice and no search; found '{effect.OperationName()}'");
        foreach (var child in AbilityEffectStructure.AllEffectChildren(effect)) RefuseNested(child, location);
    }
}
