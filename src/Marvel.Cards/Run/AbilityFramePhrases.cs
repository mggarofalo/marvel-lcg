using Marvel.Cards.Dsl;
using static Marvel.Cards.Run.AbilityEffectPhrase;

namespace Marvel.Cards.Run;

/// <summary>Phrases of the records that order, choose between or repeat other effects.</summary>
/// <remarks>
/// A frame's phrase is its children's phrases joined by the words for how it
/// resolves them; it adds nothing about what the children do. "Then" is the
/// printed word for an effect that resolves only after the one before it
/// fully did (<c>rr:then</c>); the other joining words are ours.
/// </remarks>
internal static class AbilityFramePhrases
{
    internal static string Sequence(AbilityEffect.Sequence sequence) => Join("; ", sequence.Effects);

    internal static string Simultaneous(AbilityEffect.Simultaneous simultaneous) =>
        Join(" and ", simultaneous.Effects) is { Length: > 0 } both ? "at the same time, " + both : "";

    internal static string Conditional(AbilityEffect.Conditional conditional)
    {
        string test = AbilityConditionPhrase.Of(conditional.Test);
        return (conditional.Then, conditional.Else) switch
        {
            ({ } then, { } otherwise) => $"if {test}, {Clause(then)}; otherwise, {Clause(otherwise)}",
            ({ } then, null) => $"if {test}, {Clause(then)}",
            (null, { } otherwise) => $"unless {test}, {Clause(otherwise)}",
            (null, null) => string.Empty,
        };
    }

    internal static string Dependent(AbilityEffect.Dependent dependent) => (Clause(dependent.Effect), Clause(dependent.Continuation)) switch
    {
        (var first, "") => first,
        ("", var next) => dependent.OnFull ? "" : next,
        (var first, var next) => dependent.OnFull ? $"{first}, then {next}" : $"{first}; if that changes nothing, {next}",
    };

    internal static string EachPlayer(AbilityEffect.EachPlayer each) => each.DefeaterOnly
        ? $"the defeating player: {Clause(each.Effect)}"
        : $"each player{(each.InPlayerOrder ? ", in player order" : "")}: {Clause(each.Effect)}";

    internal static string ForEach(AbilityEffect.ForEach repeated) =>
        $"{Clause(repeated.Effect)}, repeated {AbilityValuePhrase.Amount(repeated.Count)} times";

    internal static string EachTime(AbilityEffect.EachTime each) =>
        $"{Clause(each.Effect)}; for each result where {AbilityConditionPhrase.Of(each.When)}, {Clause(each.Then)}";

    // An option that does nothing is the printed choice to decline.
    internal static string Choose(AbilityEffect.Choose choose) => "choose one: " + string.Join("; or ",
        choose.Descriptions.Length == choose.Options.Length ? choose.Descriptions
            : choose.Options.Select(option => Clause(option) is { Length: > 0 } clause ? clause : "do nothing"));

    internal static string ChooseCard(AbilityEffect.ChooseCard choice) =>
        $"{(choice.FirstPlayerChooses ? "the first player chooses" : "choose")} {AbilitySelectionPhrase.Candidate(choice.From)}: {Clause(choice.Effect)}";

    internal static string AfterActivation(AbilityEffect.AfterActivation after) =>
        $"after this activation, {Clause(after.Effect)}";

    internal static string Power(AbilityEffect.Power power) => $"{Kind(power.Kind)}: {Clause(power.Effect)}";

    internal static string ThwartGroup(AbilityEffect.ThwartGroup group) => group.Selection switch
    {
        AbilityThwartSelection.All => $"thwart {AbilitySelectionPhrase.Of(group.Schemes)}",
        AbilityThwartSelection.Distributed =>
            $"thwart, dividing {group.DistributionTotal} threat removal among {AbilitySelectionPhrase.Of(group.Schemes)}",
        AbilityThwartSelection.Different => $"thwart different schemes among {AbilitySelectionPhrase.Of(group.Schemes)}",
        AbilityThwartSelection.LegalPractice =>
            $"discard cards from your hand to thwart {AbilitySelectionPhrase.Of(group.Schemes)}, 1 threat for each",
        _ => throw new InvalidOperationException($"thwart selection '{group.Selection}' has no phrase"),
    };

    internal static string PayOrEffect(AbilityEffect.PayOrEffect pay) =>
        $"{(pay.ExhaustOnly ? "exhaust a card to " : "")}pay {Resources(pay)} or {Clause(pay.Otherwise)}";

    // A child that says nothing leaves no joining word behind.
    private static string Join(string separator, IEnumerable<AbilityEffect> effects) =>
        string.Join(separator, effects.Select(Clause).Where(clause => clause.Length > 0));

    private static string Resources(AbilityEffect.PayOrEffect pay)
    {
        var parts = pay.Resources.Select(symbol => AbilityBasicUseDescription.Resource(symbol) + " resource").ToList();
        if (pay.Generic > 0) parts.Add(AbilityValuePhrase.Count(pay.Generic, "resource"));
        return parts.Count == 0 ? "nothing" : string.Join(" and ", parts);
    }

    private static string Kind(AbilityPowerKind kind) => kind switch
    {
        AbilityPowerKind.Attack => "attack",
        AbilityPowerKind.Defense => "defend",
        AbilityPowerKind.Thwart => "thwart",
        _ => throw new InvalidOperationException($"power '{kind}' has no phrase"),
    };
}
