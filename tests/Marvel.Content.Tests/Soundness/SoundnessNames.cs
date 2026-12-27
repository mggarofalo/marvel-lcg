namespace Marvel.Content.Tests.Soundness;

/// <summary>Programs whose choices name their answers with <c>as</c> and read them with <c>bound</c>.</summary>
/// <remarks>
/// Each program marks the card a name names with a counter of that name, so a board says
/// which card every name named: <see cref="NamedChoiceTests"/> compares it with the answers the
/// player gave. Two choices are nested and read in both orders, with the inner one named and
/// unnamed; a disturber takes the first card out of play before it is read; a repeat binds one
/// name once per round; and a name stands in each position a reference takes: a card, the
/// cards of an effect, <c>except</c> and a union. Which programs is our choice.
/// </remarks>
internal static class SoundnessNames
{
    /// <summary>The counter a program places on the card a name names.</summary>
    internal static string Mark(string name) =>
        "{\"placeCounters\":{\"card\":{\"bound\":\"" + name + "\"},\"counter\":\"" + name + "\",\"count\":1}}";

    private const string MarkChosen = "{\"placeCounters\":{\"card\":\"chosen\",\"counter\":\"second\",\"count\":1}}";
    private const string Anything = "{\"select\":{}}";
    private const string AnotherThanFirst = "{\"select\":{\"except\":{\"bound\":\"first\"}}}";

    // Damage is dealt to characters (rr:damage); a choice among every card would name one that takes none.
    private const string Characters = "{\"select\":{\"kind\":[\"hero\",\"alterEgo\",\"ally\",\"villain\",\"minion\"]}}";
    private const string OtherCharacters =
        "{\"select\":{\"kind\":[\"hero\",\"alterEgo\",\"ally\",\"villain\",\"minion\"],\"except\":{\"bound\":\"first\"}}}";

    internal static IReadOnlyList<SoundnessProgram> Programs() =>
    [
        new("names(one)", Choose(Anything, "first", Mark("first")), Depth: 1),
        new("names(first;second)", Two(Seq(Mark("first"), Mark("second"))), Depth: 2),
        new("names(second;first)", Two(Seq(Mark("second"), Mark("first"))), Depth: 2),
        new("names(first;chosen)", Choose(Anything, "first",
            Choose(AnotherThanFirst, null, Seq(MarkChosen, Mark("first")))), Depth: 2),
        new("names(and(first,second))", Two("{\"and\":[" + Mark("first") + "," + Mark("second") + "]}"), Depth: 2),
        new("names(exhaust(first);second)", Two(Seq("{\"exhaust\":{\"bound\":\"first\"}}", Mark("second"))), Depth: 2),
        new("names(dealDamage(union(first,second)))", Choose(Characters, "first", Choose(OtherCharacters, "second",
            "{\"dealDamage\":{\"cards\":{\"union\":[{\"bound\":\"first\"},{\"bound\":\"second\"}]},\"amount\":1}}")), Depth: 2),
        new("names(discard(first);second;first)", Choose("{\"select\":{\"kind\":\"ally\"}}", "first",
            Seq("{\"discard\":{\"bound\":\"first\"}}",
                Choose(Anything, "second", Seq(Mark("second"), Mark("first"))))), Depth: 2),
        new("names(forEach(first))", "{\"forEach\":{\"count\":2,\"effect\":" + Choose(Anything, "first", Mark("first")) + "}}", Depth: 2),
    ];

    private static string Two(string effect) =>
        Choose(Anything, "first", Choose(AnotherThanFirst, "second", effect));

    private static string Seq(string first, string second) => "{\"seq\":[" + first + "," + second + "]}";

    private static string Choose(string from, string? name, string effect) =>
        "{\"chooseCard\":{\"from\":" + from + (name is null ? "" : ",\"as\":\"" + name + "\"") + ",\"effect\":" + effect + "}}";
}
