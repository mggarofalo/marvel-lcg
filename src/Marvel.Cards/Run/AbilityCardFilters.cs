using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;

namespace Marvel.Cards.Run;

/// <summary>What the general card selector selects among the cards in play, live and projected.</summary>
/// <remarks>
/// <para>
/// This is the owner of <see cref="AbilityCardFilter"/> semantics; every analysis asks it, or the
/// two readings beside it, rather than reading the filter's fields. It reads only cards in play
/// (rr:in-play-and-out-of-play.4) and only their public characteristics: effective kind, current
/// traits, current title, controller, owner, the player a minion is engaged with, the card
/// another is attached to and the card a scenario pairs with another
/// (<see cref="AbilityCardFilterCorrespondence"/>).
/// <see cref="AbilityCardFilterAreas"/> reads the areas outside play a filter names, and
/// <see cref="AbilityCardFilterTraces"/> answers for a trace; both ask the criteria here. It draws nothing.
/// </para>
/// <para>
/// The order of the cards in play is <see cref="AbilityCardOrder"/>'s: the identities in player
/// order, then every other card as the board holds it. It is ours.
/// </para>
/// </remarks>
internal static class AbilityCardFilters
{
    /// <summary>Every minion in play; rr:minion.3 engages each with a player.</summary>
    internal static AbilityCardSelection.Filtered Minions { get; } = new AbilityCardSelection.Filtered(new([CardKind.Minion]));

    /// <summary>Every villain in play, leaders included (pack:mc56:leaders).</summary>
    internal static AbilityCardSelection.Filtered Villains { get; } = new AbilityCardSelection.Filtered(new([CardKind.EncounterVillain]));

    /// <summary>Every enemy in play: rr:enemy, "An enemy is a minion or villain."</summary>
    internal static AbilityCardSelection.Filtered Enemies { get; } =
        new AbilityCardSelection.Filtered(new([CardKind.EncounterVillain, CardKind.Minion]));

    /// <summary>Every scheme in play: rr:scheme-card-type names main schemes, player side schemes and side schemes.</summary>
    internal static AbilityCardSelection.Filtered Schemes { get; } =
        new AbilityCardSelection.Filtered(new([CardKind.MainScheme, CardKind.EncounterSideScheme]));

    // pack:mc11:game-areas: a card the source cannot affect is never selected.
    internal static IReadOnlyList<Card> Live(AbilityCardFilter filter, AbilityQueryContext context) =>
        filter.OutOfPlay ? AbilityCardFilterAreas.Open(filter, context)
            : [.. Board(filter, context).Where(card => HasTraits(filter, card, context.World)).Where(AbilityTitleReferences.Live(filter, context))];

    /// <summary>The live cards meeting every criterion but the traits and the cards a shared title refers to, which a projection decides itself.</summary>
    internal static IEnumerable<Card> Board(AbilityCardFilter filter, AbilityQueryContext context)
    {
        var cards = InPlay(filter, context);
        if (!filter.ReadsCorrespondence) return cards;
        int paired = AbilityCardFilterCorrespondence.Live(filter, context)?.ObjectId ?? -1;
        return cards.Where(card => card.ObjectId == paired);
    }

    // The cards in play meeting every criterion but the traits and the corresponding card.
    private static IEnumerable<Card> InPlay(AbilityCardFilter filter, AbilityQueryContext context)
    {
        if (filter.OutOfPlay) throw new InvalidOperationException("A selection outside play has no cards in play");
        // An encounter card's ability has no resolving player; only a filter on one asks for it.
        int you = filter.ReadsResolver ? AbilityCardQueries.Resolver(context) : -1;
        int engaged = EngagedPlayer(filter, context);
        var except = Excluded(filter, context);
        var related = AbilityCardRelations.Live(filter, context);
        return AbilityCardOrder.InPlay(context.World, AreasInPlay(filter, context)
            .SelectMany(area => area.Cards)
            .Where(card => Places.CanAffect(context.World, context.Source, card))
            .Where(card => !except.Contains(card.ObjectId)
                && Printed(filter, card, context.World)
                && (!filter.ControlledByYou || CardControl.ControllerOf(context.World, card) == you)
                && (!filter.OwnedByYou || card.Owner == you)
                && InPlace(filter, card, engaged, context)
                && !AbilityCardOrder.IsEliminatedIdentity(context.World, card))
            .Where(related));
    }

    // The areas in play the filter reads: every one, or those a named host carries. A reference
    // that names no card in play has nothing attached.
    private static IEnumerable<Area> AreasInPlay(AbilityCardFilter filter, AbilityQueryContext context)
    {
        var areas = context.World.Areas.Where(area => DeckTypes.IsInPlay(area.Type));
        if (!filter.ReadsAttachment) return areas;
        return HostOf(filter, context) is { } host ? areas.Where(area => area.Host == host) : [];
    }

