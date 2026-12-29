using Marvel.Rules.Play;
using Marvel.Cards.Run;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Dsl;

/// <summary>Holds what an ability says about the basic power in use to an ability that answers a use of one.</summary>
/// <remarks>
/// <para>
/// "that power", "this use" and "that ally's matching power" each mean something only where a
/// basic power is being used (rr:basic-power.1). Whether the ability answers such a use is read
/// off its trigger (<see cref="ActivityInitiation"/>), so a row that could never have one is
/// refused when the book loads.
/// </para>
/// <para>
/// The matching power of an exhausted ally is captured by the cost that exhausts it and added
/// once: a standalone selected-ally cost and one grant in sequence. That bound is ours.
/// </para>
/// </remarks>
internal static class AbilityBasicUseLowering
{
    /// <summary>The amount that is the matching power of the ally the cost exhausted.</summary>
    internal const string ExhaustedAllyPower = "exhaustedAllyPower";

    internal static void Validate(CardAbility ability, AbilityEffect effect, AbilityLocation location)
    {
        ValidateMatching(ability, effect, location);
        if (NamesUse(effect) && !AnswersUse(ability.Trigger))
            throw location.Error("'basicPower' names the basic power in use: the ability must answer a use of one "
                + "(WhenBasicPowerInitiated, or an attack or thwart with source 'basicPower')");
    }

    private static void ValidateMatching(CardAbility ability, AbilityEffect effect, AbilityLocation location)
    {
        var cost = ability.Cost is { } syntax
            ? AbilityCostLowering.LowerCost(AbilityBookLowering.Syntax(syntax), location.Child("cost")) : null;
        int matches = MatchingCount(effect);
        bool matching = matches != 0;
        bool capture = cost is AbilityCost.ExhaustChosen { CaptureBasicUsePower: true };
        if (matching != capture)
            throw location.Error("matching basic power requires its standalone selected ally cost and effect");
        if (matching && (matches != 1 || !SequentialMatch(effect)))
            throw location.Error("matching ally power supports one sequential application only");
        // The matching power is the one in use, attack or thwart, so the ability answers a use of either.
        if (matching && (ability.Trigger.Event is not { } answered || ActivityInitiation.Begins(answered).Count != 2
            || ability.Trigger.Timing != AbilityType.Interrupt))
            throw location.Error("matching ally power requires the basic-power interrupt");
    }

    // Every occurrence the trigger admits carries a use of a basic power.
    private static bool AnswersUse(AbilityTrigger trigger) => trigger.Event is { } answered
        && ActivityInitiation.MayBeBasicPower(answered)
        && (trigger.Source is ActivitySource.BasicPower || ActivityInitiation.Begins(answered).Count == 2);

    private static bool NamesUse(AbilityEffect effect) =>
        effect is AbilityEffect.GrantField { Lasts: AbilityGrantPeriod.BasicPower }
            or AbilityEffect.GrantTrait { Lasts: AbilityGrantPeriod.BasicPower }
            or AbilityEffect.GrantField { Field: BasicUse.InUse }
        || AbilityEffectStructure.AllEffectChildren(effect).Any(NamesUse);

    private static bool Matching(AbilityEffect effect) => effect is AbilityEffect.GrantField
        { Amount: AbilityNumber.ResolutionValue { Kind: AbilityResolutionNumber.ExhaustedAllyPower } };

    private static int MatchingCount(AbilityEffect effect) =>
        (Matching(effect) ? 1 : 0) + AbilityEffectStructure.AllEffectChildren(effect).Sum(MatchingCount);

    private static bool SequentialMatch(AbilityEffect effect) => effect switch
    {
        _ when Matching(effect) => true,
        AbilityEffect.Sequence sequence => sequence.Effects.All(child =>
            MatchingCount(child) == 0 || SequentialMatch(child)),
        _ => false,
    };
}
