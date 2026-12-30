using System.Globalization;
using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>How an effect's phrase names an amount or a player.</summary>
/// <remarks>
/// An amount the record fixes is named by its value. One the board decides is
/// named by what it measures, never by its current value, so the phrase says
/// what is known and leaves the rest unresolved. The wording is ours.
/// </remarks>
internal static class AbilityValuePhrase
{
    /// <summary>The resource a symbol names: "physical", "mental", "energy" or "wild".</summary>
    internal static string Resource(char resource) => resource switch
    {
        'R' => "physical", 'B' => "mental", 'Y' => "energy", 'G' => "wild",
        _ => throw new InvalidOperationException("Unknown checked resource"),
    };

    /// <summary>The amount: "2", "the threat on the main scheme".</summary>
    internal static string Amount(AbilityNumber amount) => amount switch
    {
        AbilityNumber.Constant constant => constant.Value.ToString(CultureInfo.InvariantCulture),
        AbilityNumber.PerPlayer per => $"{per.Value.ToString(CultureInfo.InvariantCulture)} per player",
        AbilityNumber.Result result => "the recorded " + Words(result.Name),
        AbilityNumber.Sum sum => string.Join(" plus ", sum.Operands.Select(Amount)),
        AbilityNumber.Product product => string.Join(" times ", product.Operands.Select(Amount)),
        AbilityNumber.Minimum minimum => "the least of " + string.Join(" and ", minimum.Operands.Select(Amount)),
        AbilityNumber.FloorDivide divide => string.Join(" divided by ", divide.Operands.Select(Amount)) + ", rounded down",
        AbilityNumber.CardValue value => $"the {Property(value.Property)} on {AbilitySelectionPhrase.Of(value.Card)}",
        AbilityNumber.Counters counters =>
            $"the number of {counters.Counter} counters on {AbilitySelectionPhrase.Of(counters.Card)}",
        AbilityNumber.Modified { Field: Marvel.Rules.Play.BasicUse.InUse } modified => $"the matching power of {AbilitySelectionPhrase.Of(modified.Card)}",
        AbilityNumber.Modified modified => $"the {modified.Field} of {AbilitySelectionPhrase.Of(modified.Card)}",
        AbilityNumber.Count count => $"the number of {AbilitySelectionPhrase.Of(count.Cards)}",
        AbilityNumber.SumPrintedCost cost => $"the total printed cost of {AbilitySelectionPhrase.Of(cost.Cards)}",
        AbilityNumber.Conditional conditional =>
            $"{Amount(conditional.Then)} if {AbilityConditionPhrase.Of(conditional.Test)}, otherwise {Amount(conditional.Else)}",
        AbilityNumber.Measure measure => AbilityAmountDescription.Total(measure)
            ?? throw new InvalidOperationException("every measure has a phrase"),
        AbilityNumber.Payment { Part: AbilityPaymentPart.Overpaid } overpaid =>
            $"the {(overpaid.Resource is { } type ? Resource(type) + " " : "")}resources spent beyond this card's cost",
        AbilityNumber.Payment paid => $"the number of {(paid.Resource is { } type ? Resource(type) + " " : "")}resources spent",
        AbilityNumber.ResolutionValue value => Resolution(value.Kind),
        _ => throw new InvalidOperationException($"amount '{amount.GetType().Name}' has no phrase"),
    };

    /// <summary>A count of a noun: "1 card", "2 cards", "cards equal to the threat on the villain".</summary>
    internal static string Count(AbilityNumber amount, string noun) => amount switch
    {
        AbilityNumber.Constant constant => Count(constant.Value, noun),
        _ => $"{noun}s equal to {Amount(amount)}",
    };

    /// <summary>A quantity of an uncounted token: "2 damage", "damage equal to the threat on the villain".</summary>
    internal static string Quantity(AbilityNumber amount, string token) => amount switch
    {
        AbilityNumber.Constant constant => $"{constant.Value.ToString(CultureInfo.InvariantCulture)} {token}",
        // Two printed values under one test read as the printed choice between them.
        AbilityNumber.Conditional { Then: AbilityNumber.Constant then, Else: AbilityNumber.Constant otherwise } conditional =>
            $"{then.Value.ToString(CultureInfo.InvariantCulture)} {token} if {AbilityConditionPhrase.Of(conditional.Test)}, "
            + $"otherwise {otherwise.Value.ToString(CultureInfo.InvariantCulture)}",
        _ => $"{token} equal to {Amount(amount)}",
    };

