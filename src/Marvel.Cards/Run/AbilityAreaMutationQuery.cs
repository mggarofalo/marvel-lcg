using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using static Marvel.Cards.Run.AbilityEffectStructure;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityProjection;
using static Marvel.Cards.Run.AbilityRuntimeQueries;

namespace Marvel.Cards.Run;

/// <summary>Whether an effect may change any of the queried areas before it resolves.</summary>
/// <remarks>
/// Each effect record states the areas it may write in its own row of
/// <see cref="AbilityEffectAdmission.For"/>; this query asks that row and carries
/// the board, the queried areas and the repetition count the row's answer reads.
/// </remarks>
internal sealed class AbilityAreaMutationQuery(
    IReadOnlySet<DeckType> queried, AbilityAdmissionContext context,
    long multiplier)
{
    internal IReadOnlySet<DeckType> Queried => queried;

    internal AbilityAdmissionContext Context => context;

    internal bool MayChange(AbilityEffect effect) =>
        AbilityEffectAdmission.For(effect).Areas(effect, this);

    internal bool Includes(params DeckType[] areas) => areas.Any(queried.Contains);

    // rr:and: effects joined by "and" resolve simultaneously, so the group is traced as one,
    // in every order, and not as the sequence it is written in.
    internal bool OrderedChange(AbilityEffect effect) =>
        EffectsMayChangeAnyArea(effect is AbilityEffect.Simultaneous ? [effect] : OrderedEffects(effect).ToList(),
            queried, context, multiplier);

    // rr:then: the text after "then" resolves once the text before it has, so the two are traced
    // as the steps of a sequence are: the later on the board the earlier leaves. Where the earlier
    // text does not fully resolve the later does not run, and this declares no less. An
    // "otherwise" effect follows one that changed nothing, and reads the board as it is.
    internal bool DependentChange(AbilityEffect.Dependent effect) => effect.OnFull
        ? EffectsMayChangeAnyArea([effect.Effect, effect.Continuation], queried, context, multiplier)
        : MayChange(effect.Effect) || MayChange(effect.Continuation);

    internal bool RepeatedChange(AbilityEffect effect)
    {
        if (CurrentlyZeroForEach(effect, context)) return false;
        long count = ForEachCount(effect, context);
        return new AbilityAreaMutationQuery(
            queried, context, AbilityAmounts.SaturatingMultiply(multiplier, count))
            .MayChange(EffectBody(effect));
    }

    internal bool EachPlayerChange(AbilityEffect effect) =>
        AbilityEachPlayerSelection.Players(effect, context.Expressions).Any(player =>
            new AbilityAreaMutationQuery(queried, context.WithPlayer(player), multiplier)
                .MayChange(EffectBody(effect)));

    internal bool BranchChange(AbilityEffect effect) =>
        ReachableMutationBranches(effect, context).Any(MayChange);

    // Which option the player takes is not known before the choice, so any of them may resolve.
    internal bool OptionChange(AbilityEffect.Choose choice) => choice.Options.Any(MayChange);

    // The body resolves with the answer bound as chosen; any candidate may be the answer.
    internal bool ChosenBodyChange(AbilityEffect.ChooseCard choice) =>
        Every(choice.From, context).Any(candidate =>
            new AbilityAreaMutationQuery(queried, context.WithAnswer(choice, candidate), multiplier)
                .MayChange(choice.Effect));

    // A discard changes the areas its take reads and the discard piles. A reveal from a
    // deck a card names may change any area. So may one from the encounter deck: rr:reveal
    // puts the revealed card into play by its type and resolves its When Revealed abilities,
    // and which card that is stays hidden until it is taken. A reveal from an auxiliary deck
    // is not traced here, which is our choice.
    internal bool TakenCardsChange(AbilityEffect effect, AbilityCardSelection taken) =>
        effect is AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Discard }
            ? Includes([.. AbilityTakenCardsAdmission.Areas(taken), DeckType.DiscardPile, DeckType.EncounterDiscardPile])
        : AbilityTakenCardsAdmission.NamesCard(taken) ? queried.Count > 0
        // A card revealed from a declared deck resolves as any revealed card does
        // (rr:reveal.step.4), so it may change any area.
        : taken is AbilityCardSelection.TopOf { Deck: AbilityDeck.Declared } ? queried.Count > 0
        : AbilityTakenCardsAdmission.Areas(taken).Contains(DeckType.EncounterDeck) && queried.Count > 0;

    // rr:player-deck.1: "If a player deck empties, the player shuffles their discard pile to
    // make a new deck. That player immediately deals themself one facedown encounter card."
    // A draw that takes as many cards as a deck holds can empty it; which seat draws is not
    // resolved here, so any seat's deck counts, which is our choice.
    internal bool DrawChange(long taken) =>
        Includes(DeckType.PlayerDeck, DeckType.HandsArea)
        || context.World.Seats.Any(seat => seat.Deck.Cards.Count <= taken) && Includes(
            DeckType.DiscardPile, DeckType.EncounterDeck, DeckType.EncounterDiscardPile,
            DeckType.RevealingArea, DeckType.DealtEncounterCardsDeck);

    internal long Repeated(long count) => AbilityAmounts.SaturatingMultiply(count, multiplier);

    // The card found leaves a searched area, an emptied deck resets, and a searched deck is
    // shuffled. Then resolves with a card admission cannot name, so it is asked with none chosen:
    // its answer is where a card goes, never which card. A found card that is revealed or put
    // into play resolves abilities of its own, which may change any area.
    internal bool SearchChange(AbilityEffect.Search search) =>
        Includes(AbilityCardFilterAreas.TakenAreas(search.For))
        || ResolvesTheFoundCard(search.Then) && queried.Count > 0
        || new AbilityAreaMutationQuery(queried, context.WithSelection(null), multiplier).MayChange(search.Then);

    private static bool ResolvesTheFoundCard(AbilityEffect effect) =>
        effect is AbilityEffect.PutIntoPlay or AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Reveal }
        || AbilityEffectStructure.AllEffectChildren(effect).Any(ResolvesTheFoundCard);

    internal bool MoveCardChange(AbilityEffect.MoveCard move) =>
        AbilityTakenCardsAdmission.ReadOnTake(move.Cards)
            ? Includes([.. AbilityTakenCardsAdmission.Areas(move.Cards), .. AbilityCardMovementAdmission.Destinations(move)])
            : SelectedCardMoves(move.Cards, AbilityCardMovementAdmission.Destinations(move));

    // A hidden selection is not evaluated: its areas are the ones it takes from.
    internal bool CardsMove(AbilityCardSelection cards, params DeckType[] destinations) =>
        AbilityTakenCardsAdmission.ReadOnTake(cards)
            ? Includes([.. AbilityTakenCardsAdmission.Areas(cards), .. destinations])
            : SelectedCardMoves(cards, destinations);

    internal bool SelectedCardMovesToDiscard(AbilityCardSelection selector) =>
        Every(selector, context).Any(card =>
            queried.Contains(card.Area.Type)
            || card.Owner < 0 && queried.Contains(DeckType.EncounterDiscardPile)
            || card.Owner >= 0 && queried.Contains(DeckType.DiscardPile));

    internal bool SelectedCardMoves(
        AbilityCardSelection selector, params DeckType[] destinations) =>
        Every(selector, context).Any(card => queried.Contains(card.Area.Type))
        || Includes(destinations);

    /// <summary>Whether a card the selection puts into play may answer its own entry.</summary>
    /// <remarks>
    /// An interrupt or response of the entering card resolves before the ability that put it
    /// into play resumes (docs/timing.md), so what it writes is written before the later steps
    /// read the board. It is another ability, whose effect is not traced here: it may write any
    /// area. A card taken from a hidden area is not read, so it may be such a card. Which
    /// abilities count is ours: the entering card's own, the only ones its entry always reaches.
    /// </remarks>
    internal bool EntryMayBeAnswered(AbilityCardSelection selector) =>
        queried.Count > 0 && (AbilityTakenCardsAdmission.Hidden(selector)
            || Every(selector, context).Any(card => context.Program.On(card.FaceId).Any(ability =>
                ability.Trigger.Timing is AbilityType.Interrupt or AbilityType.ForcedInterrupt
                    or AbilityType.Response or AbilityType.ForcedResponse)));

    internal bool DamageCouldDiscard(AbilityEffect damage)
    {
        long amount = AbilityAmounts.SaturatingSum(
            AbilityAmounts.SaturatingMultiply(
                Amount(DamageAmountOf(damage, context), context), multiplier),
            [EventModifier(context, "eventDamage")]);
        if (context.Power == BasicPowers.AttackVerb)
            amount = AbilityAmounts.SaturatingSum(
                amount, [EventModifier(context, "attackDamage")]);
        return DamageTargets(DamageSelectionOf(damage, context), context).Any(card =>
            CanDefeatIntoQueriedDiscard(card, amount));
    }

    internal bool MovedDamageCouldDiscard(AbilityEffect.MoveDamage move)
    {
        var from = Find(move.From, context);
        var to = Find(move.To, context);
        if (from is null || to is null) return false;
        long amount = Math.Min(from.Damage,
            AbilityAmounts.SaturatingMultiply(Amount(move.Amount, context), multiplier));
        return CanDefeatIntoQueriedDiscard(to, amount);
    }

    private bool CanDefeatIntoQueriedDiscard(Card card, long amount) =>
        amount > 0
        && AbilityProgramQueries.CanTakeDamage(
            context.World, context.Program, card, context.Source)
        && Statuses.Count(context.World, card, Statuses.Tough) == 0
        && DamagePlacement.Health(context.World, context.World.Facts, card)
            - card.Damage <= amount
        && AbilityProjectedDefeat.DefeatTreeChangesArea(card, queried, context);

    internal bool ThreatRemovalCouldDiscard(AbilityEffect.RemoveThreat effect)
    {
        if (!queried.Contains(DeckType.EncounterDiscardPile)) return false;
        long amount = AbilityEventModifiers.ThreatRemovalAmount(effect,
            context.World, context.Source, Amount(effect.Amount, context), multiplier);
        return Every(effect.Schemes, context).Any(scheme =>
            EffectiveCards.Kind(scheme, context.World.Facts) == CardKind.EncounterSideScheme
            && AbilityThreatPermissions.CanRemoveThreat(context.World, context.Program, scheme,
                byThwarting: context.Power == BasicPowers.ThwartVerb)
            && scheme.Tokens.GetValueOrDefault("k_threat") <= amount
            && AbilityProjectedDefeat.DefeatTreeChangesArea(
                scheme, queried, context));
    }
}
