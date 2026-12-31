namespace Marvel.Content.Tests.Soundness;

/// <summary>The amount family: the counters on a card, a measure of cards, arithmetic, the per-player value and comparison.</summary>
/// <remarks>
/// <c>countersOn</c> reads each holder: a bound card, a general selector that selects none, one
/// or several cards, and selections outside play, which the loader must refuse where they name a
/// deck. Each amount stands as the count of an effect and under <c>atLeast</c> as the test of
/// <c>if</c>, plain and under <c>not</c>. <c>add</c> and <c>perPlayer</c> are written with no
/// operand, a negative one and a sum below zero; <c>mul</c>, <c>min</c> and <c>floorDiv</c> with
/// no operand, a negative one, a product beyond the engine's range, two read amounts and a
/// divisor of zero. <see cref="SoundnessMeasureGrammar"/> adds a statistic measured over the same kinds
/// of holder. Each comparison is also read after a step that
/// places the counter it counts, joined by <c>seq</c> or <c>and</c>, or that takes its holder out
/// of play, joined by <c>then</c> as well, so admission must answer it on the board that step
/// leaves. A conditional alone is written with one branch and with two, so one whose test is
/// false and that has no <c>else</c> must not be offered. Which holders and steps are here is
/// our choice; the rules decide only what each program does.
/// </remarks>
internal static class SoundnessAmountGrammar
{
    private const string Draw = "{\"draw\":{\"player\":\"you\",\"count\":1}}";
    private const string Mark = "{\"placeCounters\":{\"card\":\"you\",\"counter\":\"mark\",\"count\":1}}";
    private const string Leave = "{\"moveCard\":{\"card\":\"this\",\"to\":\"ownerHand\"}}";
    private const string Charge = "{\"placeCounters\":{\"card\":\"this\",\"counter\":\"soundness\",\"count\":1}}";

    // A bound card, the general selector over none, one and several cards, and areas outside play.
    private static readonly (string Name, string Json)[] Holders =
    [
        ("this", "\"this\""),
        ("you", "\"you\""),
        ("[titled]", "{\"select\":{\"title\":\"Black Cat\"}}"),
        ("[absent]", "{\"select\":{\"title\":\"Nobody\"}}"),
        ("[every]", "{\"select\":{}}"),
        ("[identity]", "{\"select\":{\"kind\":[\"hero\",\"alterEgo\"]}}"),
        ("{discardPile}", "{\"select\":{\"in\":\"yourDiscardPile\"}}"),
        ("{deckAlly}", "{\"select\":{\"in\":\"yourDeck\",\"kind\":\"ally\"}}"),
        ("{encounterMinion}", "{\"select\":{\"in\":\"encounterDeck\",\"kind\":\"minion\"}}"),
    ];

    // Arithmetic and the per-player value with no card to read: every board gives the same answer.
    private static readonly (string Name, string Json)[] Closed =
    [
        ("add()", "{\"add\":[]}"),
        ("add(1,1)", "{\"add\":[1,1]}"),
        ("add(1,-1)", "{\"add\":[1,-1]}"),
        ("add(1,-3)", "{\"add\":[1,-3]}"),
        ("add(add(1,1),perPlayer(1))", "{\"add\":[{\"add\":[1,1]},{\"perPlayer\":1}]}"),
        ("perPlayer(0)", "{\"perPlayer\":0}"),
        ("perPlayer(1)", "{\"perPlayer\":1}"),
        ("perPlayer(-1)", "{\"perPlayer\":-1}"),
        ("add(9223372036854775807,1)", "{\"add\":[9223372036854775807,1]}"),
        ("add(count([every]),-1)", "{\"add\":[{\"count\":{\"select\":{}}},-1]}"),
        ("mul()", "{\"mul\":[]}"),
        ("mul(2,3)", "{\"mul\":[2,3]}"),
        ("mul(-1,count([every]))", "{\"mul\":[-1,{\"count\":{\"select\":{}}}]}"),
        ("mul(9223372036854775807,2)", "{\"mul\":[9223372036854775807,2]}"),
        ("mul(count([every]),count([every]))", "{\"mul\":[{\"count\":{\"select\":{}}},{\"count\":{\"select\":{}}}]}"),
        ("min()", "{\"min\":[]}"),
        ("min(2,count([every]))", "{\"min\":[2,{\"count\":{\"select\":{}}}]}"),
        ("min(0,perPlayer(1))", "{\"min\":[0,{\"perPlayer\":1}]}"),
        ("floorDiv(count([every]),2)", "{\"floorDiv\":{\"value\":{\"count\":{\"select\":{}}},\"divisor\":2}}"),
        ("floorDiv(add(1,-4),2)", "{\"floorDiv\":{\"value\":{\"add\":[1,-4]},\"divisor\":2}}"),
        ("floorDiv(3,0)", "{\"floorDiv\":{\"value\":3,\"divisor\":0}}"),
    ];

