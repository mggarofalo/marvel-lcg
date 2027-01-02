using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilityBookLowering;
using static Marvel.Cards.Dsl.AbilityConditionLowering;
using static Marvel.Cards.Dsl.AbilityCostLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilityModifierLowering;
using static Marvel.Cards.Dsl.AbilityProcedureLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using System.Collections.Immutable;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

internal static class AbilityProcedureLowering
{
    internal static AbilityEffect DealEncounterCards(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "player", "count");
        var players = fields.TryGetValue("player", out var player)
            ? Players(player, location.Child("player"))
            : new AbilityPlayerSelection.AllPlayers();
        int count = fields.TryGetValue("count", out var amount) ? NonnegativeCount(amount, location.Child("count")) : 1;
        return new AbilityEffect.DealEncounterCards(players, count);
    }

    internal static AbilityEffect.DealEncounterCard DealCardEffect(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "player");
        return new(Selected(fields, "card", location), LowerPlayer(Required(fields, "player", location), location.Child("player")));
    }

    internal static AbilityEffect.DiscardTop DiscardTopEffect(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "from", "count", "player");
        var from = SearchArea(Required(fields, "from", location), location.Child("from"));
        if (from is not (AbilitySearchArea.YourDeck or AbilitySearchArea.EncounterDeck))
        {
            throw location.Child("from").Error("discardTop requires an encounter or player deck");
        }
        var players = fields.TryGetValue("player", out var player) ? Players(player, location.Child("player")) : null;
        if (players is not null && from != AbilitySearchArea.YourDeck)
        {
            throw location.Child("from").Error("a player-qualified discardTop requires 'yourDeck'");
        }
        return new(from, players, Numeric(fields, "count", location));
    }

    internal static AbilityEffect.PutIntoPlay PutIntoPlayEffect(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "player", "where");
        bool intoGameArea = fields.TryGetValue("where", out var where)
            && Text(where, location.Child("where")) switch
            {
                "yourGameArea" => true,
                var name => throw location.Child("where").Error(
                    $"'{name}' is not a place putIntoPlay names: a card enters where its type goes for 'player', "
                    + "so omit 'where', or write 'yourGameArea' for a villain entering the resolving player's game area"),
            };
        AbilityPlayer? player = fields.TryGetValue("player", out var named)
            ? AbilityConditionLowering.LowerPlayer(named, location.Child("player")) : null;
        if (player is not null && intoGameArea)
        {
            throw location.Child("player").Error(
                "putIntoPlay into 'yourGameArea' is the resolving player's game area and takes no 'player'");
        }
        return new(Selected(fields, "card", location), player, intoGameArea);
    }

    private static bool TopRest(IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location) =>
        !fields.TryGetValue("rest", out var rest) ? false : Text(rest, location.Child("rest")) switch
        {
            "discard" => false,
            "bottomOfDeck" => true,
            var name => throw location.Child("rest").Error($"'{name}' is not a supported place for the other looked-at cards"),
        };

    internal static AbilityEffect ChoiceFromPile(AbilityValue value, AbilityLocation location, bool top)
    {
        string count = top ? "count" : "max";
        var fields = top ? Fields(value, location, count, "rest") : Fields(value, location, count, "min", "differentTitles", "resource", "set");
        int maximum = NonnegativeCount(Required(fields, count, location), location.Child(count));
        if (top) return new AbilityEffect.ChooseTopForHand(maximum, TopRest(fields, location));
        int minimum = fields.TryGetValue("min", out var min) ? NonnegativeCount(min, location.Child("min")) : 1;
        if (minimum > maximum) throw location.Error("minimum cannot exceed maximum");
        return new AbilityEffect.ChooseDiscardToShuffle(maximum)
        {
            Minimum = minimum,
            DifferentTitles = !fields.ContainsKey("differentTitles") || Boolean(fields, "differentTitles", location),
            Resource = fields.TryGetValue("resource", out var resource) ? Resource(resource, location.Child("resource")) : null,
            Set = OptionalText(fields, "set", location),
        };
    }

    /// <summary>Whether a removal's count is a number the payer chooses: <c>{"upTo": N}</c> or <c>"anyNumber"</c>.</summary>
    internal static bool ChoosesCount(AbilityValue removal) =>
        removal is AbilityValue.Map map && ChoosesCount(map.Entries);

    private static bool ChoosesCount(IReadOnlyDictionary<string, AbilityValue> fields) =>
        fields.TryGetValue("count", out var count)
        && (count is AbilityValue.Word { Value: AbilitySpendLowering.AnyNumber }
            || count is AbilityValue.Map range && range.Entries.ContainsKey(AbilityCostChoiceLowering.UpTo));

    /// <summary>Lowers <c>removeCounters</c> whose count the payer chooses.</summary>
    /// <remarks>
    /// rr:choose-game-element.3 and .4 print "up to" a number and "any number"; rr:cost.9 makes
    /// either at least one before the arrow. The count takes the spelling a cost choice of cards
    /// takes, so the two chosen numbers of a cost are written one way.
    /// </remarks>
    internal static AbilityCostEffect.RemoveChosenCounters ChosenCountersCost(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "counter", "count");
        string counter = Text(Required(fields, "counter", location), location.Child("counter"));
        if (counter.Length == 0) throw location.Child("counter").Error("expected a nonempty counter name");
        return new(Selected(fields, "card", location), counter,
            AbilityCostChoiceLowering.Count(Required(fields, "count", location), location.Child("count")));
    }

    internal static AbilityEffect CountersEffect(AbilityValue value, AbilityLocation location, bool remove)
    {
        var fields = Fields(value, location, "card", "counter", "count");
        string counter = Text(Required(fields, "counter", location), location.Child("counter"));
        if (counter.Length == 0)
        {
            throw location.Child("counter").Error("expected a nonempty counter name");
        }
        var card = Selected(fields, "card", location);
        // No printed card chooses a number of counters after the arrow, so the engine has no
        // prompt for one there; refusing it is ours.
        if (remove && ChoosesCount(fields))
            throw location.Child("count").Error("a chosen number of counters ('upTo', 'anyNumber') stands only before the arrow");
        var count = Numeric(fields, "count", location);
        // A written number of counters to remove is at least one; an amount is read when the
        // removal is paid or resolves.
        if (remove && count is AbilityNumber.Constant { Value: <= 0 })
            throw location.Child("count").Error("expected a positive integer");
        return remove ? new AbilityCounterEffect.RemoveCounters(card, counter, count)
            : new AbilityCounterEffect.PlaceCounters(card, counter, count);
    }

    internal static AbilityPricingEffect.ReduceNextCardCost ReduceCostEffect(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "player", "amount", "kind", "trait", "until");
        bool any = Required(fields, "player", location) is AbilityValue.Word { Value: "any" };
        var kind = fields.TryGetValue("kind", out var cardKind)
            ? ConditionCardKind(cardKind, location.Child("kind")) : (Marvel.Rules.State.CardKind?)null;
        string? trait = OptionalText(fields, "trait", location);
        var filter = kind is null && trait is null ? null : new Marvel.Rules.Play.CardCostFilter(kind, trait);
        return new(any ? AbilityPlayer.You : LowerPlayer(fields["player"], location.Child("player")),
            Numeric(fields, "amount", location))
        {
            AnyPlayer = any,
            Filter = any ? new(kind, trait) : filter,
            Until = ReductionExpiry(fields, any, location),
        };
    }

    // Engine choice: "this turn" spells EndOfTurn; omitted, a reduction lasts the phase.
    private static string ReductionExpiry(
        IReadOnlyDictionary<string, AbilityValue> fields, bool any, AbilityLocation location)
    {
        string? until = OptionalText(fields, "until", location);
        if (until is not (null or Marvel.Rules.Timing.TimingPoints.EndOfTurn))
            throw location.Child("until").Error("a card cost reduction can only last until EndOfTurn");
        if (any && until is not null)
            throw location.Child("until").Error("a reduction for any player lasts the phase");
        return until ?? Marvel.Rules.Timing.TimingPoints.EndOfPlayerPhase;
    }

    internal static AbilityEffect.ThwartGroup GroupThwartEffect(AbilityValue value, AbilityLocation location, AbilityThwartSelection selection)
    {
        var fields = Fields(value, location, "schemes", "power");
        // The power's name, when it has one, holds every scheme the group selects.
        var power = LowerEffect(Required(fields, "power", location), location.Child("power") with { InSchemeGroup = true });
        if (power is not AbilityEffect.Power { Kind: AbilityPowerKind.Thwart } thwart)
        {
            throw location.Child("power").Error("expected a thwart power");
        }
        // Each scheme of a group is judged by the group's own selection, which reads no ignored set.
        if (thwart.Grants.Any(AbilityActivityGrantLowering.Ignores))
            throw location.Child("power").Error("a thwart of several schemes cannot say what it ignores");
        return new(selection, Selected(fields, "schemes", location), thwart);
    }

    /// <summary>The effect <c>activate</c> states: enemies activate, each making an attack or a scheme.</summary>
    /// <remarks>
    /// rr:activation: "There are two types of enemy activations: an attack activation and a scheme
    /// activation", and <c>kind</c> names which. With no <c>kind</c> the attacked player's form
    /// decides, as in the villain phase: rr:activation.1, "If the player is in hero form, the
    /// villain attacks", and rr:activation.2, "If the player is in alter-ego form, the villain
    /// schemes." Reading a card's "activates against you" by those two clauses is ours; no clause
    /// says it of a card ability. <c>enemy</c> names the enemies (rr:enemy),
    /// <c>target</c> the one character attacked or the player schemed against, and <c>amount</c> is
    /// added to ATK or SCH for that activation only. The slot names are ours.
    /// </remarks>
    internal static AbilityEffect.ActivateEnemies Activate(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "enemy", "kind", "target", "amount", "dynamic", "dealBoostCards", "chooseEnemy");
        var kind = ActivationKind(fields, location);
        bool attack = kind == AbilityActivationKind.Attack;
        bool chooseOne = SelectOneAttacker(fields, location, attack);
        if (!attack && fields.ContainsKey("dealBoostCards"))
            throw location.Error("dealBoostCards is supported only for attacks");
        AbilityCardSelection? against = null;
        bool engagedHero = false;
        if (fields.TryGetValue("target", out var target))
        {
            engagedHero = target is AbilityValue.Word { Value: "engagedHero" };
            // "Attacks that hero" names an attack; the engaged hero is no player whose form decides.
            if (engagedHero && !attack)
                throw location.Child("target").Error("engagedHero is supported only for attacks");
            if (!engagedHero)
            {
                against = SelectCards(target, location.Child("target"));
            }
        }
        return new(kind, Selected(fields, "enemy", location), against, engagedHero, Boolean(fields, "dynamic", location))
        {
            ChooseOneEnemy = chooseOne,
            DealBoostCards = !fields.ContainsKey("dealBoostCards") || Boolean(fields, "dealBoostCards", location),
            Modifier = fields.TryGetValue("amount", out var modifier)
                ? Number(modifier, location.Child("amount")) : null,
        };
    }

    private static AbilityActivationKind ActivationKind(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location)
    {
        if (!fields.TryGetValue("kind", out var kind)) return AbilityActivationKind.ByForm;
        return Text(kind, location.Child("kind")) switch
        {
            "attack" => AbilityActivationKind.Attack,
            "scheme" => AbilityActivationKind.Scheme,
            _ => throw location.Child("kind").Error("expected 'attack' or 'scheme'"),
        };
    }

    private static bool SelectOneAttacker(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location, bool attack)
    {
        if (!fields.TryGetValue("chooseEnemy", out var chooser)) return false;
        FixedWord(chooser, location.Child("chooseEnemy"), "firstPlayer");
        if (!attack || Boolean(fields, "dynamic", location))
            throw location.Error("chooseEnemy requires a nondynamic enemy attack");
        return true;
    }
}