    /// <summary>A character statistic as cards print it: "ATK", "THW"; any other field by its own word.</summary>
    internal static string Stat(string field) => field switch
    {
        "attack" => "ATK",
        "thwart" => "THW",
        "defense" => "DEF",
        "recover" or "recovery" => "REC",
        "scheme" => "SCH",
        "health" => "hit points",
        _ => field.Replace('_', ' '),
    };

    internal static string Count(long count, string noun) =>
        $"{count.ToString(CultureInfo.InvariantCulture)} {noun}{(count == 1 ? "" : "s")}";

    /// <summary>The player as the subject of an instruction: "you", "the first player".</summary>
    internal static string Player(AbilityPlayer player) => player switch
    {
        AbilityPlayer.TriggerPlayer => "the triggering player",
        AbilityPlayer.You => "you",
        AbilityPlayer.Controller => "this card's controller",
        AbilityPlayer.ChosenPlayer => "the chosen player",
        AbilityPlayer.EngagedPlayer => "the engaged player",
        AbilityPlayer.FirstPlayer => "the first player",
        AbilityPlayer.Defeater => "the defeating player",
        AbilityPlayer.ActivatedOrEngagedPlayer => "the player it activates against",
        _ => throw new InvalidOperationException($"player '{player}' has no phrase"),
    };

    /// <summary>The player's possessive: "your", "the first player's".</summary>
    internal static string Possessive(AbilityPlayer player) => player == AbilityPlayer.You ? "your" : Player(player) + "'s";

    /// <summary>The players as a subject: "you", "each player".</summary>
    internal static string Players(AbilityPlayerSelection players) => players switch
    {
        AbilityPlayerSelection.OnePlayer one => Player(one.Player),
        AbilityPlayerSelection.AllPlayers => "each player",
        _ => throw new InvalidOperationException($"players '{players.GetType().Name}' have no phrase"),
    };

    /// <summary>The hands of the players: "your hand", "each player's hand".</summary>
    internal static string Hands(AbilityPlayerSelection players) => players switch
    {
        AbilityPlayerSelection.OnePlayer one => Possessive(one.Player) + " hand",
        AbilityPlayerSelection.AllPlayers => "each player's hand",
        _ => throw new InvalidOperationException($"players '{players.GetType().Name}' have no phrase"),
    };

    /// <summary>Whether the subject takes a third-person verb: "you draw", "each player draws".</summary>
    internal static string Verb(AbilityPlayerSelection players, string verb) =>
        players is AbilityPlayerSelection.OnePlayer { Player: AbilityPlayer.You } ? verb : verb + "s";

    internal static string Verb(AbilityPlayer player, string verb) => player == AbilityPlayer.You ? verb : verb + "s";

    /// <summary>The words of a key: "treacheriesLookedAt" is "treacheries looked at".</summary>
    /// <remarks>A key the book names, a result or an event, is read as its words; the reading is ours.</remarks>
    internal static string Words(string key) => string.Concat(key.Select(letter =>
        char.IsUpper(letter) ? " " + char.ToLowerInvariant(letter) : letter.ToString())).TrimStart();

    private static string Property(AbilityCardNumberProperty property) => property switch
    {
        AbilityCardNumberProperty.Threat => "threat",
        AbilityCardNumberProperty.Damage => "damage",
        AbilityCardNumberProperty.RemainingHealth => "remaining hit points",
        AbilityCardNumberProperty.StartingHealth => "starting hit points",
        AbilityCardNumberProperty.BoostIcons => "boost icons",
        _ => throw new InvalidOperationException($"property '{property}' has no phrase"),
    };

    private static string Resolution(AbilityResolutionNumber kind) => kind switch
    {
        AbilityResolutionNumber.PowerAmount => "this power's amount",
        AbilityResolutionNumber.ActivationAttacksAgainstYou => "the number of attacks made against you this activation",
        AbilityResolutionNumber.CompletedAttackDamageDealt => "the damage the attack dealt",
        AbilityResolutionNumber.ReceivedAttackDamage => "the damage your identity took from the attack",
        AbilityResolutionNumber.AttackExcessDamage => "the attack's excess damage",
        AbilityResolutionNumber.IncomingDamage => "the damage about to be taken",
        AbilityResolutionNumber.AttackDamageDealt => "the damage the attack dealt its target",
        _ => throw new InvalidOperationException($"resolution number '{kind}' has no phrase"),
    };
}
