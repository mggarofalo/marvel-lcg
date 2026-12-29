using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Dsl;

/// <summary>Refuses, when the book loads, a keyword for "this attack" where its ability can never have an attack.</summary>
/// <remarks>
/// <para>
/// rr:lasting-effects.6: an effect lasting for a period "can only be initiated during that time
/// period". A keyword the attack gains, standing in an attack's own effect, names that attack.
/// Standing anywhere else it names the attack its ability answers, else the innermost one in
/// progress (<see cref="Activities.For"/>), so whether there can be one is read off the
/// ability's timing and triggering condition (<see cref="ActivityInitiation"/>).
/// </para>
/// <para>
/// Two cases are certain and are refused: a constant or setup ability, which resolves in no
/// window of any attack (a constant speaks of a class of attacks instead), and an ability
/// answering the end of an attack, which is then over. Every other placement is left to the
/// board: an Action, a Response to damage or an ability answering a thwart may each resolve
/// while an attack is in progress. A card's grant for the activity in progress is not judged
/// here: it is not offered where there is none. Judging only the keyword at load is our choice.
/// </para>
/// </remarks>
internal static class AbilityActivityPlacement
{
    internal static void Validate(CardAbility ability, AbilityEffect effect, AbilityLocation location) =>
        Walk(ability.Trigger, effect, location, attack: false, thwart: false);

    private static void Walk(AbilityTrigger trigger, AbilityEffect effect, AbilityLocation location, bool attack, bool thwart)
    {
        if (Lasting(effect) is { } kind && !(kind == ActivityKind.Attack ? attack : kind == ActivityKind.Thwart && thwart))
        {
            string name = AbilityLastingDuration.Name(kind);
            if (trigger.Timing is AbilityType.Constant or AbilityType.Setup)
                throw location.Error($"a {trigger.Timing} ability resolves in no attack, thwart or activation, so nothing it does lasts for {name}");
            if (trigger.Event is { } answered && ActivityInitiation.Over(answered, kind))
                throw location.Error($"an ability answering '{answered}' resolves when {name} is over, so nothing it does lasts for it");
        }
        if (effect is AbilityEffect.Power power)
        {
            attack |= power.Kind == AbilityPowerKind.Attack;
            thwart |= power.Kind == AbilityPowerKind.Thwart;
        }
        foreach (var child in AbilityEffectStructure.AllEffectChildren(effect)) Walk(trigger, child, location, attack, thwart);
    }

    // The one activity in progress whose own grant a node is; a class of activities is no such node.
    private static ActivityKind? Lasting(AbilityEffect effect) =>
        effect is AbilityActivityEffect.Grant grant ? grant.Activity : null;
}
