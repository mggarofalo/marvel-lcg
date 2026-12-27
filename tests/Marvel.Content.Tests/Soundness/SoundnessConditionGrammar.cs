namespace Marvel.Content.Tests.Soundness;

/// <summary>The condition family: <c>exists</c> and <c>count</c> over every general selector, in each position that reads one.</summary>
/// <remarks>
/// A condition stands as the test of <c>if</c>, with one branch and with two, and a count as
/// the amount of an effect. Each is also read after a step that removes the mover from play,
/// and after one that changes the player's form, so admission must answer it on the board that
/// step leaves, not the board it was asked on, whether the two are joined by <c>seq</c>, <c>then</c> or <c>and</c>.
/// A selection of a hidden area is in the family too: the loader must refuse it in a condition
/// or an amount, which may not say what a deck holds (rr:search). Which positions and steps are
/// here is our choice; the rules decide only what each program does.
/// </remarks>
internal static class SoundnessConditionGrammar
{
    private const string Draw = "{\"draw\":{\"player\":\"you\",\"count\":1}}";
    private const string Mark = "{\"placeCounters\":{\"card\":\"you\",\"counter\":\"soundness\",\"count\":1}}";
    private const string Leave = "{\"moveCard\":{\"card\":\"this\",\"to\":\"ownerHand\"}}";
    private const string Flip = "{\"changeForm\":{\"player\":\"you\",\"to\":\"hero\"}}";

    /// <summary>Every selector, in play and outside it, under each condition and amount position.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (name, cards) in Selections())
        {
            string exists = "{\"exists\":" + cards + "}";
            string count = "{\"count\":" + cards + "}";
            string then = "{\"if\":{\"test\":" + exists + ",\"then\":" + Draw + "}}";
            string counted = "{\"placeCounters\":{\"card\":\"you\",\"counter\":\"soundness\",\"count\":" + count + "}}";
            programs.Add(new($"if(exists({name}),draw(you))", then, Depth: 1));
            programs.Add(new($"if(exists({name}),draw(you),placeCounters(you))",
                "{\"if\":{\"test\":" + exists + ",\"then\":" + Draw + ",\"else\":" + Mark + "}}", Depth: 1));
            programs.Add(new($"placeCounters(you,count({name}))", counted, Depth: 1));
            programs.Add(new($"seq(moveCard(this,ownerHand);if(exists({name}),draw(you)))",
                "{\"seq\":[" + Leave + "," + then + "]}", Depth: 2));
            programs.Add(new($"seq(moveCard(this,ownerHand);placeCounters(you,count({name})))",
                "{\"seq\":[" + Leave + "," + counted + "]}", Depth: 2));
            programs.Add(new($"then(moveCard(this,ownerHand);if(exists({name}),draw(you)))",
                "{\"then\":{\"effect\":" + Leave + ",\"then\":" + then + "}}", Depth: 2));
            programs.Add(new($"and(moveCard(this,ownerHand);if(exists({name}),draw(you)))",
                "{\"and\":[" + Leave + "," + then + "]}", Depth: 2));
            programs.Add(new($"seq(changeForm(you,hero);if(exists({name}),draw(you)))",
                "{\"seq\":[" + Flip + "," + then + "]}", Depth: 2));
        }
        return programs;
    }

    private static IEnumerable<(string Name, string Cards)> Selections() =>
        SoundnessGrammar.Filters.Select(filter => (Name: "[" + filter.Name + "]", Cards: "{\"select\":" + filter.Json + "}"))
            .Concat(SoundnessGrammar.OutOfPlayFilters.Select(filter => (Name: "{" + filter.Name + "}", Cards: "{\"select\":" + filter.Json + "}")));
}