    private static bool InPlace(AbilityCardFilter filter, Card card, int engaged, AbilityQueryContext context) =>
        (!filter.ReadsEngagement || EngagedWith(card) == engaged)
        && AbilityCardFilterPlayAreas.Keeps(filter, card.Area.PlayArea, context);

    /// <summary>The cards a projected board selects: the live board less what left, with what entered.</summary>
    /// <remarks>
    /// A projection records that a card entered play but not where, so it cannot say who controls it.
    /// A filter on control that an entering card would otherwise meet refuses rather than guess. It
    /// does record whom a minion engages, so engagement is read from it where it says.
    /// </remarks>
    internal static List<Card> Projected(
        AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context)
    {
        if (filter.OutOfPlay) return ProjectedOutsidePlay(filter, state, context);
        var except = Excluded(filter, context.Query);
        var entered = state.Entered.Select(id => context.World.Cards[id])
            .Where(card => !state.Departed.Contains(card.ObjectId) && !except.Contains(card.ObjectId)
                && Printed(filter, card, context.World)
                && (!filter.OwnedByYou || card.Owner == AbilityCardQueries.Resolver(context.Query)))
            .ToList();
        if ((filter.ReadsControl || filter.ReadsPlayArea) && entered.Count > 0)
            throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' selects by control or play area a card a projected step puts into play");
        // The projection answers the relations itself, from the cards its references name on it.
        var related = AbilityCardRelations.Projected(filter, state, context);
        filter = filter with { Relations = [] };
        var unengaged = filter with { EngagedWith = null, PlayArea = null, AttachedTo = null, CorrespondingTo = null };
        int engaged = EngagedPlayer(filter, context.Query);
        var inPlay = AbilityProjectedFaces.Turned(filter, state, context,
                Board(unengaged, context.Query).Where(card => !state.Departed.Contains(card.ObjectId)))
            .Concat(entered).DistinctBy(card => card.ObjectId)
            .Where(card => !filter.ReadsEngagement
                || state.EngagedWith.GetValueOrDefault(card.ObjectId, EngagedWith(card)) == engaged);
        return [.. ProjectedCorresponding(filter, state, context, ProjectedAttached(filter, state, context, inPlay))
            .Where(card => AbilityCardFilterPlayAreas.Keeps(
                filter, AbilityCardFilterPlayAreas.Projected(card, state, context.World), context.Query))
            .Where(card => ProjectedTraits(filter, card, state, context))
            .Where(related).Where(AbilityTitleReferences.Projected(filter, state, context))];
    }

    private static List<Card> ProjectedOutsidePlay(
        AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context)
    {
        AbilityCardFilterAreas.RequireBeneathUnchanged(filter, context);
        // The cards beneath a host that a projected step took out of play are no longer beneath it.
        if (filter.ReadsAttachment && ProjectedHost(filter, state, context) is null) return [];
        var related = AbilityCardRelations.Projected(filter, state, context);
        return [.. AbilityOpenAreaProjection.Cards(filter with { Relations = [] }, state, context.Query).Where(related)];
    }

    // The cards the projection holds attached to the host the filter names, where it names one.
    private static IEnumerable<Card> ProjectedAttached(
        AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context, IEnumerable<Card> cards)
    {
        if (!filter.ReadsAttachment) return cards;
        return ProjectedHost(filter, state, context) is { } host
            ? cards.Where(card => state.Hosts.GetValueOrDefault(card.ObjectId, card.Area.Host) == host) : [];
    }

    // The card the projection holds corresponding to the card the filter names, where it names one.
    private static IEnumerable<Card> ProjectedCorresponding(
        AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context, IEnumerable<Card> cards)
    {
        if (!filter.ReadsCorrespondence) return cards;
        int paired = AbilityCardFilterCorrespondence.Projected(filter, state, context)?.ObjectId ?? -1;
        return cards.Where(card => card.ObjectId == paired);
    }

    /// <summary>The object id of the card the filter's <see cref="AbilityCardFilter.AttachedTo"/> names, if it names one.</summary>
    /// <remarks>
    /// The one place the reference is resolved. rr:attach-to.1: a card stays attached while "the
    /// element it is attached to" is in play, so a reference to a card outside play names no host.
    /// </remarks>
    internal static int? HostOf(AbilityCardFilter filter, AbilityQueryContext context) =>
        filter.AttachedTo is { } reference && new AbilitySelectorEvaluation(context).Find(reference) is { } host
            && DeckTypes.IsInPlay(host.Area.Type) ? host.ObjectId : null;

    // The host as a projected board holds it: gone once a step takes it out of play, gone as
    // "this" once the source is a new copy (rr:leaves-play.1), and the villain's next stage once a
    // step defeats a stage (rr:villain-defeat.3.2: attachments "carry over to the new stage").
    private static int? ProjectedHost(AbilityCardFilter filter, AreaProjectionState state, AbilityAdmissionContext context)
    {
        if (AbilityCardFilterReferences.Projected(filter.AttachedTo!, state, context) is not { } host
            || state.Departed.Contains(host.ObjectId)) return null;
        return DeckTypes.IsInPlay(host.Area.Type) || state.Entered.Contains(host.ObjectId) ? host.ObjectId : null;
    }