    /// <summary>Every amount in an amount position and under a comparison, alone and after a step.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (name, json) in Amounts())
        {
            programs.Add(new($"placeCounters(you,{name})", Placed(json), Depth: 1));
            programs.Add(new($"if(atLeast({name},1),draw(you))", If(AtLeast(json, "1"), Draw), Depth: 1));
            programs.Add(new($"if(not(atLeast({name},1)),draw(you))", If(Not(AtLeast(json, "1")), Draw), Depth: 1));
            programs.Add(new($"if(not(atLeast({name},1)),draw(you),placeCounters(you))",
                "{\"if\":{\"test\":" + Not(AtLeast(json, "1")) + ",\"then\":" + Draw + ",\"else\":" + Mark + "}}", Depth: 1));
            programs.Add(new($"if(atLeast({name},1),draw(you),placeCounters(you))",
                "{\"if\":{\"test\":" + AtLeast(json, "1") + ",\"then\":" + Draw + ",\"else\":" + Mark + "}}", Depth: 1));
        }
        string onThis = Counters("\"this\"");
        string charged = If(AtLeast(onThis, "1"), Draw);
        string uncharged = If(Not(AtLeast(onThis, "1")), Draw);
        foreach (string join in new[] { "seq", "and", "then" })
        {
            programs.Add(new($"{join}(placeCounters(this);if(atLeast(countersOn(this),1),draw(you)))", Join(join, Charge, charged), Depth: 2));
            programs.Add(new($"{join}(placeCounters(this);if(not(atLeast(countersOn(this),1)),draw(you)))", Join(join, Charge, uncharged), Depth: 2));
            programs.Add(new($"{join}(placeCounters(this);placeCounters(you,countersOn(this)))", Join(join, Charge, Placed(onThis)), Depth: 2));
        }
        foreach (string join in new[] { "seq", "then", "and" })
        {
            programs.Add(new($"{join}(moveCard(this,ownerHand);placeCounters(you,add(countersOn(this),1)))",
                Join(join, Leave, Placed("{\"add\":[" + onThis + ",1]}")), Depth: 2));
            programs.Add(new($"{join}(moveCard(this,ownerHand);if(not(exists([titled])),draw(you)))",
                Join(join, Leave, If(Not("{\"exists\":{\"select\":{\"title\":\"Black Cat\"}}}"), Draw)), Depth: 2));
        }
        // An amount compared with another amount, each read from the board.
        programs.Add(new("if(atLeast(countersOn(this),add(countersOn(you),1)),draw(you),placeCounters(you))",
            "{\"if\":{\"test\":" + AtLeast(onThis, "{\"add\":[" + Counters("\"you\"") + ",1]}")
            + ",\"then\":" + Draw + ",\"else\":" + Mark + "}}", Depth: 1));
        programs.Add(new("placeCounters(you,if(atLeast(countersOn(this),1),4,2))",
            Placed("{\"if\":{\"test\":" + AtLeast(onThis, "1") + ",\"then\":4,\"else\":2}}"), Depth: 1));
        return programs;
    }

    private static IEnumerable<(string Name, string Json)> Amounts() =>
        Holders.Select(holder => (Name: $"countersOn({holder.Name})", Json: Counters(holder.Json)))
            .Concat(Holders.Take(3).Select(holder => (Name: $"add(countersOn({holder.Name}),perPlayer(1))",
                Json: "{\"add\":[" + Counters(holder.Json) + ",{\"perPlayer\":1}]}")))
            .Concat(Closed).Concat(SoundnessMeasureGrammar.Amounts());

    private static string Counters(string card) => "{\"countersOn\":{\"card\":" + card + ",\"counter\":\"soundness\"}}";

    private static string Placed(string count) => "{\"placeCounters\":{\"card\":\"you\",\"counter\":\"mark\",\"count\":" + count + "}}";

    private static string AtLeast(string value, string count) => "{\"atLeast\":{\"value\":" + value + ",\"count\":" + count + "}}";

    private static string Not(string condition) => "{\"not\":" + condition + "}";

    private static string If(string test, string then) => "{\"if\":{\"test\":" + test + ",\"then\":" + then + "}}";

    private static string Join(string join, string first, string second) => join == "then"
        ? "{\"then\":{\"effect\":" + first + ",\"then\":" + second + "}}"
        : "{\"" + join + "\":[" + first + "," + second + "]}";
}
