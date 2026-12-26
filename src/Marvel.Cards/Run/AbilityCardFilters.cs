using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;

namespace Marvel.Cards.Run;

/// <summary>What the general card selector selects, live, projected and traced.</summary>
/// <remarks>
/// <para>
/// This is the one owner of <see cref="AbilityCardFilter"/> semantics; every analysis asks it rather
/// than reading the filter's fields. It reads only cards in play (rr:in-play-and-out-of-play.4) and
/// only their public characteristics: effective kind, current traits, current title, controller and
/// owner. It never reads a deck, a hand or a facedown card out of play, so it reveals nothing and
/// draws nothing.
/// </para>
/// <para>
/// The order is ours: the board's physical order, area by area as the world holds them and each
/// area from its first card to its last. It is a function of the board alone.
/// </para>
/// </remarks>
internal static class AbilityCardFilters
{
    /// <summary>Every minion in play; rr:minion.3 engages each with a player.</summary>
    internal static AbilityCardSelection Minions { get; } = new AbilityCardSelection.Filtered(new([CardKind.Minion]));

    // pack:mc11:game-areas: a card the source cannot affect is never selected.
    internal static IReadOnlyList<Card> Live(AbilityCardFilter filter, AbilityQueryContext context) =>
        [.. Board(filter, context).Where(card => HasTraits(filter, card, context.World))];

    /// <summary>The live cards meeting every criterion but the traits, which a projection decides itself.</summary>
    internal static IEnumerable<Card> Board(AbilityCardFilter filter, AbilityQueryContext context)
    {
        // An encounter card's ability has no resolving player; only a filter on one asks for it.
        int you = filter.ReadsResolver ? AbilityCardQueries.Resolver(context) : -1;
        int except = Excluded(filter, context);
        return context.World.Areas.Where(area => DeckTypes.IsInPlay(area.Type))
            .SelectMany(area => area.Cards)
            .Where(card => Places.CanAffect(context.World, context.Source, card))
            .Where(card => card.ObjectId != except
                && Printed(filter, card, context.World)
                && (!filter.ControlledByYou || CardControl.ControllerOf(context.World, card) == you)
                && (!filter.OwnedByYou || card.Owner == you));
    }

    /// <summary>The cards a projected board selects: the live board less what left, with what entered.</summary>
    /// <remarks>
    /// A projection records that a card entered play but not where, so it cannot say who controls it.
    /// A filter on control that an entering card would otherwise meet refuses rather than guess.
    /// </remarks>
    internal static List<Card> Projected(
        AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context)
    {
        int except = Excluded(filter, context.Query);
        var entered = state.Entered.Select(id => context.World.Cards[id])
            .Where(card => !state.Departed.Contains(card.ObjectId) && card.ObjectId != except
                && Printed(filter, card, context.World)
                && (!filter.OwnedByYou || card.Owner == AbilityCardQueries.Resolver(context.Query)))
            .ToList();
        if (filter.ReadsControl && entered.Count > 0)
            throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' selects by control a card a projected step puts into play");
        return [.. Board(filter, context.Query).Where(card => !state.Departed.Contains(card.ObjectId))
            .Concat(entered).DistinctBy(card => card.ObjectId)
            .Where(card => ProjectedTraits(filter, card, state, context))];
    }

    /// <summary>Whether a traced candidate meets the filter on the traced board.</summary>
    internal static bool TraceMatches(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace) =>
        DeckTypes.IsInPlay(candidate.Area.Type)
        && candidate.ObjectId != Excluded(filter, trace.Cast.Context.Query)
        && Printed(filter, candidate, trace.Cast.World)
        && TracePlayers(filter, candidate, trace)
        && TraceTraits(filter, candidate, trace);

    private static bool TracePlayers(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace)
    {
        if (!filter.ReadsResolver) return true;
        int you = AbilityInitiationPrimitives.Resolver(trace.Cast);
        return (!filter.ControlledByYou || TraceController(candidate, trace) == you)
            && (!filter.OwnedByYou || candidate.Owner == you);
    }

    private static bool TraceTraits(AbilityCardFilter filter, Card candidate, AbilitySelectorTraceContext trace) =>
        (filter.Trait is null || TraceHasTrait(candidate, filter.Trait, trace))
        && (filter.NotTrait is null || !TraceHasTrait(candidate, filter.NotTrait, trace));

    /// <summary>Every card a trace could find meeting the filter: the whole board in play.</summary>
    internal static IEnumerable<Card> TraceCandidates(AbilityAdmissionScope cast) =>
        cast.World.Areas.Where(area => DeckTypes.IsInPlay(area.Type)).SelectMany(area => area.Cards);

    /// <summary>Whether membership can change while an ability resolves, so a trace must follow it.</summary>
    /// <remarks>Control moves with a card's placement and traits can be gained; a kind or title does not change.</remarks>
    internal static bool MembershipCanChange(AbilityCardFilter filter) => filter.ReadsControl || filter.ReadsTraits;

    /// <summary>Whether a player's change of form can change membership (rr:form-change-form).</summary>
    internal static bool ReadsForm(AbilityCardFilter filter) =>
        filter.Kinds.Contains(CardKind.Hero) || filter.Kinds.Contains(CardKind.AlterEgo);

    private static bool Printed(AbilityCardFilter filter, Card card, World world) =>
        (filter.Kinds.IsEmpty || filter.Kinds.Contains(EffectiveCards.Kind(card, world.Facts)))
        && (filter.Title is null || string.Equals(EffectiveCards.Title(card, world.Facts), filter.Title, StringComparison.Ordinal));

    private static bool HasTraits(AbilityCardFilter filter, Card card, World world) =>
        (filter.Trait is null || Traits.Has(world, card, filter.Trait, world.Facts))
        && (filter.NotTrait is null || !Traits.Has(world, card, filter.NotTrait, world.Facts));

    private static bool ProjectedTraits(
        AbilityCardFilter filter, Card card, AreaProjectionState state, AbilityAdmissionContext context) =>
        (filter.Trait is null || state.HasTrait(context, card, filter.Trait))
        && (filter.NotTrait is null || !state.HasTrait(context, card, filter.NotTrait));

    private static bool TraceHasTrait(Card candidate, string trait, AbilitySelectorTraceContext trace) =>
        AbilityRepeatedCharacteristicTrace.TraceHasTrait(candidate, trait, trace.Cast, trace.Discarded, trace.Traits);

    // A player card is controlled by the player whose play area holds it, which a trace may have moved.
    private static int TraceController(Card candidate, AbilitySelectorTraceContext trace) =>
        CardControl.IsPlayerCard(trace.Cast.World.Facts, candidate)
            ? AbilityRepeatedSelectorTrace.TracePlayAreaPlayer(candidate, trace.Engagement)
            : CardControl.ControllerOf(trace.Cast.World, candidate);

    private static int Excluded(AbilityCardFilter filter, AbilityQueryContext context) =>
        filter.Except is { } binding && AbilityCardQueries.Named(binding, context) is { } card ? card.ObjectId : -1;
}
