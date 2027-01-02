using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityAdmission;

namespace Marvel.Cards.Run;

/// <summary>Which facts paying a cost may change, which facts a test reads, and so what a test answers once the cost is paid.</summary>
/// <remarks>
/// ruling:342e7b62e13a6806: "you cannot trigger an ability that has no effect (assuming you know
/// it will have no effect)", asked of an ability whose cost discards the card its effect counts;
/// where that card is not visible the ability "can be triggered similarly to other cards that pay
/// costs on incomplete information". So a test read before payment is known to stay as it reads
/// only when the payment cannot change a fact the test reads. Every record that pays and every
/// condition, amount and selection record has an arm of its own here. A cost's arm states what
/// paying it changes by the rules: the card exhausted, the damage healed, the card that leaves
/// play. A cost the area projection follows card by card is traced, and what the trace changed
/// is what the payment writes. An ability that answers the payment is not anticipated; that
/// reading, and how finely each arm answers, are ours.
/// </remarks>
internal static class AbilityPaymentFacts
{
    /// <summary>What a continuous effect can make a modified value depend on.</summary>
    /// <remarks>
    /// Its condition is a test of this same vocabulary, and none reads readiness, a cost's choice
    /// or the resources paid.
    /// </remarks>
    internal const AbilityFacts Derived = AbilityFacts.Damage | AbilityFacts.Tokens | AbilityFacts.Statuses
        | AbilityFacts.Play | AbilityFacts.Hands | AbilityFacts.PlayerPiles | AbilityFacts.EncounterPiles | AbilityFacts.Elsewhere;

    /// <summary>Whether paying for the ability may change the test's answer in a way not known before payment.</summary>
    internal static bool PaymentMayChange(AbilityCondition test, AbilityAdmissionScope cast)
    {
        var read = Read(test, cast);
        if (read == AbilityFacts.None) return false;
        if (Paid(cast) is not { } paid) return true;
        return (paid.Written & read) != AbilityFacts.None && Projected(test, read, paid, cast) is null;
    }

    /// <summary>The test's answer once the ability's cost is paid, or null when it is not known before payment.</summary>
    /// <remarks>
    /// Where the payment writes nothing the test reads, the board answers. Otherwise the test is
    /// asked of the board the traced payment leaves, which answers only when every part of the
    /// cost is traced and the projection decides the test. Once the cost is paid the board is
    /// that board, and nothing is traced.
    /// </remarks>
    internal static bool? AfterPayment(AbilityCondition test, AbilityAdmissionScope cast)
    {
        var read = Read(test, cast);
        if (read == AbilityFacts.None) return AbilityInitiationPrimitives.Test(test, cast);
        if (Paid(cast) is not { } paid) return null;
        return (paid.Written & read) == AbilityFacts.None
            ? AbilityInitiationPrimitives.Test(test, cast) : Projected(test, read, paid, cast);
    }

    // The traced board answers a test that reads nothing the trace does not follow.
    private static bool? Projected(AbilityCondition test, AbilityFacts read, Payment paid, AbilityAdmissionScope cast) =>
        (paid.Untraced & read & ~AbilityFacts.Readiness) == AbilityFacts.None
            ? AbilityProjectedConditions.Test(test, paid.State, cast.Context, paid.Unnamed)
            : null;

    // The facts the test reads, a current trait being read from what the constant abilities in play read.
    private static AbilityFacts Read(AbilityCondition test, AbilityAdmissionScope cast) =>
        Read(test) is var read && (read & AbilityFacts.Traits) == AbilityFacts.None
            ? read : read | AbilityConstantReads.Of(cast.Context);

    private sealed record Payment(
        AbilityFacts Untraced, AbilityFacts Written, AreaProjectionState State, AbilityUnnamedArrivals Unnamed);

    // The payment still to be made, traced: what it writes that the projection does not follow,
    // everything it writes, and the board the trace leaves. Null when no cost is pending, and for
    // an event, whose resource cost is paid with cards from hand and resource abilities
    // whatever its arrow cost is (rr:cost.3).
    private static Payment? Paid(AbilityAdmissionScope cast)
    {
        if (!cast.Reachability.PaymentPending || cast.Reachability.PaymentCost is not { IsEmpty: false } cost
            || EffectiveCards.Kind(cast.Source, cast.World.Facts) == CardKind.Event) return null;
        var projection = new AbilityAreaProjection([], cost, new HashSet<DeckType>(), cast.Context, 1);
        var state = new AreaProjectionState(cast.Context);
        var unnamed = new AbilityUnnamedArrivals();
        var untraced = Written(cost, projection, state, unnamed);
        var written = unnamed.Touched.Aggregate(untraced | Changed(projection, state, cast.World), (facts, area) => facts | Of(area));
        return new(untraced, written, state, unnamed);
    }

