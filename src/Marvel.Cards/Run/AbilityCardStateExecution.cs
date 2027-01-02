using static Marvel.Cards.Run.AbilityCardMovementExecution;
using Marvel.Cards.Dsl;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Executes card effects whose only authority is live card state.</summary>
/// <remarks>The runner retains prompts, agenda continuations, and resolution-ledger
/// bookkeeping. This owner receives immutable expression bindings and emits only
/// committed state changes and semantic events.</remarks>
internal static class AbilityCardStateExecution
{
    // The structural owner supplies an already-validated, ordered selection;
    // this owner alone performs the resulting deck and card-state mutations.
    internal static void ChooseTopForHand(
        IReadOnlyList<Card> top, Card selected, AbilityCardStateContext context)
    {
        var deck = context.World.Seats[context.Player].Deck;
        var hand = context.World.Seats[context.Player].Hand;
        int start = context.Events.Count;
        foreach (var card in top)
        {
            if (ReferenceEquals(card, selected))
            {
                World.MoveToTop(card, hand);
                context.Events.Add(new CardsMoved(
                    Places.Reference(deck), Places.Reference(hand),
                    [new Landing(card.ObjectId, hand.Cards.Count - 1)])
                { Trigger = context.Trigger, Verb = "Add_To_Hand" });
            }
            else
            {
                Rules.Play.Discard.Card(context.World, card, context.Trigger, context.Events);
            }
        }
        ActivityBatches.Complete(context.Events, start, "Discard", context.Player,
            included: top.Where(card => !ReferenceEquals(card, selected)).Select(card => card.ObjectId).ToArray());
    }

    internal static void ShuffleDiscardIntoDeck(
        IReadOnlyList<Card> selected, AbilityCardStateContext context)
    {
        var deck = context.World.Seats[context.Player].Deck;
        // rr:discard-pile.2: "Each discard pile is open information".
        // Capture public names before entering the concealed, randomized deck.
        string[] publicTitles = selected
            .Where(card => card.Area.Type == DeckType.DiscardPile && card.FaceUp)
            .Select(card => EffectiveCards.Title(card, context.World.Facts))
            .Order(StringComparer.Ordinal).ToArray();
        foreach (var card in selected)
            World.MoveToTop(card, deck);
        context.World.Shuffle(deck);
        context.Events.Add(new CardsShuffledIntoDeck(context.Player, selected.Count, publicTitles)
        { Trigger = context.Trigger, Verb = "Shuffle_Into" });
    }

    internal static void DiscardCards(IReadOnlyList<Card> cards, string verb, AbilityCardStateContext context)
    {
        int start = context.Events.Count;
        foreach (var card in cards)
            Rules.Play.Discard.Card(context.World, card, verb, context.Events);
        ActivityBatches.Complete(context.Events, start, "Discard", context.Player,
            included: cards.Select(card => card.ObjectId).ToArray());
    }

