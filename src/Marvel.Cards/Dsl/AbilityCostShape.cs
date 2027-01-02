using Marvel.Rules.Play;

namespace Marvel.Cards.Dsl;

/// <summary>Holds a paid effect record to the shapes a payment performs, and reads those shapes.</summary>
/// <remarks>
/// The text before the arrow lowers through the effect lowering, so a word has one spelling on
/// both sides of the arrow. A payment commits every part in one decision (rr:cost.5,
/// rr:initiating-abilities.step.5), so it performs only the shapes of a record it can bind
/// before anything changes: a fixed card, a fixed positive amount. Every other shape is refused
/// here when the book loads; which shapes are performed is ours. The payment then reads a part
/// through the readers below, which rely on that refusal.
/// </remarks>
internal static class AbilityCostShape
{
    /// <summary>The part written with <paramref name="word"/>, once its shape is one a payment performs.</summary>
    internal static AbilityEffect Paid(string word, AbilityEffect part, AbilityLocation location)
    {
        if (AbilityEffectPayment.For(part) == AbilityPaymentPosition.NotBeforeArrow)
            throw location.Error($"'{word}' cannot stand before the arrow");
        if (ActsOnAFixedCard(part, location)) return part;
        switch (part)
        {
            case AbilityEffect.Damage damage:
                Damage(damage, location);
                break;
            case AbilityEffect.PlaceThreat threat:
                Threat(threat, location);
                break;
            case AbilityEffect.DiscardTop top:
                if (top.Players is not null)
                    throw location.Child("player").Error("a deck discard before the arrow is from your deck or the encounter deck");
                Count(top.Count, location.Child("count"));
                break;
            case AbilityCostEffect.ChooseCards choice:
                Chosen(choice, location);
                break;
            case AbilityCostEffect.RemoveChosenCounters counters:
                Fixed(counters.Card, location.Child("card"));
                break;
            default:
                throw new RulesNotImplementedException($"'{word}' before the arrow has no payment");
        }
        return part;
    }

