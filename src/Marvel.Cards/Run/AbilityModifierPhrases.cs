using Marvel.Cards.Dsl;
using Marvel.Rules.Timing;
using static Marvel.Cards.Run.AbilitySelectionPhrase;
using static Marvel.Cards.Run.AbilityValuePhrase;

namespace Marvel.Cards.Run;

/// <summary>Phrases of the records that grant values, change prices, permit plays or resolve other abilities.</summary>
/// <remarks>The wording is ours; a modifier is named by what it changes and for how long.</remarks>
internal static class AbilityModifierPhrases
{
    internal static string BoostBasicUse(AbilityEffect.BoostBasicUse boost) => boost switch
    {
        { Overkill: true } => "give this basic attack overkill",
        { MatchingAlly: true } => "add the exhausted ally's matching power to this basic use",
        { Variable: { } variable } => $"add {Amount(variable)} to this basic use",
        _ => $"add {boost.Amount} to this basic use",
    };

    internal static string ModifyPlayedEvent(AbilityEffect.ModifyPlayedEvent modify) =>
        $"increase each {modify.Kind} instance of this event by {modify.Amount}";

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
        generate.Resources.Select(symbol => AbilityBasicUseDescription.Resource(symbol) + " resource"));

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
        $"your next event costs {increase.Amount} more";

    internal static string ReduceNextCardCost(AbilityPricingEffect.ReduceNextCardCost reduce) =>
        $"the next card {(reduce.AnyPlayer ? "any player" : Player(reduce.Player))} {(reduce.AnyPlayer || reduce.Player != AbilityPlayer.You ? "plays" : "play")} costs {Amount(reduce.Amount)} less, {Until(reduce.Until)}";

    internal static string AllowPlayBeneath(AbilityEffect.AllowPlayBeneath allow) =>
        $"you may play {Trait(allow.Trait)} {Kind(allow.Kind)} cards beneath this card as if they were in your hand";

    internal static string AllowPlayFromDiscard(AbilityEffect.AllowPlayFromDiscard allow) =>
        "you may play this ally from your discard pile during your turn";

    internal static string GrantTrait(AbilityEffect.GrantTrait grant) =>
        $"give {Of(grant.Cards)} the {Trait(grant.Trait)} trait{Lasting(grant.Until)}";

    internal static string GrantField(AbilityEffect.GrantField grant) =>
        $"give {Of(grant.Cards)} {Signed(grant.Amount)} {grant.Field}{Lasting(grant.Until)}";

    internal static string DefineBaseValue(AbilityEffect.DefineBaseValue define) =>
        $"this card's base {define.Field} is {Amount(define.Value)}";

    internal static string DefineProfile(AbilityEffect.DefineProfile define) =>
        $"this card is {define.Profile.Title}, {Article(Kind(define.Profile.Kind))}";

    internal static string GrantTraitCharacters(AbilityEffect.GrantTraitCharacters grant) =>
        $"each {Trait(grant.Trait)} character gets +{grant.Amount} {string.Join(" and ", grant.Fields)}{Lasting(grant.Until)}";

    internal static string GrantControlledCharacters(AbilityEffect.GrantControlledCharacters grant) =>
        $"each character {Player(grant.Player)} {(grant.Player == AbilityPlayer.You ? "control" : "controls")} gets {Signed(grant.Amount)} {string.Join(" and ", grant.Fields)}{Lasting(grant.Until)}";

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
        TimingPoints.EndOfAttack => "until the end of the attack",
        TimingPoints.EndOfActivation => "until the end of the activation",
        _ => "for a limited time",
    };

    private static string Lasting(string? until) => until is null ? "" : " " + Until(until);

    private static string Signed(AbilityNumber amount) => amount is AbilityNumber.Constant { Value: < 0 } negative
        ? Amount(negative) : "+" + Amount(amount);

    private static string Article(string noun) => AbilityConditionPhrase.Article(noun);
}
