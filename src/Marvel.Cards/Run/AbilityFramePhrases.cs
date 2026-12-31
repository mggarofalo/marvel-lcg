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
        if (conditional is { Then: { } chosen, Else: { } fallback } && Clause(fallback) is { Length: > 0 } always
            && Clause(chosen).EndsWith("; " + always, StringComparison.Ordinal))
            return $"{Guarded(conditional, test, Clause(chosen)[..^(always.Length + 2)])}; either way, {always}";
        return (conditional.Then, conditional.Else) switch
        {
            ({ } then, { } otherwise) => $"if {test}, {Clause(then)}; otherwise, {Clause(otherwise)}",
            ({ } then, null) => Guarded(conditional, test, Clause(then)),
            (null, { } otherwise) => $"unless {test}, {Clause(otherwise)}",
            (null, null) => string.Empty,
        };
    }

    // A test that a choice has a candidate reads as the choice's own proviso.
    private static string Guarded(AbilityEffect.Conditional conditional, string test, string then) =>
        conditional is { Test: AbilityCondition.Exists exists, Then: AbilityEffect.ChooseCard choice }
            && AbilitySelectionPhrase.Candidate(exists.Cards) == AbilitySelectionPhrase.Candidate(choice.From)
            && then.IndexOf(':', StringComparison.Ordinal) is var colon and > 0
            ? $"{then[..colon]}, if there is one{then[colon..]}"
            : $"if {test}, {then}";

    internal static string Dependent(AbilityEffect.Dependent dependent) => (Clause(dependent.Effect), Clause(dependent.Continuation)) switch
    {
        (var first, "") => first,
        ("", var next) => dependent.OnFull ? "" : next,
        (var first, var next) => dependent.OnFull ? $"{first}, then {next}" : $"{first}; if that changes nothing, {next}",
    };

    internal static string EachPlayer(AbilityEffect.EachPlayer each) => each.DefeaterOnly
        ? $"the defeating player: {Clause(each.Effect)}"
        : $"each player{(each.InPlayerOrder ? ", in player order" : "")}: {Clause(each.Effect)}";

    internal static string ForEach(AbilityEffect.ForEach repeated) => AbilityAmountDescription.Each(repeated.Count) is { } unit
        ? $"{Clause(repeated.Effect)} for each {unit}"
        : $"{Clause(repeated.Effect)}, repeated {AbilityValuePhrase.Amount(repeated.Count)} times";

    internal static string EachTime(AbilityEffect.EachTime each) =>
        $"{Clause(each.Effect)}; for each result where {AbilityConditionPhrase.Of(each.When)}, {Clause(each.Then)}";

    // An option that does nothing is the printed choice to decline.
    internal static string Choose(AbilityEffect.Choose choose) => "choose one: " + string.Join("; or ",
        choose.Descriptions.Length == choose.Options.Length ? choose.Descriptions
            : choose.Options.Select(option => Clause(option) is { Length: > 0 } clause ? clause : "do nothing"));

    internal static string ChooseCard(AbilityEffect.ChooseCard choice) =>
        $"{(choice.FirstPlayerChooses ? "the first player chooses" : "choose")} {Candidate(choice)}"
        + $"{(choice.Name is { } name ? $" as “{name}”" : "")}: "
        + Named(Clause(choice.Effect), AbilitySelectionPhrase.Noun(choice.From));

    // "choose 2 of cards in your hand: discard it", "choose any number of allies you control:
    // exhaust it", "choose 1 of schemes". The wording is ours.
    internal static string ChooseCards(AbilityCostEffect.ChooseCards choice)
    {
        string among = AbilitySelectionPhrase.Of(choice.From);
        string chosen = choice.Count switch
        {
            AbilityCostRange.Exact exact => $"{exact.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)} of {among}",
            AbilityCostRange.UpTo upTo => $"up to {upTo.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)} of {among}",
            AbilityCostRange.Any => $"any number of {among}",
            _ => throw new InvalidOperationException("Unknown compiled cost range"),
        };
        return choice.Effect is null ? $"choose {chosen}" : $"choose {chosen}: {Clause(choice.Effect)}";
    }

    // A choice whose effect attacks or thwarts the chosen card says so of its candidates: the
    // power decides which of them it may target (rr:attack-player-ability-type.4, rr:thwart.1.1),
    // and the choice keeps only those its effect can affect (rr:target.3). The wording is ours.
    private static string Candidate(AbilityEffect.ChooseCard choice) => PowerOnChosen(choice.Effect) switch
    {
        AbilityPowerKind.Attack => AbilitySelectionPhrase.Candidate(choice.From, "that can be attacked"),
        AbilityPowerKind.Thwart => AbilitySelectionPhrase.Candidate(choice.From, "that can be thwarted"),
        _ => AbilitySelectionPhrase.Candidate(choice.From),
    };

    // The first attack or thwart of the chosen card among the steps the choice's effect resolves.
    // A choice nested inside names its own card, so it is not read.
    private static AbilityPowerKind? PowerOnChosen(AbilityEffect? effect) => effect switch
    {
        AbilityEffect.Power { Kind: AbilityPowerKind.Attack or AbilityPowerKind.Thwart, Target: AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen } } power => power.Kind,
        AbilityEffect.Sequence sequence => sequence.Effects.Select(PowerOnChosen).FirstOrDefault(kind => kind is not null),
        AbilityEffect.Dependent dependent => PowerOnChosen(dependent.Effect) ?? PowerOnChosen(dependent.Continuation),
        AbilityEffect.Conditional conditional => PowerOnChosen(conditional.Then) ?? PowerOnChosen(conditional.Else),
        _ => null,
    };

    // rr:search: the card found is named "it", as printed text names it; the areas are joined as it joins them.
    // rr:search.3: a searched deck is shuffled when the ability completes, whatever was found.
    internal static string Search(AbilityEffect.Search search) =>
        $"{Searching(search)}: {Found(search)}" + (search.For.Areas.Where(AbilityCardFilter.IsHidden).ToList() is { Count: > 0 } decks
            ? $"; either way, shuffle {Areas(decks)}" : "");

    /// <summary>What a search asks when it finds several cards: "choose an upgrade to add to your hand".</summary>
    internal static string SearchQuestion(AbilityEffect.Search search)
    {
        string found = Found(search);
        int it = found.IndexOf(" it", StringComparison.Ordinal);
        return $"choose {AbilityCardFilterPhrases.Indefinite(search.For with { Areas = [] })} to {(it < 0 ? found : found.Remove(it, 3))}";
    }

    /// <summary>A search as one instruction, the label of an offer whose whole effect it is.</summary>
    internal static string SearchCaption(AbilityEffect.Search search) =>
        $"S{Searching(search)[1..]} and {Found(search)}";

    private static string Searching(AbilityEffect.Search search) =>
        $"search {(search.Top is { } top ? $"the top {top} cards of " : "")}{Areas(search.For.Areas)}"
        + $" for {AbilityCardFilterPhrases.Indefinite(search.For with { Areas = [] })}";

    // Areas after the first drop the determiner they share with it: "your deck and discard pile".
    private static string Areas(IEnumerable<AbilitySearchArea> areas)
    {
        var named = areas.Select(AbilitySelectionPhrase.Area).ToList();
        string determiner = named[0][..(named[0].IndexOf(' ', StringComparison.Ordinal) + 1)];
        return string.Join(" and ", named.Select((area, index) =>
            index > 0 && area.StartsWith(determiner, StringComparison.Ordinal) ? area[determiner.Length..] : area));
    }

    private static string Found(AbilityEffect.Search search) =>
        Clause(search.Then).Replace(AbilitySelectionPhrase.Binding(AbilityCardBinding.Chosen), "it", StringComparison.Ordinal);

    // The chosen card is named by what the choice was among: "the chosen enemy".
    private static string Named(string clause, string? noun) => noun is null ? clause
        : clause.Replace(AbilitySelectionPhrase.Binding(AbilityCardBinding.Chosen), "the chosen " + noun, StringComparison.Ordinal);

    internal static string AfterActivation(AbilityEffect.AfterActivation after) =>
        $"after this activation, {Clause(after.Effect)}";

    // A power that deals its own damage or removes its own threat reads as the
    // power done to its target for that amount: "attack the chosen enemy for 8
    // damage". Any other power names its kind before what it does.
    internal static string Power(AbilityEffect.Power power) => power.Effect switch
    {
        AbilityEffect.AttackDamage damage when power.TargetCount is { } count =>
            Counted(power, count, AbilityValuePhrase.Quantity(damage.Amount, "damage")) + AbilityActivityGrants.Suffix(power),
        AbilityEffect.AttackDamage damage =>
            $"{Kind(power.Kind)} {AbilitySelectionPhrase.Of(damage.Cards)} for {AbilityValuePhrase.Quantity(damage.Amount, "damage")}"
            + Suffixes(damage) + AbilityActivityGrants.Suffix(power),
        AbilityEffect.RemoveThreat threat =>
            $"{Kind(power.Kind)} {AbilitySelectionPhrase.Of(threat.Schemes)} for {AbilityValuePhrase.Quantity(threat.Amount, "threat")}"
            + (threat.Maximum is { } maximum ? $" (maximum {maximum})" : "") + AbilityIgnores.Suffix(power),
        _ => $"{Kind(power.Kind)}{AbilityActivityGrants.Suffix(power)}{AbilityIgnores.Suffix(power)}: {Clause(power.Effect)}",
    };

    // A counted set of targets is named before the damage each takes; a divided
    // total is the number of shares of that damage the targets divide.
    private static string Counted(AbilityEffect.Power power, AbilityNumber count, string damage) => power switch
    {
        { Distributed: true } => $"{Kind(power.Kind)}, dividing {AbilityValuePhrase.Amount(count)} instances of {damage} among enemies",
        _ when AbilityAmountDescription.Each(count) is { } unit => $"{Kind(power.Kind)} one enemy for each {unit} for {damage} each",
        _ => $"{Kind(power.Kind)} up to {AbilityValuePhrase.Amount(count)} enemies for {damage} each",
    };

    private static string Suffixes(AbilityEffect.AttackDamage damage) =>
        damage.Distributed ? ", divided as you choose" : "";

    internal static string ThwartGroup(AbilityEffect.ThwartGroup group) => group.Selection switch
    {
        AbilityThwartSelection.All => $"thwart {AbilitySelectionPhrase.Of(group.Schemes)}",
        AbilityThwartSelection.Distributed =>
            $"thwart, dividing {group.DistributionTotal} threat removal among {AbilitySelectionPhrase.Of(group.Schemes)}",
        AbilityThwartSelection.LegalPractice =>
            $"discard cards from your hand to thwart {AbilitySelectionPhrase.Of(group.Schemes)}, 1 threat for each",
        _ => throw new InvalidOperationException($"thwart selection '{group.Selection}' has no phrase"),
    };

    internal static string Spend(AbilityEffect.Spend spend) => $"spend {Resources(spend)}";

    // A child that says nothing leaves no joining word behind.
    private static string Join(string separator, IEnumerable<AbilityEffect> effects) =>
        string.Join(separator, effects.Select(Clause).Where(clause => clause.Length > 0));

    private static string Resources(AbilityEffect.Spend pay)
    {
        var parts = pay.Resources.Distinct().Select(symbol => AbilityValuePhrase.Count(
            pay.Resources.Count(type => type == symbol), AbilityValuePhrase.Resource(symbol) + " resource")).ToList();
        if (pay.Generic > 0) parts.Add(AbilityValuePhrase.Count(pay.Generic, pay.DistinctTypes ? "resource of different types" : "resource"));
        string price = parts.Count == 0 ? "nothing" : string.Join(" and ", parts);
        return pay.PrintedOnly ? $"{price}, printed resources only" : price;
    }

    private static string Kind(AbilityPowerKind kind) => kind switch
    {
        AbilityPowerKind.Attack => "attack",
        AbilityPowerKind.Defense => "defend",
        AbilityPowerKind.Thwart => "thwart",
        _ => throw new InvalidOperationException($"power '{kind}' has no phrase"),
    };
}