    /// <summary>The facts paying this cost may change that the projection does not trace; a traced cost changes the state given.</summary>
    private static AbilityFacts Written(
        ImmutableArray<AbilityEffect> cost, AbilityAreaProjection projection, AreaProjectionState state, AbilityUnnamedArrivals unnamed) =>
        // Each part in the order written.
        cost.Aggregate(AbilityFacts.None, (facts, step) => facts | Written(step, projection, state, unnamed));

    private static AbilityFacts Written(
        AbilityEffect cost, AbilityAreaProjection projection, AreaProjectionState state, AbilityUnnamedArrivals unnamed) => cost switch
    {
        // Exhausting a card opens no window and changes nothing else.
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust } => AbilityFacts.Readiness,
        AbilityCostEffect.ChooseCards { Exhausts: true } => AbilityFacts.Readiness | AbilityFacts.Binding,
        AbilityCostEffect.ChooseCards { Effect: null } => AbilityFacts.Binding,
        // A card taken from a hand is not one the projection names.
        AbilityCostEffect.ChooseCards or AbilityEffect.CardAction { Selection: AbilityCardSelection.AtRandom } =>
            AbilityFacts.Hands | AbilityFacts.PlayerPiles,
        // The projection follows each of these: the damage healed or dealt and the defeat it
        // causes, the card that leaves play with what is attached to it, the last use removed.
        AbilityEffect.Heal or AbilityEffect.Damage or AbilityEffect.CardAction or AbilityEffect.MoveCard
            or AbilityCostEffect.ConsumeCampaignCard or AbilityCounterEffect.RemoveCounters =>
            Traced(cost, projection, state),
        // Threat that leaves the scheme short of its target changes only the threat on it.
        AbilityEffect.PlaceThreat threat => Unless(projection.TraceThreatCost(threat, state), AbilityFacts.Everything),
        // The card taken from the top of your deck is not one the projection names; how many
        // cards each pile then holds is public, and the trace follows that.
        AbilityEffect.DiscardTop { From: AbilitySearchArea.YourDeck } top =>
            AbilityDeckTopCostTrace.Trace(top, projection.context, state, unnamed),
        // A card taken from the encounter deck is not one the projection names.
        AbilityEffect.DiscardTop top => EncounterTaken(AbilityCostShape.Count(top.Count), projection.context),
        AbilityCostEffect.DealEncounterToYou => AbilityFacts.Elsewhere | EncounterTaken(1, projection.context),
        // The number is the payer's, so which counters go, and whether the last use leaves play
        // with them, is not known before payment. Each number is traced as the fixed removal it
        // would be when the ability is admitted (AbilityChosenCounters.Admit).
        AbilityCostEffect.RemoveChosenCounters => AbilityFacts.Tokens | AbilityFacts.Play | AbilityFacts.PlayerPiles
            | AbilityFacts.EncounterPiles | AbilityFacts.Elsewhere,
        // A minion that enters play is revealed, and a resource is generated by cards whose
        // own costs are paid in turn.
        AbilityCostEffect.DiscardUntilMinionEngaged or AbilityCostEffect.InvocationTop or AbilityEffect.Spend
            or AbilityCostEffect.SpendChosen => AbilityFacts.Everything,
        _ => throw new InvalidOperationException("Unknown compiled cost in payment facts"),
    };

    private static AbilityFacts Traced(AbilityEffect cost, AbilityAreaProjection projection, AreaProjectionState state)
    {
        projection.TraceCost(cost, state);
        return AbilityFacts.None;
    }

    private static AbilityFacts Unless(bool holds, AbilityFacts otherwise) => holds ? AbilityFacts.None : otherwise;

    // What a traced payment changed, by the kind of fact.
    private static AbilityFacts Changed(AbilityAreaProjection projection, AreaProjectionState state, World world)
    {
        var facts = Unless(state.Damage.All(pair => pair.Value == world.Cards[pair.Key].Damage), AbilityFacts.Damage)
            | Unless(state.Tough.Count + state.Status.Count == 0, AbilityFacts.Statuses)
            | Unless(state.Threat.Count + projection.removedCounters.Count == 0, AbilityFacts.Tokens)
            | Unless(state.Entered.Count + state.Hosts.Count + state.EngagedWith.Count + state.Faces.Count
                + state.Traits.Count + state.Modifiers.Count == 0, AbilityFacts.Play);
        facts = state.Arrived.Values.Aggregate(facts, (found, area) => found | Of(area.Type));
        return state.Departed.Aggregate(facts, (found, card) => found | Of(world.Cards[card].Area.Type));
    }

    // rr:encounter-deck.1: "If the encounter deck is empty, the encounter discard pile is immediately
    // shuffled to create a new encounter deck. When this occurs, place an acceleration token".
    private static AbilityFacts EncounterTaken(int count, AbilityAdmissionContext context) =>
        AbilityFacts.EncounterPiles | Unless(context.World.AreaOf(DeckType.EncounterDeck).Cards.Count > count, AbilityFacts.Tokens);

    // The fact that says which cards an area of this type holds.
    private static AbilityFacts Of(DeckType area) => area switch
    {
        DeckType.HandsArea => AbilityFacts.Hands,
        DeckType.PlayerDeck or DeckType.DiscardPile => AbilityFacts.PlayerPiles,
        DeckType.EncounterDeck or DeckType.EncounterDiscardPile => AbilityFacts.EncounterPiles,
        _ => DeckTypes.IsInPlay(area) ? AbilityFacts.Play : AbilityFacts.Elsewhere,
    };

    /// <summary>The facts this test's answer is read from.</summary>
    internal static AbilityFacts Read(AbilityCondition test) => test switch
    {
        AbilityCondition.All all => all.Operands.Aggregate(AbilityFacts.None, (facts, operand) => facts | Read(operand)),
        AbilityCondition.Any any => any.Operands.Aggregate(AbilityFacts.None, (facts, operand) => facts | Read(operand)),
        AbilityCondition.Negated negated => Read(negated.Operand),
        // No cost changes a form, a round's marks, the difficulty or who is first player.
        AbilityCondition.InForm or AbilityCondition.MarkedThisRound => AbilityFacts.None,
        AbilityCondition.Flag { Kind: AbilityConditionFact.InExpertMode or AbilityConditionFact.IsFirstPlayer } => AbilityFacts.None,
        AbilityCondition.Exists exists => Read(exists.Cards),
        AbilityCondition.AtLeast comparison => Read(comparison.Value) | Read(comparison.Count),
        AbilityCondition.NamedInPlay => AbilityFacts.Play,
        AbilityCondition.IsInPlay inPlay => AbilityFacts.Play | Read(inPlay.Card),
        // rr:leaves-play.1 makes a card that leaves play a new copy of the same card: its kind is its face's.
        AbilityCondition.IsKind kind => Read(kind.Card),
        AbilityCondition.IsYourIdentity identity => Read(identity.Card),
        AbilityCondition.CardText { Property: AbilityCardTextProperty.Trait } text => AbilityFacts.Traits | Read(text.Card),
        AbilityCondition.CardText { Property: AbilityCardTextProperty.Set or AbilityCardTextProperty.Title } text =>
            Read(text.Card),
        AbilityCondition.CardText { Property: AbilityCardTextProperty.Status } text => AbilityFacts.Statuses | Read(text.Card),
        // Each fact of the triggering occurrence or the attack under way.
        AbilityCondition.Flag or AbilityCondition.CausedThreat or AbilityCondition.CanThwart or AbilityCondition.LegalPractice
            or AbilityCondition.AutomaticThwart or AbilityCondition.ActivationIs or AbilityCondition.WasDefeatedByDamage
            or AbilityCondition.WasDefeated or AbilityCondition.DefendedBy or AbilityCondition.IsEnemyAttacker => AbilityFacts.Everything,
        _ => throw new InvalidOperationException("Unknown compiled condition in payment facts"),
    };

    internal static AbilityFacts Read(AbilityNumber number) => number switch
    {
        AbilityNumber.Constant or AbilityNumber.PerPlayer => AbilityFacts.None,
        AbilityNumber.Sum sum => ReadAll(sum.Operands),
        AbilityNumber.Product product => ReadAll(product.Operands),
        AbilityNumber.Minimum minimum => ReadAll(minimum.Operands),
        AbilityNumber.FloorDivide division => ReadAll(division.Operands),
        AbilityNumber.Conditional conditional => Read(conditional.Test) | Read(conditional.Then) | Read(conditional.Else),
        AbilityNumber.Counters counters => AbilityFacts.Tokens | Read(counters.Card),
        AbilityNumber.Count count => Read(count.Cards),
        AbilityNumber.Measure measure => Read(measure),
        AbilityNumber.Payment { Part: AbilityPaymentPart.Paid } => AbilityFacts.Payment,
        // Only a counter removal writes the number removed.
        AbilityNumber.Tallied { Of: AbilityTally.Removed } => AbilityFacts.Tokens,
        // What this resolution counted or was given.
        AbilityNumber.Result or AbilityNumber.Activations or AbilityNumber.Payment or AbilityNumber.ResolutionValue => AbilityFacts.Everything,
        _ => throw new InvalidOperationException("Unknown compiled number in payment facts"),
    };

    // A receipt's recorded cards and the icons this resolution counted are facts of the resolution.
    // A value a card prints is no fact of the board, so only the selection is read; a token is the
    // fact it is; a value modifiers change is derived from every fact that can modify it.
    private static AbilityFacts Read(AbilityNumber.Measure measure) => measure switch
    {
        { Recorded: not null } or { Field: AbilityStatistic.Printed { Kind: AbilityPrintedStatistic.BoostIcons } } => AbilityFacts.Everything,
        { Quantity: AbilityCardQuantity.Threat } => AbilityFacts.Tokens | Read(measure.Of),
        { Quantity: AbilityCardQuantity.Damage } => AbilityFacts.Damage | Read(measure.Of),
        { Quantity: AbilityCardQuantity.RemainingHealth } or { Field: AbilityStatistic.Characteristic { Base: false } } => Derived | Read(measure.Of),
        _ => Read(measure.Of),
    };

    private static AbilityFacts ReadAll(IEnumerable<AbilityNumber> numbers) =>
        numbers.Aggregate(AbilityFacts.None, (facts, number) => facts | Read(number));

    // Which cards a selection selects; what is then read of them is the reader's to add.
    internal static AbilityFacts Read(AbilityCardSelection cards) => cards switch
    {
        AbilityCardSelection.Bound bound => Read(bound.Binding),
        // A name is a choice's answer, as `chosen` is.
        AbilityCardSelection.Named => AbilityFacts.Binding,
        // A cost adds the cards it discards or exhausts, so any payment may change a receipt.
        AbilityCardSelection.Receipt => AbilityFacts.Everything,
        AbilityCardSelection.Filtered select => (select.Filter.OutOfPlay
                ? select.Filter.Areas.Aggregate(AbilityFacts.None, (facts, area) => facts | Of(AbilityCardFilterAreas.AreaType(select.Filter, area)))
                : AbilityFacts.Play)
            | (select.Filter.ReadsTraits ? AbilityFacts.Traits : AbilityFacts.None)
            | (select.Filter.Except is { } except ? Read(except) : AbilityFacts.None)
            // Which card hosts another is a fact of play, already read; the reference adds what names it.
            | (select.Filter.AttachedTo is { } host ? Read(host) : AbilityFacts.None)
            // Which cards a scenario pairs is fixed at setup; the reference adds what names one of them.
            | (select.Filter.CorrespondingTo is { } paired ? Read(paired) : AbilityFacts.None)
            // A printed set or classification is no fact of the board; a play area is where a card in play lies.
            | select.Filter.Relations.Aggregate(AbilityFacts.None, (facts, relation) => facts | Read(relation.Reference)),
        AbilityCardSelection.Query { Kind: AbilityCardQuery.Villain or AbilityCardQuery.MainScheme } => AbilityFacts.Play,
        // A union reads what its members read.
        AbilityCardSelection.Union union => union.Members.Aggregate(AbilityFacts.None, (facts, member) => facts | Read(member)),
        // The named queries and the older selection words read what each was written to read.
        AbilityCardSelection.Query or AbilityCardSelection.StatusCardsOn or AbilityCardSelection.Titled
            or AbilityCardSelection.EnemiesWithTrait or AbilityCardSelection.WithTrait or AbilityCardSelection.WithStatus
            or AbilityCardSelection.FirstAvailable or AbilityCardSelection.Last
            or AbilityCardSelection.InPlayerArea or AbilityCardSelection.WithMatchingPlayerArea
            or AbilityCardSelection.DefeatedWithProfile or AbilityCardSelection.DefeatedAllyInYourDiscardPile
            or AbilityCardSelection.InObjectIdOrder
            or AbilityCardSelection.Discardable or AbilityCardSelection.Ranked or AbilityCardSelection.TopOf
            or AbilityCardSelection.AtRandom => AbilityFacts.Everything,
        _ => throw new InvalidOperationException("Unknown compiled selector in payment facts"),
    };

    // Each switch over a closed enum has no discard, so a new member is a CS8509
    // build error. CS8524 (an unnamed numeric value) is waived: no lowering makes one.
#pragma warning disable CS8524
    private static AbilityFacts Read(AbilityCardBinding binding) => binding switch
    {
        // The source and the resolving identity are the same cards whatever is paid.
        AbilityCardBinding.This or AbilityCardBinding.You or AbilityCardBinding.IdentityInForm => AbilityFacts.None,
        AbilityCardBinding.Chosen or AbilityCardBinding.That => AbilityFacts.Binding,
        AbilityCardBinding.AttachedTo or AbilityCardBinding.AttachedThis => AbilityFacts.Play,
        AbilityCardBinding.TriggerActor or AbilityCardBinding.TriggerTarget or AbilityCardBinding.TriggerSubject
            or AbilityCardBinding.Defeater or AbilityCardBinding.ActivatingEnemy or AbilityCardBinding.Defeated
            or AbilityCardBinding.DefendingCharacter or AbilityCardBinding.DiscardedEvent
            or AbilityCardBinding.Revealed => AbilityFacts.Everything,
    };
#pragma warning restore CS8524
}
