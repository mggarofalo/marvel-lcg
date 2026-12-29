using Marvel.Cards.Dsl;
using Marvel.Rules.Timing;
using static Marvel.Cards.Run.AbilitySelectionPhrase;
using static Marvel.Cards.Run.AbilityValuePhrase;

namespace Marvel.Cards.Run;

/// <summary>Phrases of the records that grant values, change prices, permit plays or resolve other abilities.</summary>
/// <remarks>The wording is ours; a modifier is named by what it changes and for how long.</remarks>
internal static class AbilityModifierPhrases
{

    internal static string ModifyPlayedEvent(AbilityEffect.ModifyPlayedEvent modify) =>
        $"increase each {EventQuantity(modify.Kind)} instance of this event by {modify.Amount} until this play finishes";

    // The lowering names the two quantities an event modifier can change.
    private static string EventQuantity(string kind) => kind switch
    {
        "eventDamage" => "damage",
        "eventThreatRemoval" => "threat removal",
        _ => throw new InvalidOperationException($"event quantity '{kind}' has no phrase"),
    };

    internal static string ChangeForm(AbilityEffect.ChangeForm change) => $"{Player(change.Player)} {Verb(change.Player, "change")} to " + change.Destination switch
    {
        AbilityFormDestination.Form form => $"{form.Name} form",
        AbilityFormDestination.Face => "the named face",
        AbilityFormDestination.OtherHero => "another hero form",
        _ => throw new InvalidOperationException($"form destination '{change.Destination.GetType().Name}' has no phrase"),
    };

    internal static string GainSurge(AbilityEffect.GainSurge surge) => $"gain surge {surge.Instances} time{(surge.Instances == 1 ? "" : "s")}";

    internal static string PlayFromHand(AbilityCardPlayEffect.PlayFromHand play) =>
        $"{(play.Optional ? "you may play" : "play")} a card from your hand, reducing its cost by {play.Reduction}";

    internal static string MarkThisRound(AbilityRoundEffect.MarkThisRound mark) => $"record {mark.Mark} until the end of the round";

    internal static string Generate(AbilityEffect.Generate generate) => "generate " + string.Join(" and ",
        generate.Resources.Select(symbol => AbilityValuePhrase.Resource(symbol) + " resource"));

    internal static string DoubleResourceFor(AbilityEffect.DoubleResourceFor resources) =>
        $"resources this card generates count twice for {resources.Classification} cards";

    internal static string ReduceFirstAllyCost(AbilityPricingEffect.ReduceFirstAllyCost reduce) =>
        $"the first ally played each round costs {reduce.Amount} less";

    internal static string ReduceUpgradeCostOnThis(AbilityPricingEffect.ReduceUpgradeCostOnThis reduce) =>
        $"each upgrade played onto this card costs {reduce.Amount} less";

    internal static string ReduceSelfCostPerEngagedMinion(AbilityPricingEffect.ReduceSelfCostPerEngagedMinion reduce) =>
        $"this card costs {reduce.Amount} less for each minion engaged with you";

    internal static string ReduceSelfCostPerControlledTrait(AbilityPricingEffect.ReduceSelfCostPerControlledTrait reduce) =>
        $"this card costs {reduce.Amount} less for each {Trait(reduce.Trait)} card you control";

    internal static string IncreaseNextEventCost(AbilityPricingEffect.IncreaseNextEventCost increase) =>
        $"your next event costs {increase.Amount} more; discard this card after that event";

    internal static string ReduceNextCardCost(AbilityPricingEffect.ReduceNextCardCost reduce) =>
        $"the next {Matching(reduce.Filter)} {(reduce.AnyPlayer ? "any player" : Player(reduce.Player))} {(reduce.AnyPlayer || reduce.Player != AbilityPlayer.You ? "plays" : "play")} costs {Amount(reduce.Amount)} less, {Until(reduce.Until)}";

    private static string Matching(Marvel.Rules.Play.CardCostFilter? filter) =>
        filter is null ? "card" : $"{(filter.Trait is { } trait ? Trait(trait) + " " : "")}{(filter.Kind is { } kind ? Kind(kind) : "card")}";

    internal static string AllowPlayBeneath(AbilityEffect.AllowPlayBeneath allow) =>
        $"you may play {Trait(allow.Trait)} {Kind(allow.Kind)} cards beneath this card as if they were in your hand";

    internal static string AllowPlayFromDiscard(AbilityEffect.AllowPlayFromDiscard allow) =>
        "you may play this ally from your discard pile during your turn";

    internal static string GrantTrait(AbilityEffect.GrantTrait grant) =>
        $"give {Of(grant.Cards)} the {Trait(grant.Trait)} trait{Lasting(grant.Lasts)}";