    /// <summary>Whether a card meets the filter's kind, title, set, classification and form criteria.</summary>
    internal static bool Printed(AbilityCardFilter filter, Card card, World world) =>
        Printed(filter, EffectiveCards.Kind(card, world.Facts), EffectiveCards.Title(card, world.Facts))
        && PrintedOn(filter, card.FaceId, world, card)
        && (filter.FaceUp is not { } faceUp || card.FaceUp == faceUp)
        && (filter.Form is null || card.FaceUp == (filter.FaceUp ?? true) && GrantsForm(filter, card.FaceId, world.Facts));

    /// <summary>Whether a face meets the filter's set, nemesis-minion, classification and printed-value criteria, which no effect changes.</summary>
    /// <remarks>Given the card showing the face, a printed value is the one a temporary profile defines for it.</remarks>
    internal static bool PrintedOn(AbilityCardFilter filter, string face, World world, Card? card = null) =>
        (filter.Set is null || string.Equals(world.Facts.EncounterSet(face), filter.Set, StringComparison.Ordinal))
        && (!filter.NemesisMinion || world.Facts.IsNemesisMinion(face))
        && AbilityCardPrintedCriteria.ClassAndResource(filter, face, world.Facts)
        && (filter.Value is not { } value || AbilityStatisticReading.PrintedOn(world, value, face, card) >= value.AtLeast);

    /// <summary>Whether a showing face grants the form the filter asks for: an identity face its own, another face its keyword's.</summary>
    internal static bool GrantsForm(AbilityCardFilter filter, string face, ICardFacts facts) =>
        filter.Form is null || string.Equals(Forms.OfFace(face, facts) ?? facts.FormKeyword(face), filter.Form, StringComparison.Ordinal);

    /// <summary>Whether a card of this kind and title meets the filter's kind and title criteria.</summary>
    internal static bool Printed(AbilityCardFilter filter, CardKind kind, string title) =>
        (filter.Kinds.IsEmpty || filter.Kinds.Any(kept => Keeps(kept, kind)))
        && (filter.Title is null || string.Equals(title, filter.Title, StringComparison.Ordinal));

    // pack:mc56:leaders: a leader functions as a villain. rr:player-side-scheme.5: "side schemes"
    // include player side schemes.
    private static bool Keeps(CardKind kept, CardKind kind) => kept switch
    {
        CardKind.EncounterVillain => CardKinds.IsVillain(kind),
        CardKind.EncounterSideScheme => kind is CardKind.EncounterSideScheme or CardKind.PlayerSideScheme,
        _ => kind == kept,
    };

    // rr:player-s-play-area.3: a minion engaged with a player is in that player's play area.
    private static int EngagedWith(Card card) =>
        card.Area.Type == DeckType.EngagedEnemiesArea && card.Area.PlayArea.IsPlayers ? card.Area.PlayArea.Player : -1;

    private static int EngagedPlayer(AbilityCardFilter filter, AbilityQueryContext context) => filter.EngagedWith switch
    {
        null => -1,
        AbilityPlayer.You => AbilityCardQueries.Resolver(context),
        _ => AbilityCardQueries.ChosenPlayer(context).Owner,
    };

    /// <summary>Whether a card meets the filter's trait criteria on the board as it stands.</summary>
    internal static bool HasTraits(AbilityCardFilter filter, Card card, World world) =>
        (filter.Trait is null || Traits.Has(world, card, filter.Trait, world.Facts))
        && (filter.NotTrait is null || !Traits.Has(world, card, filter.NotTrait, world.Facts));

    private static bool ProjectedTraits(
        AbilityCardFilter filter, Card card, AreaProjectionState state, AbilityAdmissionContext context) =>
        (filter.Trait is null || state.HasTrait(context, card, filter.Trait))
        && (filter.NotTrait is null || !state.HasTrait(context, card, filter.NotTrait));

    /// <summary>The object ids of the cards the filter leaves out: the one card a binding or name names, or the cards a receipt still names.</summary>
    internal static HashSet<int> Excluded(AbilityCardFilter filter, AbilityQueryContext context) => filter.Except switch
    {
        AbilityCardSelection.Bound bound => AbilityCardQueries.Named(bound, context) is { } card ? [card.ObjectId] : [],
        AbilityCardSelection.Named named =>
            [.. context.Names.Every(named, context.World, context.Source).Select(card => card.ObjectId)],
        AbilityCardSelection.Receipt receipt =>
            [.. context.Receipts.Current(receipt.Of, context.World, context.Source).Select(card => card.ObjectId)],
        _ => [],
    };
}