    // An exhaust, a discard, a return to hand, a counter removal or a heal: each acts on a fixed card.
    private static bool ActsOnAFixedCard(AbilityEffect part, AbilityLocation location)
    {
        switch (part)
        {
            case AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust, Selection: var card }:
                if (Title(card) is null) Fixed(card, location);
                return true;
            case AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Discard, Selection: AbilityCardSelection.AtRandom random }:
                RandomDiscard(random, location);
                return true;
            case AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Discard, Selection: var card }:
                Fixed(card, location);
                return true;
            case AbilityEffect.MoveCard move:
                Return(move, location);
                return true;
            case AbilityCounterEffect.RemoveCounters counters:
                Fixed(counters.Card, location.Child("card"));
                // Every printed count before an arrow is a number or "each"; any other amount is
                // refused until a printed card needs one.
                if (counters.Count is not AbilityNumber.Constant && !counters.Every)
                    throw location.Child("count").Error(
                        "a counter cost removes a written number of counters, or every one: countersOn of the same card and counter");
                return true;
            case AbilityEffect.Heal heal:
                Fixed(heal.Card, location.Child("card"));
                Positive(heal.Amount, location.Child("amount"));
                return true;
            default:
                return false;
        }
    }

    private static void Damage(AbilityEffect.Damage damage, AbilityLocation location)
    {
        if (damage is not { AttackVerb: false, IgnoresTough: false, Maximum: null })
            throw location.Error("damage before the arrow names a card and an amount only");
        Fixed(damage.Cards, location.Child("cards"));
        Positive(damage.Amount, location.Child("amount"));
    }

    // rr:cost.7: a player pays with game elements they control. The main scheme is no
    // player's, and a printed cost places threat there (16124); admitting it alone is ours.
    private static void Threat(AbilityEffect.PlaceThreat threat, AbilityLocation location)
    {
        if (threat.Schemes is not AbilityCardSelection.Query { Kind: AbilityCardQuery.MainScheme })
            throw location.Child("scheme").Error("threat placed before the arrow goes on 'theMainScheme'");
        Positive(threat.Amount, location.Child("amount"));
    }

    /// <summary>The fixed amount of a part: the load admits a positive integer and nothing else.</summary>
    internal static long Amount(AbilityNumber amount) => amount is AbilityNumber.Constant { Value: > 0 } constant
        ? constant.Value : throw new InvalidOperationException("a cost part without a fixed positive amount");

    /// <summary>The fixed count of a part.</summary>
    internal static int Count(AbilityNumber amount) => checked((int)Amount(amount));

    /// <summary>Whether the part exhausts the card whose ability this is.</summary>
    internal static bool ExhaustsThis(AbilityEffect part) => part is AbilityEffect.CardAction
        { Instruction: AbilityCardInstruction.Exhaust, Selection: AbilityCardSelection.Bound { Binding: AbilityCardBinding.This } };

    /// <summary>Whether the part discards the card whose ability this is.</summary>
    internal static bool DiscardsThis(AbilityEffect part) => part is AbilityEffect.CardAction
        { Instruction: AbilityCardInstruction.Discard, Selection: AbilityCardSelection.Bound { Binding: AbilityCardBinding.This } };

    /// <summary>The fixed number of cards discarded at random from the payer's hand, or null for any other part.</summary>
    internal static int? RandomDiscards(AbilityEffect part) => part is AbilityEffect.CardAction
        { Instruction: AbilityCardInstruction.Discard, Selection: AbilityCardSelection.AtRandom random } ? Count(random.Count) : null;

    /// <summary>The fixed card a part acts on, or null for a part that acts on none.</summary>
    internal static AbilityCardSelection? Card(AbilityEffect part) => part switch
    {
        AbilityEffect.CardAction { Selection: not AbilityCardSelection.AtRandom } action => action.Selection,
        AbilityEffect.MoveCard move => move.Cards,
        AbilityCounterEffect.RemoveCounters counters => counters.Card,
        AbilityCostEffect.RemoveChosenCounters counters => counters.Card,
        AbilityEffect.Heal heal => heal.Card,
        AbilityEffect.Damage damage => damage.Cards,
        AbilityCostEffect.ConsumeCampaignCard consume => consume.Card,
        _ => null,
    };

    /// <summary>Whether the selection is the resolving player's identity.</summary>
    internal static bool IsYou(AbilityCardSelection? card) =>
        card is AbilityCardSelection.Bound { Binding: AbilityCardBinding.You };

    // A payment asks one question of one closed group of cards, so a cost choice is performed
    // among the groups below and refused among any other. rr:cost.7: the cards a part acts on are
    // the payer's own; rr:cost.8: a card outside play comes from the payer's own areas. The
    // closed set is ours.
    private static void Chosen(AbilityCostEffect.ChooseCards choice, AbilityLocation location)
    {
        if (choice.From is not AbilityCardSelection.Filtered { Filter: var filter })
            throw location.Child("from").Error("a cost choice is made from a select");
        if (choice.Exhausts) Exhausted(filter, location);
        else if (choice.Effect is AbilityEffect.CardAction) Discarded(filter, location);
        else if (choice.Count is not AbilityCostRange.Exact { Count: 1 })
            throw location.Child("count").Error("a cost that only chooses chooses one card");
        else if (!filter.SelectsSchemes && !(filter is { Areas: [AbilitySearchArea.YourDiscardPile], Trait: not null }
                     && (filter with { Areas = [], Trait = null }).KeepsEveryCard))
            throw location.Child("from").Error("a cost only chooses a scheme in play or a card with a trait in your discard pile");
    }

    private static void Exhausted(AbilityCardFilter filter, AbilityLocation location)
    {
        var group = filter with { Trait = null };
        if (!group.SelectsCharactersYouControl && !group.SelectsAlliesYouControl && !group.SelectsUpgradesOnYourHero)
            throw location.Child("from").Error(
                "expected a supported exhaust-cost relation: the characters, the allies or the upgrades on your hero that you control");
    }

    private static void Discarded(AbilityCardFilter filter, AbilityLocation location)
    {
        if (filter.Areas is not [AbilitySearchArea.YourHand]
            || !(filter with { Areas = [], Resource = null, Classes = [] }).KeepsEveryCard
            || filter.Classes.Length > 1 || filter.Resource is not null && !filter.Classes.IsEmpty)
            throw location.Child("from").Error("a discard cost chooses from your hand, by one printed resource or one classification at most");
    }

    // A fixed card is the source or the resolving player's identity.
    private static void Fixed(AbilityCardSelection card, AbilityLocation location)
    {
        if (card is not AbilityCardSelection.Bound { Binding: AbilityCardBinding.This or AbilityCardBinding.You })
            throw location.Error("this is not a card supported by this cost: a cost acts on 'this', 'you' or a titled card you control");
    }

    // rr:cost.7: "that player must pay costs with cards and/or game elements they control", so
    // a card a cost names by its title is one the payer controls, and the select says both.
    internal static string? Title(AbilityCardSelection card) =>
        card is AbilityCardSelection.Filtered { Filter: { SelectsTitleYouControl: true, Title: var title } } ? title : null;

    private static void Return(AbilityEffect.MoveCard move, AbilityLocation location)
    {
        if (move is not { To: AbilityMoveDestination.OwnerHand, Each: false }
            || move.Cards is not AbilityCardSelection.Bound { Binding: AbilityCardBinding.This } && Title(move.Cards) is null)
            throw location.Error("a moveCard cost returns this card, or a titled card you control, to its owner's hand");
    }

    // A cost is paid before the effect, so its random cards come from your own hand,
    // and a fixed count lets the payment check the hand. Both limits are ours.
    private static void RandomDiscard(AbilityCardSelection.AtRandom random, AbilityLocation location)
    {
        if (random is not
            {
                Players: AbilityPlayerSelection.OnePlayer { Player: AbilityPlayer.You },
                Count: AbilityNumber.Constant { Value: > 0 and <= int.MaxValue },
            })
            throw location.Child("atRandom").Error("a random discard cost takes a fixed positive count from your hand");
    }

    private static long Positive(AbilityNumber amount, AbilityLocation location) =>
        amount is AbilityNumber.Constant { Value: > 0 } constant ? constant.Value
            : throw location.Error("expected a positive integer");

    private static void Count(AbilityNumber amount, AbilityLocation location)
    {
        if (Positive(amount, location) > int.MaxValue) throw location.Error("selection count exceeds the engine range");
    }
}
