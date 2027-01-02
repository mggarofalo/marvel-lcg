namespace Marvel.Content.Tests.Soundness;

/// <summary>The removal family: a counter removal counted by an amount, and the number removed read after it.</summary>
/// <remarks>
/// No scene puts a counter on the mover, so each program first places two. A removal then asks
/// for fewer than the card holds, for exactly that many, for more, for every one
/// (<c>countersOn</c> of the same card and counter) and for an amount that comes to nothing; the
/// number removed stands after it as the count of a placement and under <c>atLeast</c>, plain and
/// negated, joined by <c>seq</c> and <c>and</c>. A "then" inside a sequence is traced from the
/// board before the sequence's earlier steps, which the allowlist records against one program
/// here; <c>RemovedCounterTallyTests</c> holds "then" after a removal on a card that starts with
/// its counters. Before the arrow the mover holds no counter, so a counter cost can never
/// be paid and no such program may be offered, whether its count is written, "each" or chosen by
/// the payer; <c>ChosenCounterCostTests</c> holds a chosen number on a card that has counters.
/// Which counts are drawn is our choice.
/// </remarks>
internal static class SoundnessRemovals
{
    private const string Charge = "{\"placeCounters\":{\"card\":\"this\",\"counter\":\"soundness\",\"count\":2}}";
    private const string Draw = "{\"draw\":{\"player\":\"you\",\"count\":1}}";
    private const string Removed = "{\"measure\":{\"of\":\"removed\"}}";
    private const string Held = "{\"countersOn\":{\"card\":\"this\",\"counter\":\"soundness\"}}";

    internal const string ThenAfterPlacement = "seq(placeCounters(this,2);then(removeCounters(this,1);draw(you)))";

    internal static readonly (string Name, string Json)[] Counts =
    [
        ("1", "1"),
        ("2", "2"),
        ("3", "3"),
        ("each", Held),
        ("add(1,-1)", "{\"add\":[1,-1]}"),
    ];

    /// <summary>The counts a payer chooses, which stand only before the arrow (rr:cost.9).</summary>
    internal static readonly (string Name, string Json)[] Chosen =
    [
        ("upTo(2)", "{\"upTo\":2}"),
        ("anyNumber", "\"anyNumber\""),
    ];

    /// <summary>Each count in a removal after a placement, then the number removed read three ways under each join; and each payable shape before the arrow.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (count, json) in Counts)
        {
            string removal = Remove(json);
            programs.Add(new($"seq(placeCounters(this,2);removeCounters(this,{count}))", Seq(Charge, removal), Depth: 2));
            foreach (string join in new[] { "seq", "and" })
            {
                programs.Add(new($"seq(placeCounters(this,2);{join}(removeCounters(this,{count});placeCounters(you,removed)))",
                    Seq(Charge, Join(join, removal, Placed(Removed))), Depth: 2));
                programs.Add(new($"seq(placeCounters(this,2);{join}(removeCounters(this,{count});if(atLeast(removed,1),draw(you))))",
                    Seq(Charge, Join(join, removal, If(AtLeast(Removed), Draw))), Depth: 2));
                programs.Add(new($"seq(placeCounters(this,2);{join}(removeCounters(this,{count});if(not(atLeast(removed,1)),draw(you))))",
                    Seq(Charge, Join(join, removal, If("{\"not\":" + AtLeast(Removed) + "}", Draw))), Depth: 2));
            }
        }
        // One "then" after the removal, with nothing of this family in what follows it: the cell the
        // allowlist holds for a "then" traced from the board before the placement.
        programs.Add(new(ThenAfterPlacement, Seq(Charge, Join("then", Remove("1"), Draw)), Depth: 2));
        foreach (var (count, json) in Counts.Where(count => count.Name is "1" or "each").Concat(Chosen))
        {
            programs.Add(new($"removeCounters(this,{count})->draw(you)", Draw, Depth: 2, Remove(json)));
            programs.Add(new($"removeCounters(this,{count})->placeCounters(you,removed)", Placed(Removed), Depth: 2, Remove(json)));
        }
        return programs;
    }

    private static string Remove(string count) => "{\"removeCounters\":{\"card\":\"this\",\"counter\":\"soundness\",\"count\":" + count + "}}";

    private static string Placed(string count) => "{\"placeCounters\":{\"card\":\"you\",\"counter\":\"mark\",\"count\":" + count + "}}";

    private static string AtLeast(string value) => "{\"atLeast\":{\"value\":" + value + ",\"count\":1}}";

    private static string If(string test, string then) => "{\"if\":{\"test\":" + test + ",\"then\":" + then + "}}";

    private static string Seq(string first, string second) => "{\"seq\":[" + first + "," + second + "]}";

    private static string Join(string join, string first, string second) => join == "then"
        ? "{\"then\":{\"effect\":" + first + ",\"then\":" + second + "}}"
        : "{\"" + join + "\":[" + first + "," + second + "]}";
}
