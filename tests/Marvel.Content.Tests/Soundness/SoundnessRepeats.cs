namespace Marvel.Content.Tests.Soundness;

/// <summary>Programs whose effect is repeated a counted number of times, over counts that are zero on some scene.</summary>
/// <remarks>
/// The body draws a card or deals damage to the villain, which always changes the state, so a
/// program that is offered and changes nothing was offered while its count was zero. Each
/// repeat stands alone and beside a step that always applies. Which counts are drawn is our
/// choice: a written zero, a written one, and amounts read from the board that are zero on at
/// least one scene and more on another.
/// </remarks>
internal static class SoundnessRepeats
{
    private const string Other = "{\"placeCounters\":{\"card\":\"this\",\"counter\":\"soundness\",\"count\":1}}";

    private static readonly (string Name, string Json)[] Counts =
    [
        ("0", "0"),
        ("1", "1"),
        ("add(1,-1)", "{\"add\":[1,-1]}"),
        ("countersOn(this)", "{\"countersOn\":{\"card\":\"this\",\"counter\":\"soundness\"}}"),
        ("damageOn(you)", "{\"measure\":{\"of\": \"you\", \"total\": \"damage\"}}"),
        ("count[minion]", "{\"count\":{\"select\":{\"kind\":\"minion\"}}}"),
        ("count[ally]", "{\"count\":{\"select\":{\"kind\":\"ally\"}}}"),
        ("count{handAlly}", "{\"count\":{\"select\":{\"in\":\"yourHand\",\"kind\":\"ally\"}}}"),
    ];

    private static readonly (string Name, string Json)[] Bodies =
    [
        ("draw(you)", "{\"draw\":{\"player\":\"you\",\"count\":1}}"),
        ("dealDamage(villain)", "{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":1}}"),
    ];

    /// <summary>Each count over each body, alone, then after and before a step that always applies.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (count, number) in Counts)
        {
            foreach (var (body, effect) in Bodies)
            {
                string repeat = "{\"forEach\":{\"count\":" + number + ",\"effect\":" + effect + "}}";
                programs.Add(new($"forEach({count},{body})", repeat, Depth: 1));
                // rr:target.3.4: one effect that can apply is enough, whatever the count.
                programs.Add(new($"seq(forEach({count},{body});placeCounters(this))",
                    "{\"seq\":[" + repeat + "," + Other + "]}", Depth: 2));
                programs.Add(new($"and(placeCounters(this);forEach({count},{body}))",
                    "{\"and\":[" + Other + "," + repeat + "]}", Depth: 2));
            }
        }
        return programs;
    }
}
