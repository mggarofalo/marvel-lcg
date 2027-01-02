using Marvel.Cards.Dsl;
using static Marvel.Cards.Run.AbilitySelectionPhrase;
using static Marvel.Cards.Run.AbilityValuePhrase;

namespace Marvel.Cards.Run;

/// <summary>Phrases of the records that place, remove, move or prevent damage, threat, counters and statuses.</summary>
/// <remarks>
/// An amount is the printed one; the phrase never forecasts what modifiers,
/// prevention or the board will make of it. The wording is ours and follows
/// the printed verbs: deal, heal, place, remove, move, prevent.
/// </remarks>
internal static class AbilityTokenPhrases
{
    internal static string Damage(AbilityEffect.Damage damage) =>
        damage.Taken ? Taken(damage) : (damage.Maximum is { } maximum
            ? $"choose up to {maximum} different recipients among {Of(damage.Cards)} and deal {Quantity(damage.Amount, "damage")} to each; choosing none deals no damage"
            : $"deal {Quantity(damage.Amount, "damage")} to {Of(damage.Cards)}")
        + (damage.IgnoresTough ? ", ignoring tough" : "");

    // A card prints "take N damage" of the player resolving it; any other card is named.
    private static string Taken(AbilityEffect.Damage damage) =>
        damage.Cards is AbilityCardSelection.Bound { Binding: AbilityCardBinding.You }
            ? $"take {Quantity(damage.Amount, "damage")}"
            : $"{Of(damage.Cards)} takes {Quantity(damage.Amount, "damage")}";

    internal static string AttackDamage(AbilityEffect.AttackDamage damage) =>
        $"deal {Quantity(damage.Amount, "attack damage")} to {Of(damage.Cards)}"
        + (damage.Distributed ? ", divided as you choose" : "");

    internal static string IndirectDamage(AbilityEffect.IndirectDamage damage) =>
        $"assign {Quantity(damage.Amount, "indirect damage")} among {Of(damage.Among)}";

    internal static string MoveDamage(AbilityEffect.MoveDamage move) =>
        $"move {Quantity(move.Amount, "damage")} from {Of(move.From)} to {Of(move.To)}{(move.Attack ? " as attack damage" : "")}";

    internal static string Heal(AbilityEffect.Heal heal) => $"heal {Quantity(heal.Amount, "damage")} from {Of(heal.Card)}";

    internal static string SetHitPoints(AbilityEffect.SetHitPoints set) =>
        $"set the remaining hit points of {Of(set.Card)} to {AbilityValuePhrase.Amount(set.Remaining)}";

    internal static string PlaceThreat(AbilityEffect.PlaceThreat place) => $"place {Quantity(place.Amount, "threat")} on {Of(place.Schemes)}";

    internal static string RemoveThreat(AbilityEffect.RemoveThreat remove) =>
        $"remove {Quantity(remove.Amount, "threat")} from {Of(remove.Schemes)}"
        + (remove.Maximum is { } maximum ? $" (maximum {maximum})" : "");

    internal static string MoveThreat(AbilityEffect.MoveThreat move) =>
        $"move {(move.All ? "all threat" : Quantity(move.Amount, "threat"))} from {Of(move.From)} to {Of(move.To)}";

    internal static string PreventThreat(AbilityEffect.PreventThreat prevent) => $"prevent {Quantity(prevent.Amount, "threat")}";

    internal static string PreventDamage(AbilityEffect.PreventDamage prevent) =>
        $"prevent {Quantity(prevent.Amount, "damage")}"
        + (prevent.Payment is { } payment ? $", removing a {payment.Counter} counter from {Of(payment.Holder)} for each" : "");

    internal static string PreventDamageFrom(AbilityEffect.PreventDamageFrom prevent) =>
        $"prevent all damage to this card from {Trait(prevent.SourceTrait)} {Kind(prevent.SourceKind)} cards";

    internal static string PreventDamageWhile(AbilityEffect.PreventDamageWhile prevent) =>
        $"while {AbilityConditionPhrase.Of(prevent.Condition)}, prevent all damage to {(prevent.Target is { } target ? Of(target) : "this card")}";

    internal static string PlaceCounters(AbilityCounterEffect.PlaceCounters place) =>
        $"place {Count(place.Count, place.Counter + " counter")} on {Of(place.Card)}";

    internal static string RemoveCounters(AbilityCounterEffect.RemoveCounters remove) =>
        remove.Every ? $"remove each {remove.Counter} counter from {Of(remove.Card)}"
            : $"remove {Count(remove.Count, remove.Counter + " counter")} from {Of(remove.Card)}";

    internal static string RemoveChosenCounters(AbilityCostEffect.RemoveChosenCounters remove) =>
        (remove.Ceiling is { } ceiling
            ? $"remove up to {Count(new AbilityNumber.Constant(ceiling), remove.Counter + " counter")}"
            : $"remove any number of {remove.Counter} counters") + $" from {Of(remove.Card)}";

    internal static string MoveCounters(AbilityCounterEffect.MoveCounters move) =>
        $"move {Count(move.Count, move.Counter + " counter")} from {Of(move.From)} to {Of(move.To)}";

    // The verbs printed text uses for the status cards it names.
    internal static string GiveStatus(AbilityEffect.GiveStatus status) => status.Status switch
    {
        "stunned" => $"stun {Of(status.Cards)}",
        "confused" => $"confuse {Of(status.Cards)}",
        _ => $"give a {status.Status} status card to {Of(status.Cards)}",
    };

    internal static string ReplaceStatus(AbilityEffect.ReplaceStatus status) =>
        $"replace the status card on {Of(status.Card)} with a {status.Status} status card";

    internal static string RemoveStatuses(AbilityEffect.RemoveStatuses statuses) =>
        $"remove {(statuses.Statuses.IsDefaultOrEmpty ? "every" : string.Join(" and ", statuses.Statuses))} status card from {Of(statuses.Cards)}";

    internal static string ChooseStatusRecipients(AbilityEffect.ChooseStatusRecipients choice) =>
        $"choose {(choice.Count is { } count ? Amount(count) : $"up to {choice.Maximum}")} of {Of(choice.From)} and give each a {choice.Status} status card";

    internal static string ChooseHealRecipients(AbilityRecipientEffect.ChooseHealRecipients choice) =>
        $"choose up to {choice.Maximum} of {Of(choice.From)} and heal {choice.Amount} damage from each";

    internal static string DelayedStun(AbilityEffect.DelayedStun stun) =>
        $"stun the {(stun.HeroOnly ? "hero" : "character")} damaged by the {(stun.During is null ? "attack" : "attack or activation")}";

    internal static string HealOnEnemyDamage(AbilityEnemyDamageEffect.HealOnEnemyDamage heal) =>
        $"{AbilityModifierPhrases.Until(heal.Until)}, heal {heal.Amount} damage from your identity each time you deal damage to an enemy";

    internal static string IncreaseExcessDamage(AbilityEnemyDamageEffect.IncreaseExcessDamage increase) =>
        $"increase this attack's excess damage by {increase.Amount}";
}
