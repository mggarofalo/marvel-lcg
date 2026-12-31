namespace Marvel.Content.Tests.Soundness;

/// <summary>The cost position: programs whose effect stands after a cost's arrow.</summary>
/// <remarks>
/// Each cost is paid without an answer from its player: exhausting or discarding the mover,
/// exhausting or damaging your identity, healing it, threat on the main scheme and the top card
/// of your deck. After each stands every test of <see cref="SoundnessConditions"/>, plain and
/// negated, as an <c>if</c> with one branch, and a repeat whose count is zero on some scene, so
/// on every scene some program's effect is known to do nothing unless its payment changes what
/// the test reads. Admission is asked before the cost is paid (rr:initiating-abilities.step.2
/// precedes step 5), so each program must be offered only where its effect then changes
/// something. A step that always applies stands after each cost too. Which costs are drawn is
/// our choice.
/// </remarks>
internal static class SoundnessCosts
{
    private const string Body = "{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":1}}";

    private const string Other = "{\"placeCounters\":{\"card\":\"you\",\"counter\":\"soundness\",\"count\":1}}";

    internal static readonly (string Name, string Json)[] Costs =
    [
        ("exhaust(this)", "{\"exhaust\":\"this\"}"),
        ("exhaust(you)", "{\"exhaust\":\"you\"}"),
        ("heal(you)", "{\"heal\":{\"card\":\"you\",\"amount\":1}}"),
        ("discard(this)", "{\"discard\":\"this\"}"),
        ("takeDamage(you)", "{\"takeDamage\":{\"cards\":\"you\",\"amount\":1}}"),
        ("placeThreat(theMainScheme)", "{\"placeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}}"),
        ("discardTop(yourDeck)", "{\"discardTop\":{\"from\":\"yourDeck\",\"count\":1}}"),
        ("and(exhaust(this),exhaust(you))", "{\"and\":[{\"exhaust\":\"this\"},{\"exhaust\":\"you\"}]}"),
    ];

    /// <summary>Each cost before a step that always applies, each conditional with one branch, one with two, and a repeat of none.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (cost, payment) in Costs)
        {
            programs.Add(new($"{cost}->dealDamage(villain)", Body, Depth: 1, payment));
            foreach (var (name, test) in SoundnessConditions.Tests)
            {
                programs.Add(new($"{cost}->if({name},dealDamage)", If(test), Depth: 1, payment));
                programs.Add(new($"{cost}->if(not({name}),dealDamage)", If("{\"not\":" + test + "}"), Depth: 1, payment));
            }
            programs.Add(new($"{cost}->if(exists[ally],dealDamage,placeCounters)",
                "{\"if\":{\"test\":{\"exists\":{\"select\":{\"kind\":\"ally\"}}},\"then\":" + Body + ",\"else\":" + Other + "}}", Depth: 2, payment));
            programs.Add(new($"{cost}->forEach(0,dealDamage)", "{\"forEach\":{\"count\":0,\"effect\":" + Body + "}}", Depth: 1, payment));
        }
        return programs;
    }

    private static string If(string test) => "{\"if\":{\"test\":" + test + ",\"then\":" + Body + "}}";
}
