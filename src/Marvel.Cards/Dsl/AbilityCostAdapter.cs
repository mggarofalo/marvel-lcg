using Marvel.Rules.Play;

namespace Marvel.Cards.Dsl;

/// <summary>Turns a paid effect record into the cost record the payment performs.</summary>
/// <remarks>
/// The text before the arrow lowers through the effect lowering, so a word has one spelling on
/// both sides of the arrow. A payment commits every part in one decision (rr:cost.5,
/// rr:initiating-abilities.step.5), so it performs only the shapes of a record it can bind
/// before anything changes: a fixed card, a fixed positive amount. Every other shape is refused
/// here when the book loads; which shapes are performed is ours.
/// </remarks>
internal static class AbilityCostAdapter
{
    /// <summary>The cost record of one paid part, written with <paramref name="word"/>.</summary>
    internal static AbilityCost Paid(string word, AbilityEffect part, AbilityLocation location)
    {
        if (AbilityEffectPayment.For(part) == AbilityPaymentPosition.NotBeforeArrow)
            throw location.Error($"'{word}' cannot stand before the arrow");
        return part switch
        {
            AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust, Selection: var card } =>
                Title(card) is { } title ? new AbilityCost.ExhaustTitled(title) : new AbilityCost.Exhaust(Fixed(card, location)),
            AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Discard, Selection: AbilityCardSelection.AtRandom random } =>
                RandomDiscard(random, location),
            AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Discard, Selection: var card } =>
                new AbilityCost.Discard(Fixed(card, location)),
            AbilityEffect.MoveCard move => Return(move, location),
            AbilityCounterEffect.RemoveCounters counters =>
                new AbilityCost.RemoveCounters(Fixed(counters.Card, location.Child("card")), counters.Counter, counters.Count),
            AbilityEffect.Heal heal => new AbilityCost.Heal(Fixed(heal.Card, location.Child("card")), Positive(heal.Amount, location.Child("amount"))),
            AbilityEffect.Damage { AttackVerb: false, IgnoresTough: false, Maximum: null } damage =>
                new AbilityCost.Damage(Fixed(damage.Cards, location.Child("cards")), Positive(damage.Amount, location.Child("amount")), damage.Taken),
            AbilityEffect.Damage => throw location.Error("damage before the arrow names a card and an amount only"),
            // rr:cost.7: a player pays with game elements they control. The main scheme is no
            // player's, and a printed cost places threat there (16124); admitting it alone is ours.
            AbilityEffect.PlaceThreat { Schemes: AbilityCardSelection.Query { Kind: AbilityCardQuery.MainScheme } } threat =>
                new AbilityCost.PlaceMainSchemeThreat(Positive(threat.Amount, location.Child("amount"))),
            AbilityEffect.PlaceThreat => throw location.Child("scheme").Error("threat placed before the arrow goes on 'theMainScheme'"),
            AbilityEffect.DiscardTop { Players: null } top =>
                new AbilityCost.DiscardTop(top.From, Count(top.Count, location.Child("count"))),
            AbilityEffect.DiscardTop => throw location.Child("player").Error("a deck discard before the arrow is from your deck or the encounter deck"),
            AbilityCostEffect.ChooseCards choice => Chosen(choice, location),
            _ => throw new RulesNotImplementedException($"'{word}' before the arrow has no payment"),
        };
    }

    // A payment asks one question of one closed group of cards, so a cost choice is performed
    // among the groups below and refused among any other. rr:cost.7: the cards a part acts on are
    // the payer's own; rr:cost.8: a card outside play comes from the payer's own areas. The
    // closed set is ours.
    private static AbilityCost Chosen(AbilityCostEffect.ChooseCards choice, AbilityLocation location)
    {
        if (choice.From is not AbilityCardSelection.Filtered { Filter: var filter })
            throw location.Child("from").Error("a cost choice is made from a select");
        return choice.Effect switch
        {
            AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust } => Exhausted(filter, choice.Count, location),
            AbilityEffect.CardAction => Discarded(filter, choice.Count, location),
            _ when choice.Count is not AbilityCostRange.Exact { Count: 1 } =>
                throw location.Child("count").Error("a cost that only chooses chooses one card"),
            _ when filter.SelectsSchemes => new AbilityCost.ChooseScheme(),
            _ when filter is { Areas: [AbilitySearchArea.YourDiscardPile], Trait: { } trait }
                && (filter with { Areas = [], Trait = null }).KeepsEveryCard => new AbilityCost.ChooseFromDiscard(trait),
            _ => throw location.Child("from").Error("a cost only chooses a scheme in play or a card with a trait in your discard pile"),
        };
    }

    private static AbilityCost.ExhaustChosen Exhausted(AbilityCardFilter filter, AbilityCostRange count, AbilityLocation location)
    {
        var group = filter with { Trait = null };
        AbilityCardQuery relation = group.SelectsCharactersYouControl ? AbilityCardQuery.CharactersYouControl
            : group.SelectsAlliesYouControl ? AbilityCardQuery.AlliesYouControl
            : group.SelectsUpgradesOnYourHero ? AbilityCardQuery.UpgradesOnYourHero
            : throw location.Child("from").Error(
                "expected a supported exhaust-cost relation: the characters, the allies or the upgrades on your hero that you control");
        return new(relation, count) { Trait = filter.Trait };
    }

    private static AbilityCost.DiscardFromHand Discarded(AbilityCardFilter filter, AbilityCostRange count, AbilityLocation location)
    {
        if (filter.Areas is not [AbilitySearchArea.YourHand]
            || !(filter with { Areas = [], Resource = null, Classes = [] }).KeepsEveryCard
            || filter.Classes.Length > 1 || filter.Resource is not null && !filter.Classes.IsEmpty)
            throw location.Child("from").Error("a discard cost chooses from your hand, by one printed resource or one classification at most");
        AbilityHandFilter? printed = filter.Resource is { } resource ? new AbilityHandFilter.PrintedResource(resource)
            : filter.Classes is [var named] ? new AbilityHandFilter.PrintedClass(named) : null;
        return new(count) { Filter = printed };
    }

    // A fixed card is the source or the resolving player's identity.
    private static AbilityCostCard Fixed(AbilityCardSelection card, AbilityLocation location) => card switch
    {
        AbilityCardSelection.Bound { Binding: AbilityCardBinding.This } => AbilityCostCard.Source,
        AbilityCardSelection.Bound { Binding: AbilityCardBinding.You } => AbilityCostCard.Identity,
        _ => throw location.Error("this is not a card supported by this cost: a cost acts on 'this', 'you' or a titled card you control"),
    };

    // rr:cost.7: "that player must pay costs with cards and/or game elements they control", so
    // a card a cost names by its title is one the payer controls, and the select says both.
    private static string? Title(AbilityCardSelection card) =>
        card is AbilityCardSelection.Filtered { Filter: { SelectsTitleYouControl: true, Title: var title } } ? title : null;

    private static AbilityCost Return(AbilityEffect.MoveCard move, AbilityLocation location)
    {
        if (move is { To: AbilityMoveDestination.OwnerHand, Each: false })
        {
            if (move.Cards is AbilityCardSelection.Bound { Binding: AbilityCardBinding.This }) return new AbilityCost.ReturnSourceToHand();
            if (Title(move.Cards) is { } title) return new AbilityCost.ReturnTitledToHand(title);
        }
        throw location.Error("a moveCard cost returns this card, or a titled card you control, to its owner's hand");
    }

    // A cost is paid before the effect, so its random cards come from your own hand,
    // and a fixed count lets the payment check the hand. Both limits are ours.
    private static AbilityCost.RandomDiscardFromHand RandomDiscard(
        AbilityCardSelection.AtRandom random, AbilityLocation location) =>
        random is
        {
            Players: AbilityPlayerSelection.OnePlayer { Player: AbilityPlayer.You },
            Count: AbilityNumber.Constant { Value: > 0 and <= int.MaxValue } count,
        }
            ? new((int)count.Value)
            : throw location.Child("atRandom").Error("a random discard cost takes a fixed positive count from your hand");

    private static long Positive(AbilityNumber amount, AbilityLocation location) =>
        amount is AbilityNumber.Constant { Value: > 0 } constant ? constant.Value
            : throw location.Error("expected a positive integer");

    private static int Count(AbilityNumber amount, AbilityLocation location) =>
        Positive(amount, location) is <= int.MaxValue and var count ? (int)count
            : throw location.Error("selection count exceeds the engine range");
}
