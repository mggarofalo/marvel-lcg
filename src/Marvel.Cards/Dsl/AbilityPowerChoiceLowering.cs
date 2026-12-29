using Marvel.Cards.Run;

namespace Marvel.Cards.Dsl;

/// <summary>Holds a choice of a card inside an attack's or a thwart's effect to the shapes the runtime resolves.</summary>
/// <remarks>
/// <para>
/// rr:ability.4 resolves an ability's sentences in order, so a card a later sentence acts on
/// ("Deal 3 damage to another enemy", "remove 2 threat from a different scheme") is chosen when
/// that sentence is reached, on the board the earlier ones left. rr:attack-player-ability-type.2.1
/// and rr:thwart.2.1 make the whole effect one attack or one thwart, so the card chosen is a
/// target of that power and is judged as one when it is offered.
/// </para>
/// <para>
/// The bounds are ours, each named by its message: the choice is the last thing its power does
/// on every path, it is made among cards in play by the player resolving the ability, what it
/// does to the card chosen is plain instructions, and the power is aimed at one card or at none.
/// </para>
/// <para>
/// An attack with no <c>target</c> takes its enemies from its damage sentences as each resolves
/// ("deal 1 damage to each minion", then an enemy chosen). It must deal attack damage somewhere,
/// and nothing in it can read <c>chosen</c> outside a choice of its own.
/// </para>
/// </remarks>
internal static class AbilityPowerChoiceLowering
{
    /// <summary>Whether <paramref name="effect"/> holds a choice of a card anywhere in it.</summary>
    internal static bool Holds(AbilityEffect effect) => Walk(effect).Any(node => node is AbilityEffect.ChooseCard);

    /// <summary>Refuses a choice among a power's own sentences that is not held to the bounds above.</summary>
    internal static void Validate(AbilityEffect body, AbilityPowerKind kind, bool several, AbilityLocation location)
    {
        if (!Holds(body)) return;
        if (kind == AbilityPowerKind.Defense || several)
            throw location.Error("a choice of a card inside a power's effect needs an attack or thwart aimed at one card or at none");
        Last(body, last: true, location);
    }

    /// <summary>Whether an attack with no target takes its enemies from its own damage sentences.</summary>
    internal static bool Targetless(AbilityEffect body, AbilityValue written, AbilityLocation location)
    {
        if (!Walk(body).Any(node => node is AbilityEffect.AttackDamage)) return false;
        if (AbilityNameScopes.ReadsChosen(written))
            throw location.Error("an attack with no target has no 'chosen' outside a choice in its effect");
        return true;
    }

    /// <summary>Refuses a choice in the effect of a thwart that a group of schemes repeats.</summary>
    internal static void ValidatePlacement(AbilityEffect effect, AbilityLocation location)
    {
        if (effect is AbilityEffect.ThwartGroup group && Holds(group.Thwart.Effect))
            throw location.Error("a choice of a card inside a power's effect needs an attack or thwart aimed at one card or at none");
        foreach (var child in AbilityEffectStructure.AllEffectChildren(effect)) ValidatePlacement(child, location);
    }

    // The choice ends the power on every path: the last step of a seq, a branch of an if, or what follows then.
    private static void Last(AbilityEffect node, bool last, AbilityLocation location)
    {
        switch (node)
        {
            case AbilityEffect.ChooseCard choice:
                if (!last) throw location.Error("a choice of a card inside a power's effect is the last thing that power does");
                Shape(choice, location);
                return;
            case AbilityEffect.Sequence sequence:
                for (int index = 0; index < sequence.Effects.Length; index++)
                    Last(sequence.Effects[index], last && index == sequence.Effects.Length - 1, location);
                return;
            case AbilityEffect.Conditional conditional:
                if (conditional.Then is { } then) Last(then, last, location);
                if (conditional.Else is { } otherwise) Last(otherwise, last, location);
                return;
            case AbilityEffect.Dependent dependent:
                Last(dependent.Effect, last: false, location);
                Last(dependent.Continuation, last, location);
                return;
            // A choice inside any other instruction is not this form; the runtime still raises
            // where resolving it would suspend the power.
            default:
                return;
        }
    }

    private static void Shape(AbilityEffect.ChooseCard choice, AbilityLocation location)
    {
        if (choice.FirstPlayerChooses)
            throw location.Error("a choice of a card inside a power's effect is made by the player resolving it: no 'chooser'");
        // What an attack damages or a thwart removes threat from is in play; only `select` without
        // `in` says of every card it keeps that it is.
        if (choice.From is not AbilityCardSelection.Filtered { Filter.OutOfPlay: false })
            throw location.Error("a choice of a card inside a power's effect is made from a select of cards in play");
        if (Walk(choice.Effect).FirstOrDefault(node => node is AbilityEffect.ChooseCard or AbilityEffect.Choose or AbilityEffect.Power
                or AbilityEffect.ThwartGroup or AbilityEffect.ForEach or AbilityEffect.EachTime or AbilityEffect.EachPlayer
                or AbilityEffect.Dependent) is { } inner)
            throw location.Error($"a choice of a card inside a power's effect does plain instructions to the card chosen, not '{inner.OperationName()}'");
    }

    private static IEnumerable<AbilityEffect> Walk(AbilityEffect effect) =>
        new[] { effect }.Concat(AbilityEffectStructure.AllEffectChildren(effect).SelectMany(Walk));
}
