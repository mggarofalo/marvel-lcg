using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

// One evaluation owns its observations. Nested selections share this local
// collector; separate evaluations cannot change each other's bindings or output.
internal sealed class AbilitySelectorEvaluation(
    AbilityQueryContext context, AbilitySingularAreaAdmission? admitSingularArea = null)
{
    private readonly List<InformationKind> information = [];

    internal AbilityQueryResult<T> Result<T>(T value) => new(value, [.. information]);

    internal Card? Find(AbilityCardSelection selector)
    {
        RefuseTaken(selector);
        if (selector is AbilityCardSelection.FirstAvailable fallback) return FindFirstAvailable(fallback);
        if (selector is AbilityCardSelection.Bound bound) return AbilityCardQueries.Named(bound, context);
        if (selector is AbilityCardSelection.Named named) return context.Names.Named(named, context.World, context.Source);
        if (selector is AbilityCardSelection.Titled titled) return FindTitle(titled);
        if (selector is AbilityCardSelection.Query
            {
                Kind:
            AbilityCardQuery.Villain or AbilityCardQuery.MainScheme or AbilityCardQuery.InvocationTop
            } query)
            return FindQuery(query);
        if (selector is AbilityCardSelection.Last last)
        {
            if (admitSingularArea is not null && !admitSingularArea(AbilitySelectionAreaReads.For(last)))
                return null;
            return LastCard(Every(last.Cards));
        }
        if (selector is AbilityCardSelection.Filtered selected) return FindSelected(selected);
        return FindNamedPlace(selector);
    }

    /// <summary>The cards an amount reads a value from: every card the general selector selects, or the one card a reference names.</summary>
    /// <remarks>
    /// The general selector names a set, so an amount over it measures each card selected and
    /// never asks which one; a binding or a named reference is one card or none. That split is ours.
    /// </remarks>
    internal IReadOnlyList<Card> Measured(AbilityCardSelection selector) =>
        selector is AbilityCardSelection.Filtered or AbilityCardSelection.Receipt ? Every(selector) : Find(selector) is { } card ? [card] : [];

    private Card? FindNamedPlace(AbilityCardSelection selector)
    {
        // A player's identity area holds exactly one card, their identity.
        if (selector is AbilityCardSelection.InPlayerArea { Area: DeckType.HeroArea } identity)
            return Every(identity).SingleOrDefault();
        if (selector is AbilityCardSelection.Receipt receipt) return Only(Every(receipt));
        if (selector is AbilityCardSelection.DefeatedAllyInYourDiscardPile)
            return AbilityDefeatedAllySelection.Find(context);
        throw new RulesNotImplementedException(
            $"'{context.Source.FaceId}' uses a selector whose single-card resolution is not implemented");
    }

    private Card? FindQuery(AbilityCardSelection.Query query)
    {
        if (query.Kind == AbilityCardQuery.InvocationTop && admitSingularArea is not null
            && !admitSingularArea(AbilitySelectionAreaReads.For(query))) return null;
        return Every(query).SingleOrDefault();
    }

    // rr:choose-game-element.1: several matching cards are the player's choice, which chooseCard
    // asks; an effect that names one card and finds several raises rather than choose.
    // The general selector names a set; where an effect acts on one card it is that set's only card.
    private Card? FindSelected(AbilityCardSelection.Filtered selected)
    {
        if (selected.Filter.OutOfPlay && admitSingularArea is not null
            && !admitSingularArea(AbilitySelectionAreaReads.For(selected)))
            return null;
        return Only(AbilityCardFilters.Live(selected.Filter, context));
    }

    private Card? Only(IReadOnlyList<Card> found) => found.Count switch
    {
        0 => null,
        1 => found[0],
        _ => throw new RulesNotImplementedException(
            $"'{context.Source.FaceId}' names one card and {found.Count} cards match; "
            + "rr:choose-game-element.1 gives the player that choice, which only chooseCard asks"),
    };

    private Card? FindTitle(AbilityCardSelection.Titled titled)
    {
        var found = AbilityCardQueries.ReferencedByTitle(titled.Title, context);
        return found.Count switch
        {
            0 => null,
            1 => found[0],
            _ => throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' refers to {found.Count} cards titled '{titled.Title}' where one card is required"),
        };
    }

    private Card? FindFirstAvailable(AbilityCardSelection.FirstAvailable fallback)
    {
        foreach (var option in fallback.Options)
            if (Every(option).Count > 0) return Find(option);
        return null;
    }

    internal IReadOnlyList<Card> Every(AbilityCardSelection selector) => selector switch
    {
        AbilityCardSelection.FirstAvailable fallback => fallback.Options.Select(Every).FirstOrDefault(cards => cards.Count > 0) ?? [],
        AbilityCardSelection.Union union => AbilityCardUnions.Of(union, Every),
        // A binding is one card or none; a name is the cards it was bound to that are still those copies.
        AbilityCardSelection.Bound => Find(selector) is { } card ? [card] : [],
        AbilityCardSelection.Named named => context.Names.Every(named, context.World, context.Source),
        AbilityCardSelection.Receipt receipt => context.Receipts.Current(receipt.Of, context.World, context.Source),
        AbilityCardSelection.StatusCardsOn statuses => StatusCardsOn(statuses),
        AbilityCardSelection.Query query => AbilityCardQueries.Cards(query.Kind, context),
        AbilityCardSelection.Filtered { Filter.ReadsHiddenArea: true } => RefuseTaken(selector),
        AbilityCardSelection.Filtered select => AbilityCardFilters.Live(select.Filter, context),
        AbilityCardSelection.DefeatedAllyInYourDiscardPile => AbilityDefeatedAllySelection.Every(context),
        AbilityCardSelection.Titled titled => AbilityCardQueries.ReferencedByTitle(titled.Title, context),
        AbilityCardSelection.EnemiesWithTrait trait => [.. context.World.Areas
            .Where(area => area.Type is DeckType.VillainArea or DeckType.EngagedEnemiesArea)
            .SelectMany(area => area.Cards)
            .Where(card => Rules.State.Traits.Of(context.World, card, context.World.Facts).Contains(trait.Trait, StringComparer.Ordinal))],
        AbilityCardSelection.WithTrait or AbilityCardSelection.WithStatus => FilterEvery(selector),
        AbilityCardSelection.InObjectIdOrder ordered => [.. Every(ordered.Cards).OrderBy(card => card.ObjectId)],
        AbilityCardSelection.DefeatedWithProfile defeated => [.. context.Occurrence.Defeats
            .Where(fact => fact.ProfileId == defeated.Profile && (defeated.FaceUp is not { } faceUp || fact.WasFaceDown != faceUp))
            .Select(fact => (Fact: fact, Card: context.World.Cards[fact.Card]))
            .Where(pair => pair.Card.Incarnation == pair.Fact.Incarnation
                && !DeckTypes.IsInPlay(pair.Card.Area.Type) && pair.Card.Area.Type != DeckType.RemovedArea)
            .Select(pair => pair.Card)],
        AbilityCardSelection.Last last => LastCard(Every(last.Cards)) is { } lastCard ? [lastCard] : [],
        AbilityCardSelection.InPlayerArea area => PlayerAreaCards(area.Area, Player(area.Player)),
        AbilityCardSelection.WithMatchingPlayerArea filtered => MatchingPlayerArea(filtered),
        AbilityCardSelection.WithoutAnotherCopyAttached unoccupied => [.. Every(unoccupied.Cards)
            .Where(candidate => !context.World.Areas.Where(area => area.Host == candidate.ObjectId)
                .SelectMany(area => area.Cards)
                .Any(attached => attached.ObjectId != context.Source.ObjectId
                    && string.Equals(context.World.Facts.Title(attached.FaceId), context.World.Facts.Title(context.Source.FaceId), StringComparison.Ordinal)))],
        AbilityCardSelection.Discardable discardable => [.. Every(discardable.Cards).Where(card => Rules.Play.Discard.CanDiscardFromPlay(card, context.World.Facts) && CanRemove(discardable.Cards, card))],
        AbilityCardSelection.Ranked ranked => Ranked(ranked),
        AbilityCardSelection.TopOf or AbilityCardSelection.AtRandom => RefuseTaken(selector),
        _ => throw new InvalidOperationException("Unknown compiled card selection"),
    };

    // A deck top is hidden, a random draw consumes the seeded stream, and a selection that names a
    // deck searches it, so only the action that takes these cards reads them (AbilityTakenCards).
    private static IReadOnlyList<Card> RefuseTaken(AbilityCardSelection selector) =>
        AbilityTakenCardsAdmission.Hidden(selector)
            ? throw new InvalidOperationException("A deck top, random cards or the cards of a hidden area are read only by the action that takes them")
            : [];

    private IReadOnlyList<Card> StatusCardsOn(AbilityCardSelection.StatusCardsOn selection)
    {
        var host = AbilityCardQueries.Named(selection.Host, context);
        if (host is null || !DeckTypes.IsInPlay(host.Area.Type)
            || !CardKinds.IsCharacter(EffectiveCards.Kind(host, context.World.Facts))) return [];
        // rr:status-cards: a physical status is placed "on that character".
        // Stable object-id ordering is an engine choice, never an automatic answer.
        return [.. context.World.Areas.Where(area => area.Type == DeckType.StatusArea
                && area.Host == host.ObjectId).SelectMany(area => area.Cards)
            .Where(card => selection.Statuses.IsEmpty || selection.Statuses.Contains(card.FaceId))
            .OrderBy(card => card.ObjectId)];
    }

    private IReadOnlyList<Card> FilterEvery(AbilityCardSelection selector) => selector switch
    {
        AbilityCardSelection.WithTrait trait => [.. Every(trait.Cards)
            .Where(card => Rules.State.Traits.Has(context.World, card, trait.Trait, context.World.Facts) != trait.Exclude)],
        AbilityCardSelection.WithStatus status => [.. Every(status.Cards)
            .Where(card => DeckTypes.IsInPlay(card.Area.Type)
                && Statuses.Afflicted(context.World, context.World.Facts, card, status.Status))],
        _ => throw new InvalidOperationException("Unknown compiled card filter"),
    };

    private static Card? LastCard(IReadOnlyList<Card> cards) => cards.Count == 0 ? null : cards[^1];

    private int Player(AbilityPlayer player) => player switch
    {
        AbilityPlayer.You => AbilityCardQueries.Resolver(context),
        AbilityPlayer.ChosenPlayer => AbilityCardQueries.ChosenPlayer(context).Owner,
        AbilityPlayer.Controller => AbilityCardQueries.ControllerOf(context.World, context.Source),
        AbilityPlayer.FirstPlayer => context.World.FirstPlayer,
        AbilityPlayer.Defeater => AbilityCardQueries.DefeatingPlayer(context),
        AbilityPlayer.TriggerPlayer => context.Occurrence.Player,
        AbilityPlayer.EngagedPlayer => context.Source.Area.PlayArea.Player,
        AbilityPlayer.ActivatedOrEngagedPlayer => AbilityCardQueries.ActivatedAgainst(context.World, context.Source)
            ?? context.Source.Area.PlayArea.Player,
        _ => throw new InvalidOperationException("Unknown player relation"),
    };

    private IReadOnlyList<Card> PlayerAreaCards(DeckType type, int player) =>
        [.. context.World.Areas.Where(area => area.Type == type
                && area.PlayArea == PlayArea.Of(player))
            .SelectMany(area => area.Cards)];

    private IReadOnlyList<Card> MatchingPlayerArea(AbilityCardSelection.WithMatchingPlayerArea selection) =>
        [.. Every(selection.Cards).Where(identity =>
            context.World.Seats.FirstOrDefault(seat => seat.IdentityCard == identity) is { } seat
            && PlayerAreaCards(selection.Area, seat.Index).Any(card =>
                (selection.Kind is null || EffectiveCards.Kind(card, context.World.Facts) == selection.Kind)
                && (selection.Trait is null || Rules.State.Traits.Has(
                    context.World, card, selection.Trait, context.World.Facts))))];

    /// <summary>The cards of one searched area, from its first card to its last; a deck's last card is its top.</summary>
    internal static IReadOnlyList<Card> AreaCards(World world, int player, AbilitySearchArea area)
    {
        if (area == AbilitySearchArea.YourDeck) return world.Seats[player].Deck.Cards;
        if (area == AbilitySearchArea.YourHand) return world.Seats[player].Hand.Cards;
        if (area == AbilitySearchArea.YourNemesisSetAside) return world.Seats[player].Nemesis.Cards;
        // Object-id order: the order of the status cards is ours.
        if (area == AbilitySearchArea.StatusCards) return StatusReplacement.Candidates(world);
        var playArea = area == AbilitySearchArea.YourDiscardPile ? PlayArea.Of(player) : PlayArea.Villains;
        return world.Areas.FirstOrDefault(candidate => candidate.Type == AreaType(area)
            && candidate.PlayArea == playArea && candidate.Host == -1)?.Cards ?? [];
    }

    internal static DeckType AreaType(AbilitySearchArea area) => area switch
    {
        AbilitySearchArea.EncounterDeck => DeckType.EncounterDeck,
        AbilitySearchArea.EncounterDiscardPile => DeckType.EncounterDiscardPile,
        // A scenario's set-aside cards and a player's set-aside nemesis set are both aside piles.
        AbilitySearchArea.ScenarioSetAside or AbilitySearchArea.YourNemesisSetAside => DeckType.AsideDeck,
        AbilitySearchArea.YourDeck => DeckType.PlayerDeck,
        AbilitySearchArea.YourDiscardPile => DeckType.DiscardPile,
        AbilitySearchArea.YourHand => DeckType.HandsArea,
        AbilitySearchArea.StatusCards => DeckType.StatusArea,
        // Cards are stored beneath a card facedown or faceup (BeneathCards.IsStored); the analyses
        // that ask which areas a step writes name the facedown pile for both.
        AbilitySearchArea.Beneath => DeckType.BeneathCardsPile,
        _ => throw new InvalidOperationException("Unknown compiled search area"),
    };

    private IReadOnlyList<Card> Ranked(AbilityCardSelection.Ranked selection)
    {
        var among = selection.OnCorresponding
            ? AbilityCardFilterCorrespondence.InPairOrder(context.World, Every(selection.Cards)).ToList()
            : Every(selection.Cards).ToList();
        if (among.Count == 0) return [];
        Card Read(Card ranked) => selection.OnCorresponding
            ? AbilityCardFilterCorrespondence.Required(ranked, AbilityCardFilterCorrespondence.Live(context.World, ranked)) : ranked;
        long Rank(Card ranked) => Read(ranked) is var card ? selection.By switch
        {
            AbilityCardRank.Threat => card.Tokens.GetValueOrDefault("k_threat"),
            AbilityCardRank.Cost => context.World.Facts.PrintedValue(card.FaceId, "Cost", context.World.Players),
            AbilityCardRank.Attack => StateFields.Modified(context.World, card, "attack", context.World.Facts, context.World.Players),
            AbilityCardRank.Scheme => StateFields.Modified(context.World, card, "scheme", context.World.Facts, context.World.Players),
            AbilityCardRank.PrintedHealth => EffectiveCards.BaseValue(card, context.World.Facts, "HP", context.World.Players),
            AbilityCardRank.RemainingHealth => Math.Max(0, DamagePlacement.Health(context.World, context.World.Facts, card) - context.Quantities(card).Damage),
            _ => throw new InvalidOperationException("Unknown compiled card rank"),
        } : 0;
        long extreme = selection.Maximum ? among.Max(Rank) : among.Min(Rank);
        return [.. among.Where(card => Rank(card) == extreme)];
    }

    internal bool CanRemove(AbilityCardSelection selector, Card target) =>
        new AbilityRemovalReach(context, this).CanRemove(selector, target);
}
