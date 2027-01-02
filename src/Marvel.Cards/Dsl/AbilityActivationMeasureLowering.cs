using System.Collections.Immutable;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers a measure over finished enemy activations: <c>activated</c> and <c>activation</c>.</summary>
/// <remarks>
/// <para>
/// rr:activation.7: "An effect that initiates an enemy activation is considered resolved after
/// that activation has fully resolved." <c>activated</c> is the activations this ability's
/// <c>activate</c> effects have made so far; <c>activation</c> is the one finished activation the
/// ability resolves after. An activation is not a card, so a measure over either reads no card
/// statistic: without <c>total</c> it is the number of activations made, and <c>total</c> takes
/// one of four facts of them.
/// </para>
/// <para>
/// The two words, the four facts and each limit on where they are read are ours.
/// </para>
/// </remarks>
internal static class AbilityActivationMeasureLowering
{
    /// <summary>The activation receipt a measure names, or null when it names cards, a tally or a payment.</summary>
    internal static AbilityActivationReceipt? Of(AbilityValue measure) =>
        measure is AbilityValue.Map map && map.Entries.TryGetValue("of", out var of) && of is AbilityValue.Word word
            ? word.Value switch
            {
                "activated" => AbilityActivationReceipt.Activated,
                "activation" => AbilityActivationReceipt.Activation,
                _ => null,
            }
            : null;

    /// <summary>An activation measure standing where any number stands.</summary>
    internal static AbilityNumber Lower(AbilityValue value, AbilityActivationReceipt receipt, AbilityLocation location)
    {
        var fields = Fields(value, location, "of", "total", "kind", "target");
        var fact = fields.TryGetValue("total", out var total) ? Fact(total, location.Child("total")) : AbilityActivationFact.Made;
        ImmutableArray<CardKind> kinds = [];
        if (fields.TryGetValue("kind", out var kind))
        {
            // rr:attack-enemy-activation.7 speaks of the attack's target being defeated; only a
            // count of defeated characters has kinds to tell apart.
            if (fact != AbilityActivationFact.Defeats)
                throw location.Child("kind").Error("'kind' keeps defeated characters of a kind: it stands with total 'defeats'");
            kinds = Kinds(kind, location.Child("kind"));
        }
        bool againstYou = false;
        if (fields.TryGetValue("target", out var target))
        {
            // rr:attack-enemy-activation.1: an activation is made against one player. Counting
            // those against the resolving player, and no other, is the one filter a card prints.
            if (receipt != AbilityActivationReceipt.Activated || fields.ContainsKey("total"))
                throw location.Child("target").Error("'target' counts the activations 'activated' made against a player: it takes no total");
            FixedWord(target, location.Child("target"), "you");
            againstYou = true;
        }
        return new AbilityNumber.Activations(receipt, fact, kinds, againstYou);
    }

    private static AbilityActivationFact Fact(AbilityValue value, AbilityLocation location) => Text(value, location) switch
    {
        "damage" => AbilityActivationFact.Damage,
        "threat" => AbilityActivationFact.Threat,
        "defeats" => AbilityActivationFact.Defeats,
        "undefended" => AbilityActivationFact.Undefended,
        var name => throw location.Error($"'{name}' is not a fact of an activation: expected damage, threat, defeats or undefended"),
    };

    // rr:attack-enemy-activation.7: what an attack defeats is its target, a character.
    private static ImmutableArray<CardKind> Kinds(AbilityValue value, AbilityLocation location)
    {
        AbilityValue[] words = value is AbilityValue.List list ? [.. list.Values] : [value];
        var kinds = words.Select(word => AbilityCardFilterLowering.Kind(word, location, role: false)).ToImmutableArray();
        if (kinds.IsEmpty || kinds.Distinct().Count() != kinds.Length)
            throw location.Error("expected one or more different card kinds");
        if (kinds.Any(kept => !CardKinds.IsCharacter(kept)))
            throw location.Error("an attack defeats characters: expected hero, alterEgo, ally, minion or villain");
        return kinds;
    }

    /// <summary>Refuses an activation measure where no finished activation can answer it.</summary>
    internal static void Validate(CardAbility ability, AbilityEffect effect, AbilityLocation location, IReadOnlyList<AbilityEffect> nodes)
    {
        if (Reads(nodes, AbilityActivationReceipt.Activated) && !nodes.Any(node => node is AbilityEffect.ActivateEnemies))
            throw location.Error("'activated' is the activations this ability made: no activate stands in its effect");
        // An attack's end hands the ability the finished attack (its actor says whose), and a
        // delayed effect is handed the activation it waited for. Nothing else holds one.
        bool attackEnded = ability.Trigger is { Event: Steps.AttackEnds, Actor: not null };
        var outside = attackEnded ? [] : OutsideDelay(effect).ToList();
        if (Reads(outside, AbilityActivationReceipt.Activation))
            throw location.Error("'activation' is the finished activation this ability resolves after: it is read inside "
                + "delayUntil with after 'activation', or when an enemy's attack ends");
    }

    private static bool Reads(IEnumerable<AbilityEffect> nodes, AbilityActivationReceipt receipt) =>
        nodes.SelectMany(node => AbilityEffectStructure.EffectNumbers(node).SelectMany(AbilityPaymentMeasureLowering.Leaves)
            .Concat(AbilityEffectStructure.EffectConditions(node).SelectMany(AbilityPaymentMeasureLowering.Leaves)))
            .Any(number => number is AbilityNumber.Activations read && read.Of == receipt);

    // Every node that is not inside the effect of a delayUntil after an activation.
    private static IEnumerable<AbilityEffect> OutsideDelay(AbilityEffect effect) =>
        effect is AbilityEffect.AfterActivation ? []
            : AbilityEffectStructure.AllEffectChildren(effect).SelectMany(OutsideDelay).Prepend(effect);
}