    internal static string GrantField(AbilityEffect.GrantField grant) => grant.Class is { } every ? Class(grant, every)
        : grant.Field == PrintedText.Blanked
        ? $"blank the printed text box of {Of(grant.Cards)}{Lasting(grant.Lasts)}"
        // "Shadowcat ignores the guard keyword": a name the card ignores in everything it performs.
        : Marvel.Rules.Play.Ignorable.NameOf(grant.Field) is { } ignored
        ? $"{Of(grant.Cards)} ignores {ignored}"
        // "That ally does not take consequential damage for this use."
        : grant.Field == Marvel.Rules.Play.ConsequentialDamageWaiver.Field
        ? $"{Of(grant.Cards)} takes no consequential damage{Lasting(grant.Lasts)}"
        // "+2 to that power for this use": the statistic the answered basic power is made with.
        : grant.Field == Marvel.Rules.Play.BasicUse.InUse
        ? grant.Amount is AbilityNumber.Constant
            ? $"give {Of(grant.Cards)} {Signed(grant.Amount)} to the basic power in use{Lasting(grant.Lasts)}"
            : $"add {Amount(grant.Amount)} to the basic power {Of(grant.Cards)} is using{Lasting(grant.Lasts)}"
        : $"give {Of(grant.Cards)} {Signed(grant.Amount)} {Stat(grant.Field)}{Lasting(grant.Lasts)}";

    // "each basic attack by this card gains piercing", "each attack by your identity made with an
    // ARROW card gains ranged": a class of activities, said from the record. The wording is ours.
    private static string Class(AbilityEffect.GrantField grant, ActivityClass every)
    {
        string activity = every.Kind == ActivityKind.Thwart ? "thwart" : "attack";
        string made = every.Source switch
        {
            ActivitySource.BasicPower => $"each basic {activity} by {Of(grant.Cards)}",
            ActivitySource.Meeting { Test: AbilityCardTest test } =>
                $"each {activity} by {Of(grant.Cards)} made with {AbilityCardFilterPhrases.Indefinite(test.Filter)}",
            _ => $"each {activity} by {Of(grant.Cards)}",
        };
        if (every.Target is AbilityCardTest aimed) made += $" against {AbilityCardFilterPhrases.Indefinite(aimed.Filter)}";
        return grant.Field == Marvel.Rules.Play.ConsequentialDamageAmount.Field(every.Kind)
            ? $"{Of(grant.Cards)} takes {Signed(grant.Amount)} consequential damage after {made}"
            : $"{made} gains {grant.Field}";
    }

    internal static string DefineBaseValue(AbilityEffect.DefineBaseValue define) =>
        $"this card's base {define.Field} is {Amount(define.Value)}";

    internal static string DefineProfile(AbilityEffect.DefineProfile define) =>
        $"this card is {define.Profile.Title}, {Article(Kind(define.Profile.Kind))}";

    internal static string GrantTraitCharacters(AbilityEffect.GrantTraitCharacters grant) =>
        $"each {Trait(grant.Trait)} character gets {Stats(grant.Fields, $"+{grant.Amount}")}{Lasting(grant.Until)}";

    internal static string GrantControlledCharacters(AbilityEffect.GrantControlledCharacters grant) =>
        $"each character {Player(grant.Player)} {(grant.Player == AbilityPlayer.You ? "control" : "controls")} gets {Stats(grant.Fields, Signed(grant.Amount))}{Lasting(grant.Until)}";

    internal static string ResolveInvocation(AbilityEffect.ResolveInvocation resolve) => "resolve your captured Invocation's Special";

    internal static string DiscardInvocation(AbilityEffect.DiscardInvocation discard) =>
        "discard this Invocation and reveal the next one";

    internal static string ReturnInvocation(AbilityEffect.ReturnInvocation back) =>
        "return the captured Invocation faceup to the top of your Invocation deck";

    internal static string ActivateEnemies(AbilityEffect.ActivateEnemies activate) =>
        $"make {(activate.ChooseOneEnemy ? "one of " : "")}{Of(activate.Enemies)} {(activate.Attack ? "attack" : "scheme")}"
        + (activate.Against is { } against ? $" against {Of(against)}" : "");

    /// <summary>How long a lasting effect lasts, as the clause before it: "until the end of the turn".</summary>
    internal static string Until(string until) => until switch
    {
        TimingPoints.EndOfTurn => "until the end of the turn",
        TimingPoints.EndOfNextPlayerTurn => "until the end of your next turn",
        TimingPoints.EndOfPlayerPhase => "until the end of the player phase",
        TimingPoints.EndOfVillainPhase => "until the end of the villain phase",
        TimingPoints.EndOfPhase => "until the end of the phase",
        TimingPoints.EndOfRound => "until the end of the round",
        _ => "for a limited time",
    };

    // Each statistic is named with its own amount, as cards print "+1 THW and +1 ATK".
    private static string Stats(IEnumerable<string> fields, string amount) =>
        string.Join(" and ", fields.Select(field => $"{amount} {Stat(field)}"));

    private static string Lasting(string? until) => until is null ? "" : " " + Until(until);

    // "for this attack" is the printed duration (rr:lasting-effects); the wording is ours.
    private static string Lasting(AbilityGrantPeriod? period) => period switch
    {
        null => "",
        AbilityGrantPeriod.Until until => " " + Until(until.TimingPoint),
        AbilityGrantPeriod.During during => " for " + AbilityLastingDuration.Name(during.Activity),
        AbilityGrantPeriod.BasicPower => " for this use",
        _ => throw new InvalidOperationException("Unknown grant period"),
    };

    private static string Signed(AbilityNumber amount) => amount is AbilityNumber.Constant { Value: < 0 } negative
        ? Amount(negative) : "+" + Amount(amount);

    private static string Article(string noun) => AbilityConditionPhrase.Article(noun);
}
