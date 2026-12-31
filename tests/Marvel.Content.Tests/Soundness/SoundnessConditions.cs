namespace Marvel.Content.Tests.Soundness;

/// <summary>Programs whose effect is a conditional, over every condition form an Action can test.</summary>
/// <remarks>
/// Each test stands alone, negated, and with an <c>else</c>, so on every scene one of the first
/// two is false and has no other branch. The body deals damage to the villain, which always
/// changes the state, so a program that is offered and changes nothing was offered while its
/// test was false. Which tests are drawn is our choice: <c>exists</c> over every general selector
/// and every selection outside play, and each other form that reads the board or the game, none
/// that reads a triggering occurrence an Action does not have. A selection of a hidden area is
/// among them: the loader must refuse it in a condition (rr:search).
/// </remarks>
internal static class SoundnessConditions
{
    private const string Body = "{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":1}}";

    private const string Other = "{\"placeCounters\":{\"card\":\"this\",\"counter\":\"soundness\",\"count\":1}}";

    /// <summary>Every test: <c>exists</c> over each selection of <see cref="SoundnessConditionGrammar.Selections"/>, then each other form.</summary>
    internal static readonly (string Name, string Json)[] Tests =
    [
        .. SoundnessConditionGrammar.Selections().Select(selection =>
            (Name: "exists" + selection.Name, Json: "{\"exists\":" + selection.Cards + "}")),
        ("atLeast(count[minion],1)", "{\"atLeast\":{\"value\":{\"count\":{\"select\":{\"kind\":\"minion\"}}},\"count\":1}}"),
        ("atLeast(damageOn(you),1)", "{\"atLeast\":{\"value\":{\"measure\":{\"of\": \"you\", \"total\": \"damage\"}},\"count\":1}}"),
        ("inForm(hero)", "{\"inForm\":{\"player\":\"you\",\"form\":\"hero\"}}"),
        ("existsTitled(Black Cat)", "{\"exists\":{\"select\":{\"title\":\"Black Cat\"}}}"),
        ("existsTitled(Vulture)", "{\"exists\":{\"select\":{\"title\":\"Vulture\"}}}"),
        ("namedInPlay(Vulture)", "{\"namedInPlay\":\"Vulture\"}"),
        ("hasStatus(you,tough)", "{\"hasStatus\":{\"card\":\"you\",\"status\":\"tough\"}}"),
        ("hasTrait(you,AERIAL)", "{\"hasTrait\":{\"card\":\"you\",\"trait\":\"AERIAL\"}}"),
        ("cardSet(you,hawkeye)", "{\"cardSet\":{\"card\":\"you\",\"set\":\"hawkeye\"}}"),
        ("cardClass(this,Justice)", "{\"cardClass\":{\"card\":\"this\",\"class\":\"Justice\"}}"),
        ("isTitle(this,Black Cat)", "{\"isTitle\":{\"card\":\"this\",\"title\":\"Black Cat\"}}"),
        ("isKind(this,minion)", "{\"isKind\":{\"card\":\"this\",\"kind\":\"minion\"}}"),
        ("isInPlay(this)", "{\"isInPlay\":\"this\"}"),
        ("markedThisRound(soundness)", "{\"markedThisRound\":\"soundness\"}"),
        ("isFirstPlayer", "{\"isFirstPlayer\":\"you\"}"),
        ("inExpertMode", "{\"inExpertMode\":\"expert\"}"),
        ("and(exists[ally],exists[minion])",
            "{\"and\":[{\"exists\":{\"select\":{\"kind\":\"ally\"}}},{\"exists\":{\"select\":{\"kind\":\"minion\"}}}]}"),
        ("or(exists[ally],exists[minion])",
            "{\"or\":[{\"exists\":{\"select\":{\"kind\":\"ally\"}}},{\"exists\":{\"select\":{\"kind\":\"minion\"}}}]}"),
    ];

    /// <summary>Each test and its negation with one branch, each with two, and each beside a step that always applies.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (name, test) in Tests)
        {
            string negated = "{\"not\":" + test + "}";
            programs.Add(new($"if({name},dealDamage)", If(test, Body, null), Depth: 1));
            programs.Add(new($"if(not({name}),dealDamage)", If(negated, Body, null), Depth: 1));
            programs.Add(new($"if({name},dealDamage,placeCounters)", If(test, Body, Other), Depth: 2));
            // rr:target.3.4: one effect that can apply is enough, whichever way the test falls.
            programs.Add(new($"seq(if({name},dealDamage);placeCounters)",
                "{\"seq\":[" + If(test, Body, null) + "," + Other + "]}", Depth: 2));
            programs.Add(new($"seq(if(not({name}),dealDamage);placeCounters)",
                "{\"seq\":[" + If(negated, Body, null) + "," + Other + "]}", Depth: 2));
        }
        return programs;
    }

    private static string If(string test, string then, string? otherwise) =>
        "{\"if\":{\"test\":" + test + ",\"then\":" + then + (otherwise is null ? "" : ",\"else\":" + otherwise) + "}}";
}
