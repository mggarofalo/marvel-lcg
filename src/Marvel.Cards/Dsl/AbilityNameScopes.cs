using System.Globalization;
using static Marvel.Cards.Dsl.AbilityBookLowering;

namespace Marvel.Cards.Dsl;

/// <summary>Where a row's own names for chosen cards may be written and read.</summary>
/// <remarks>
/// <para>
/// rr:choose-game-element has a player choose a game element; nothing in the Rules Reference
/// names the element afterwards, so the form is ours. <c>"as": name</c> on a <c>chooseCard</c>
/// gives its answer a name, <c>"as": name</c> on an <c>attack</c> or a <c>thwart</c> gives that
/// power's targets one (rr:target: a chosen element "becomes the target of that function or
/// ability for the duration of that function's or ability's resolution"), and
/// <c>{"bound": name}</c> reads it.
/// </para>
/// <para>
/// The scope is the binder's own <c>effect</c> and nothing else: not its <c>from</c> or
/// <c>target</c>, not a step after it. Inside it a name is bound exactly once, so a read can
/// never meet a name that nothing has filled, and a second binder nested in the first reads both.
/// A name may not be given twice on one path. An effect that resolves at a later timing point
/// (rr:delayed-effect, rr:each-time, and one waiting for the end of an activation) starts with
/// no names: the resolution that bound them has ended by then.
/// </para>
/// <para>
/// A power aimed at a selection has several targets and no single chosen card, so its effect
/// reads its name and may not read <c>chosen</c> until a choice inside it has an answer. The
/// refusal is ours.
/// </para>
/// <para>
/// The walk reads the expanded syntax, so a name a macro body writes is held to the same rule
/// at its use site.
/// </para>
/// </remarks>
internal static class AbilityNameScopes
{
    /// <summary>A name as a row writes it: a lower-case letter, then letters and digits.</summary>
    /// <remarks>The spelling is ours; it keeps a name apart from the dotted and capitalised words of the DSL.</remarks>
    internal static string Name(AbilityValue value, AbilityLocation location) =>
        value is AbilityValue.Word { Value: { Length: > 0 } name } && char.IsAsciiLetterLower(name[0])
            && name.All(char.IsAsciiLetterOrDigit)
            ? name
            : throw location.Error("expected a name: a lower-case letter followed by letters and digits");

    /// <summary>The read of a name where it stands: of one card, or of the several a power's name holds.</summary>
    internal static AbilityCardSelection.Named Read(AbilityValue value, AbilityLocation location)
    {
        string name = Name(value, location);
        return new(name) { Several = location.SeveralNames.Contains(name) };
    }

    internal static void Validate(AbilityBook book)
    {
        var ordinals = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var ability in book.Abilities)
        {
            int ordinal = ordinals.GetValueOrDefault(ability.Card);
            ordinals[ability.Card] = ordinal + 1;
            var location = new AbilityLocation(ability.Card, ordinal, "effect");
            Visit(Syntax(ability.Effect), location, []);
            if (ability.Cost is { } cost) Visit(Syntax(cost), location with { Path = "cost" }, []);
            if (ability.When is { } when) Visit(Syntax(when), location with { Path = "when" }, []);
        }
        foreach (var (card, selection) in (book.AttachTo ?? new Dictionary<string, AbilityValue>())
                     .OrderBy(pair => pair.Key, StringComparer.Ordinal))
            Visit(selection, new(card, 0, "attachTo"), []);
    }

    private static void Visit(AbilityValue value, AbilityLocation location, HashSet<string> scope)
    {
        if (value is AbilityValue.List list)
        {
            for (int index = 0; index < list.Values.Count; index++)
                Visit(list.Values[index], location.Child(index.ToString(CultureInfo.InvariantCulture)), scope);
            return;
        }
        if (value is not AbilityValue.Map map) return;
        foreach (var (key, child) in map.Entries.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            VisitEntry(key, child, location.Child(key), scope);
    }

    // A choice and a power aimed at a selection each give a name to their own effect.
    private static void VisitEntry(string key, AbilityValue child, AbilityLocation nested, HashSet<string> scope)
    {
        if (key == "bound" && child is AbilityValue.Word read && !scope.Contains(read.Value))
            throw nested.Error($"'{read.Value}' names no choice whose effect this is");
        if (key is "chooseCard" or "attack" or "thwart" && child is AbilityValue.Map named)
            VisitChoice(named, nested, scope);
        else
            Visit(child, nested, key is "delayUntil" or "eachTime" or "afterActivation" ? [] : scope);
    }

    private static void VisitChoice(AbilityValue.Map choice, AbilityLocation location, HashSet<string> scope)
    {
        var body = scope;
        if (choice.Entry("as") is AbilityValue.Word name)
        {
            if (scope.Contains(name.Value))
                throw location.Child("as").Error($"'{name.Value}' already names an outer choice");
            body = new HashSet<string>(scope, StringComparer.Ordinal) { name.Value };
        }
        foreach (var (key, child) in choice.Entries.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            Visit(child, location.Child(key), key == "effect" ? body : scope);
    }

    /// <summary>Whether an effect reads <c>chosen</c> outside a choice or a power of its own, which give it their own answer.</summary>
    internal static bool ReadsChosen(AbilityValue value) => value switch
    {
        AbilityValue.Word word => word.Value == "chosen",
        AbilityValue.List list => list.Values.Any(ReadsChosen),
        AbilityValue.Map map => map.Entries.Any(entry =>
            entry.Key is not ("chooseCard" or "attack" or "thwart") && ReadsChosen(entry.Value)),
        _ => false,
    };
}