    internal static void PutIntoPlay(Card card, int player, AbilityCardStateContext context)
    {
        if (Uniqueness.IsBlocked(context.World, context.World.Facts, card, PlayArea.Of(player)))
        {
            if (card.Area.Type != DeckType.EncounterDiscardPile)
                Rules.Play.Discard.Card(context.World, card, context.Trigger, context.Events);
            return;
        }
        var from = card.Area;
        var into = context.World.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(player));
        World.MoveToTop(card, into);
        context.Events.Add(new CardsMoved(Places.Reference(from), Places.Reference(into),
            [new Landing(card.ObjectId, into.Cards.Count - 1)])
        { Trigger = context.Trigger, Verb = "Put_Into_Play" });
        if (!DeckTypes.IsInPlay(from.Type))
            Reveal.EnterPlay(
                context.World, context.World.Facts, card, context.Events,
                abilities: context.CardPlayAbilities);
    }
    internal static bool TryRun(AbilityEffect effect, AbilityCardStateContext context)
    {
        if (TryRunStateEffect(effect, context)) return true;
        if (AbilityTakenCards.Taken(effect) is { } taken && effect is AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Discard })
        {
            AbilityCardDiscardExecution.DiscardTaken(taken, context);
            return true;
        }
        if (effect is AbilityEffect.CardAction { Instruction: AbilityCardInstruction.DiscardEach } each)
            return AbilityDiscardEachExecution.Run(each.Selection, context);
        if (effect is AbilityEffect.CardAction action)
        {
            return RunCardAction(action, context);
        }
        return TryRunRandomEffect(effect, context);
    }

    private static bool TryRunStateEffect(
        AbilityEffect effect, AbilityCardStateContext context)
    {
        switch (effect)
        {
            case AbilityCounterEffect.PlaceCounters counters: PlaceCounters(counters, context); return true;
            case AbilityCounterEffect.RemoveCounters counters: RemoveCounters(counters, context); return true;
            case AbilityCounterEffect.MoveCounters move: AbilityCounterMoveExecution.Run(move, context); return true;
            case AbilityEffect.ReplaceStatus replacement: AbilityStatusReplacement.Execute(replacement, context); return true;
            case AbilityEffect.GiveStatus status: GiveStatus(status, context); return true;
            case AbilityEffect.RemoveStatuses removal: AbilityStatusRemoval.Execute(removal, context); return true;
            case AbilityEffect.CardAction { Instruction: AbilityCardInstruction.MoveActiveCounter } action:
                AbilityActiveCounterExecution.Move(action.Selection, context); return true;
            default: return false;
        }
    }

    private static bool RunCardAction(
        AbilityEffect.CardAction action, AbilityCardStateContext context)
    {
        switch (action.Instruction)
        {
            case AbilityCardInstruction.Exhaust: Exhaust(action.Selection, context); return true;
            case AbilityCardInstruction.Ready: Ready(action.Selection, context); return true;
            case AbilityCardInstruction.Discard: Discard(action.Selection, context); return true;
            default: return false;
        }
    }

    private static bool TryRunRandomEffect(
        AbilityEffect effect, AbilityCardStateContext context)
    {
        switch (effect)
        {
            case AbilityEffect.DiscardTop discard: AbilityCardDiscardExecution.DiscardTop(discard, context); return true;
            case AbilityEffect.DiscardHandWithResource discard: AbilityCardDiscardExecution.DiscardHandWithResource(discard, context); return true;
            case AbilityEffect.DiscardHandOfKind discard: AbilityCardDiscardExecution.DiscardHandOfKind(discard, context); return true;
            default: return false;
        }
    }

    private static void PlaceCounters(AbilityCounterEffect.PlaceCounters counters, AbilityCardStateContext context)
    {
        // rr:target.4.1: an effect "does not resolve against any of those game elements that is
        // not a valid target", so with no card to hold the counters the rest of the ability
        // resolves without them. Removal follows the same rule.
        if (Find(counters.Card, context) is not { } card) return;
        long count = Amount(counters.Count, context);
        if (count < 0) throw new AbilityException("'placeCounters' needs a non-negative 'count'");
        if (count == 0) return;
        string key = "c_" + counters.Counter;
        long before = card.Tokens.GetValueOrDefault(key);
        card.PlaceTokens(key, count);
        if (context.Expressions.Occurrence.Entry.PendingAllyEntry is { } entry
            && ReferenceEquals(card, context.Source) && entry.MatchesPending(card))
            entry.StageCounter(card, key, count);
        context.Events.Add(new FieldSet(card.ObjectId, key, before, before + count)
        { Trigger = context.Trigger, Verb = "Place_Counters" });
    }

    private static void RemoveCounters(AbilityCounterEffect.RemoveCounters removal, AbilityCardStateContext context)
    {
        // rr:target.4.1: an effect "does not resolve against" a card it cannot affect. A card
        // that is no longer there, and a card holding none of the named counters, is not
        // affected (rr:target.3), so the rest of the ability resolves without it. rr:and.1: "Resolve as much of each effect as
        // possible", so a card holding fewer than the count loses every one it holds.
        if (Find(removal.Card, context) is not { } card
            || AbilityCostSelection.CounterKeyForRemoval(card, removal.Counter, 1) is not { } key) return;
        // An amount that comes to nothing removes nothing (rr:non-numerical-variable: a value
        // nothing defines is "equal to 0").
        long count = Math.Min(Amount(removal.Count, context), card.Tokens.GetValueOrDefault(key));
        if (count <= 0) return;
        if (AbilityCardOperations.RemoveCountersThenWait(context.World, context.CardPlayAbilities, card, removal.Counter,
                count, context.Trigger, context.Events) is { } pending) context.Result.InterruptedDiscards = [pending];
        context.Result.Values[AbilityTallies.Removed] =
            checked(context.Expressions.Results.GetValueOrDefault(AbilityTallies.Removed) + count);
    }

    private static void Exhaust(AbilityCardSelection selection, AbilityCardStateContext context)
    {
        // Only a committed ready-to-exhausted transition is a card exhausted this way.
        foreach (var card in Every(selection, context))
            if (AbilityCardOperations.Exhaust(card, context.Trigger, context.Events)) context.Result.Exhausted.Add(card);
    }

    private static void Ready(AbilityCardSelection selection, AbilityCardStateContext context)
    {
        var batch = new CardReadyBatch(
            Every(selection, context).Where(card => CardReadying.CanReady(context.World, card, context.Source)),
            context.Source, context.Trigger);
        // rr:interrupt.3.1: an observed "would" interrupt resolves before the ready
        // initiates, and an observed response follows the ready's own occurrence,
        // so the resolver suspends this ability behind that scheduled ready.
        if (CardReadying.Observed(context.World, batch)) context.Result.InterruptedReady = batch;
        else CardReadying.Commit(context.World, batch, context.Events, completion: null);
    }

    private static void GiveStatus(AbilityEffect.GiveStatus status, AbilityCardStateContext context)
    {
        foreach (var host in Every(status.Cards, context))
        {
            // rr:in-play-and-out-of-play.4: abilities "can only target, cards that are in play".
            // A character may leave during the preceding instruction's entry responses.
            if (!DeckTypes.IsInPlay(host.Area.Type)) continue;
            Reveal.Afflict(context.World, context.World.Facts, host, status.Status,
                context.Trigger, context.Events);
        }
    }

    private static void Discard(AbilityCardSelection selection, AbilityCardStateContext context)
    {
        if (Find(selection, context) is not { } target || !CanRemove(selection, target, context)) return;
        // The Permanent rule is asked first: a discard that may not happen is not imminent.
        if (Rules.Play.Discard.EffectCanRemove(context.World, context.World.Facts, context.Source, target)
            && CardDiscarding.Watched(context.World, target, context.Trigger) is { } pending)
            context.Result.InterruptedDiscards = [pending];
        else
            Rules.Play.Discard.CardFromEffect(context.World, context.World.Facts, context.Source, target,
                context.Trigger, context.Events);
        context.Result.Discarded.Add(target);
    }

    internal static long Amount(AbilityNumber value, AbilityCardStateContext context)
    {
        var evaluation = new AbilityExpressionEvaluation(context.Expressions, new AbilitySelectorEvaluation(context.Expressions.Bindings));
        return Publish(evaluation.Result(evaluation.Amount(value)), context.World);
    }
    internal static Card? Find(AbilityCardSelection selection, AbilityCardStateContext context)
    { var evaluation = new AbilitySelectorEvaluation(context.Expressions.Bindings); return Publish(evaluation.Result(evaluation.Find(selection)), context.World); }
    internal static IReadOnlyList<Card> Every(AbilityCardSelection selection, AbilityCardStateContext context)
    { var evaluation = new AbilitySelectorEvaluation(context.Expressions.Bindings); return Publish(evaluation.Result(evaluation.Every(selection)), context.World); }
    internal static bool CanRemove(AbilityCardSelection selection, Card card, AbilityCardStateContext context) =>
        new AbilitySelectorEvaluation(context.Expressions.Bindings).CanRemove(selection, card);
    internal static Area Area(AbilitySearchArea area, AbilityCardStateContext context) => area switch
    {
        AbilitySearchArea.EncounterDeck => context.World.AreaOf(DeckType.EncounterDeck),
        AbilitySearchArea.EncounterDiscardPile => context.World.AreaOf(DeckType.EncounterDiscardPile),
        AbilitySearchArea.ScenarioSetAside => context.World.AreaOf(DeckType.AsideDeck),
        AbilitySearchArea.YourDeck => context.World.Seats[context.Player].Deck,
        AbilitySearchArea.YourHand => context.World.Seats[context.Player].Hand,
        AbilitySearchArea.YourDiscardPile => context.World.AreaOf(DeckType.DiscardPile, PlayArea.Of(context.Player), cardOwner: context.Player),
        _ => throw new InvalidOperationException("Unknown compiled search area"),
    };
    internal static IEnumerable<int> Players(AbilityPlayerSelection players, AbilityCardStateContext context) => players switch
    { AbilityPlayerSelection.AllPlayers => EachPlayerEffects.Players(context.World, context.Source), AbilityPlayerSelection.OnePlayer one => [new AbilityExpressionEvaluation(context.Expressions, new AbilitySelectorEvaluation(context.Expressions.Bindings)).Seat(one.Player)], _ => throw new InvalidOperationException("Unknown compiled player selection") };
    private static T Publish<T>(AbilityQueryResult<T> result, World world)
    { foreach (var observation in result.Information) world.RecordInformation(observation); return result.Value; }
}
