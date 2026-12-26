using Marvel.Core.Random;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Well-sorted programs over the card-moving, token and selector families, in a fixed order.</summary>
/// <remarks>
/// A leaf fills each argument of one operation with a value of that argument's sort: a
/// card source, a destination, a card or a scheme. A program of depth 2 joins two leaves
/// with <c>seq</c>, <c>and</c>, <c>then</c> or <c>otherwise</c>. Which values each sort
/// offers, and how many programs of depth 2 are drawn, are our choices; the rules decide
/// only what each program does. A value may be of the right sort and the wrong kind, a
/// scheme operation on an ally for instance; the loader or admission is then expected to
/// refuse it, so those values stay in.
/// <para>
/// The selector family puts each general selector of <see cref="Filters"/> in every card
/// position the selector words read: the candidates of <c>chooseCard</c>, whose answer
/// <c>chosen</c> then names, and the cards of <c>exhaust</c> and <c>dealDamage</c>. Two
/// nested choices, the second leaving out the first's answer, name two distinct cards.
/// </para>
/// </remarks>
internal static class SoundnessGrammar
{
    /// <summary>The seed of the stream that draws the programs of depth 2.</summary>
    internal const uint Seed = 974;

    /// <summary>How many programs of depth 2 the stream draws.</summary>
    internal const int Composites = 160;

    private static readonly (string Name, string Json)[] Sources =
    [
        ("this", "\"this\""),
        ("deckTop", "{\"topOf\":\"yourDeck\"}"),
        ("encounterTop", "{\"topOf\":\"encounterDeck\"}"),
        ("randomHand", "{\"atRandom\":{\"player\":\"you\",\"count\":1}}"),
    ];

    private static readonly (string Name, string Json)[] Destinations =
    [
        ("removed", "\"to\":\"removedFromGame\""),
        ("yourHand", "\"to\":\"yourHand\""),
        ("ownerHand", "\"to\":\"ownerHand\""),
        ("ownerDiscard", "\"to\":\"ownerDiscardPile\""),
        ("deckTop", "\"to\":\"yourDeck\",\"position\":\"top\""),
        ("deckBottom", "\"to\":\"yourDeck\",\"position\":\"bottom\""),
        ("deckShuffled", "\"to\":\"yourDeck\",\"position\":\"shuffled\""),
        ("encounterShuffled", "\"to\":\"encounterDeck\",\"position\":\"shuffled\""),
        ("beneathYou", "\"to\":{\"beneath\":\"you\"}"),
        ("attachedToYou", "\"to\":{\"attachedTo\":\"you\"}"),
    ];

    // Cards that hold tokens: the mover, your identity, the villain and the main scheme.
    private static readonly (string Name, string Json)[] Holders =
    [
        ("this", "\"this\""),
        ("you", "\"you\""),
        ("villain", "{\"query\":\"villain\"}"),
        ("mainScheme", "{\"query\":\"mainScheme\"}"),
    ];

    private static readonly string[] Combinators = ["seq", "and", "then", "otherwise"];

    // Each criterion of select alone, some together, and two the loader must refuse.
    private static readonly (string Name, string Json)[] Filters =
    [
        ("every", "{}"),
        ("ally", "{\"kind\":\"ally\"}"),
        ("yourAlly", "{\"kind\":\"ally\",\"controller\":\"you\"}"),
        ("otherAlly", "{\"kind\":\"ally\",\"except\":\"this\"}"),
        ("minion", "{\"kind\":\"minion\"}"),
        ("nonEliteMinion", "{\"kind\":\"minion\",\"notTrait\":\"ELITE\"}"),
        ("yourUpgradeOrSupport", "{\"kind\":[\"upgrade\",\"support\"],\"controller\":\"you\"}"),
        ("identity", "{\"kind\":[\"hero\",\"alterEgo\"]}"),
        ("hero", "{\"kind\":\"hero\"}"),
        ("owned", "{\"owner\":\"you\"}"),
        ("titled", "{\"title\":\"Black Cat\"}"),
        ("traited", "{\"trait\":\"HERO_FOR_HIRE\"}"),
        ("villain", "{\"kind\":\"villain\"}"),
        ("enemy", "{\"kind\":[\"villain\",\"minion\"]}"),
        ("scheme", "{\"kind\":[\"mainScheme\",\"sideScheme\"]}"),
        ("engagedMinion", "{\"kind\":\"minion\",\"engagedWith\":\"you\"}"),
        ("event", "{\"kind\":\"event\"}"),
    ];

    // Each area outside play, hidden and open, alone and together, and two the loader must refuse.
    private static readonly (string Name, string Json)[] OutOfPlayFilters =
    [
        ("deckAlly", "{\"in\":\"yourDeck\",\"kind\":\"ally\"}"),
        ("deckOrDiscardUpgrade", "{\"in\":[\"yourDeck\",\"yourDiscardPile\"],\"kind\":\"upgrade\"}"),
        ("discardPile", "{\"in\":\"yourDiscardPile\"}"),
        ("handAlly", "{\"in\":\"yourHand\",\"kind\":\"ally\"}"),
        ("encounterMinion", "{\"in\":\"encounterDeck\",\"kind\":\"minion\"}"),
        ("encounterDiscard", "{\"in\":\"encounterDiscardPile\"}"),
        ("setAside", "{\"in\":\"scenarioSetAside\"}"),
        ("controlledInHand", "{\"in\":\"yourHand\",\"controller\":\"you\"}"),
        ("heroInDeck", "{\"in\":\"yourDeck\",\"kind\":\"hero\"}"),
    ];

    /// <summary>Every leaf, then the drawn programs of depth 2, then the selector family, then the out-of-play family.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs() => [.. MovingAndTokenPrograms(), .. Selectors(), .. OutOfPlay()];

    /// <summary>Every selection outside play in every position that takes cards, and in those that read an open area.</summary>
    /// <remarks>
    /// <c>moveCard</c> of each card selected goes to every destination, and <c>moveCard</c> of one card
    /// and <c>reveal</c> take one. Only such a take reads a hidden area, so <c>exhaust</c> and
    /// <c>chooseCard</c> over a deck are refused when the book loads. Over open areas they load:
    /// <c>chooseCard</c> asks among the cards of a discard pile, the set-aside area or your hand,
    /// and moves its answer. <c>discard</c> takes no card outside play.
    /// </remarks>
    internal static IReadOnlyList<SoundnessProgram> OutOfPlay()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (filterName, filter) in OutOfPlayFilters)
        {
            string name = "{" + filterName + "}";
            string cards = "{\"select\":" + filter + "}";
            foreach (var (destination, to) in Destinations)
                programs.Add(Leaf($"moveCard({name},{destination})", "{\"moveCard\":{\"cards\":" + cards + "," + to + "}}"));
            programs.Add(Leaf($"moveCardOne({name},removed)", "{\"moveCard\":{\"card\":" + cards + ",\"to\":\"removedFromGame\"}}"));
            programs.Add(Leaf($"reveal({name})", "{\"reveal\":" + cards + "}"));
            programs.Add(Leaf($"discard({name})", "{\"discard\":" + cards + "}"));
            programs.Add(Leaf($"exhaust({name})", "{\"exhaust\":" + cards + "}"));
            programs.Add(Leaf($"chooseCard({name},exhaust)",
                "{\"chooseCard\":{\"from\":" + cards + ",\"effect\":{\"exhaust\":\"chosen\"}}}"));
            programs.Add(Leaf($"chooseCard({name},moveCard(yourHand))",
                "{\"chooseCard\":{\"from\":" + cards + ",\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"yourHand\"}}}}"));
            programs.Add(Leaf($"chooseCard({name},moveCard(removed))",
                "{\"chooseCard\":{\"from\":" + cards + ",\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"removedFromGame\"}}}}"));
        }
        return programs;
    }

    /// <summary>Every general selector in every card position, then two nested choices over each.</summary>
    internal static IReadOnlyList<SoundnessProgram> Selectors()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (filterName, filter) in Filters)
        {
            string name = "[" + filterName + "]";
            string cards = "{\"select\":" + filter + "}";
            programs.Add(Leaf($"chooseCard({name},exhaust)",
                "{\"chooseCard\":{\"from\":" + cards + ",\"effect\":{\"exhaust\":\"chosen\"}}}"));
            programs.Add(Leaf($"chooseCard({name},dealDamage)",
                "{\"chooseCard\":{\"from\":" + cards + ",\"effect\":{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":1}}}}"));
            programs.Add(Leaf($"exhaust({name})", "{\"exhaust\":" + cards + "}"));
            programs.Add(Leaf($"dealDamage({name})", "{\"dealDamage\":{\"cards\":" + cards + ",\"amount\":1}}"));
            string another = "{\"select\":" + filter.Insert(filter.Length - 1, filter == "{}" ? "\"except\":\"chosen\"" : ",\"except\":\"chosen\"") + "}";
            if (!filter.Contains("except", StringComparison.Ordinal))
                programs.Add(new($"chooseCard({name},chooseCard([another],exhaust))",
                    "{\"chooseCard\":{\"from\":" + cards + ",\"effect\":{\"seq\":[{\"exhaust\":\"chosen\"},"
                    + "{\"chooseCard\":{\"from\":" + another + ",\"effect\":{\"exhaust\":\"chosen\"}}}]}}}", Depth: 2));
        }
        return programs;
    }

    private static IReadOnlyList<SoundnessProgram> MovingAndTokenPrograms()
    {
        var leaves = Leaves();
        var programs = new List<SoundnessProgram>(leaves);
        var stream = new MersenneTwister(Seed);
        for (int drawn = 0; drawn < Composites; drawn++)
        {
            string combinator = Combinators[(int)stream.NextBelow(Combinators.Length)];
            var first = leaves[(int)stream.NextBelow(leaves.Count)];
            var second = leaves[(int)stream.NextBelow(leaves.Count)];
            programs.Add(Join(combinator, first, second));
        }
        // A draw can repeat an earlier one; the first occurrence keeps its place.
        return [.. programs.DistinctBy(program => program.Name, StringComparer.Ordinal)];
    }

    /// <summary>Every operation of the two families with every value of each argument's sort.</summary>
    internal static IReadOnlyList<SoundnessProgram> Leaves()
    {
        var leaves = new List<SoundnessProgram>();
        foreach (var (source, card) in Sources)
        {
            string field = source == "randomHand" ? "cards" : "card";
            foreach (var (destination, to) in Destinations)
            {
                leaves.Add(Leaf($"moveCard({source},{destination})",
                    "{\"moveCard\":{\"" + field + "\":" + card + "," + to + "}}"));
            }
            leaves.Add(Leaf($"discard({source})", "{\"discard\":" + card + "}"));
            leaves.Add(Leaf($"reveal({source})", "{\"reveal\":" + card + "}"));
        }
        leaves.Add(Leaf("draw(you)", "{\"draw\":{\"player\":\"you\",\"count\":1}}"));
        foreach (var (holder, card) in Holders)
        {
            leaves.Add(Leaf($"dealDamage({holder})", "{\"dealDamage\":{\"cards\":" + card + ",\"amount\":1}}"));
            leaves.Add(Leaf($"heal({holder})", "{\"heal\":{\"card\":" + card + ",\"amount\":1}}"));
            leaves.Add(Leaf($"placeThreat({holder})", "{\"placeThreat\":{\"scheme\":" + card + ",\"amount\":1}}"));
            leaves.Add(Leaf($"removeThreat({holder})", "{\"removeThreat\":{\"scheme\":" + card + ",\"amount\":1}}"));
            leaves.Add(Leaf($"placeCounters({holder})",
                "{\"placeCounters\":{\"card\":" + card + ",\"counter\":\"soundness\",\"count\":1}}"));
            leaves.Add(Leaf($"removeCounters({holder})",
                "{\"removeCounters\":{\"card\":" + card + ",\"counter\":\"soundness\",\"count\":1}}"));
        }
        foreach (var (from, source) in Holders)
        {
            foreach (var (to, destination) in Holders.Where(holder => holder.Name != from))
            {
                leaves.Add(Leaf($"moveThreat({from},{to})",
                    "{\"moveThreat\":{\"from\":" + source + ",\"to\":" + destination + ",\"amount\":1}}"));
                leaves.Add(Leaf($"moveCounters({from},{to})",
                    "{\"moveCounters\":{\"from\":" + source + ",\"to\":" + destination
                    + ",\"counter\":\"soundness\",\"count\":1}}"));
            }
        }
        return leaves;
    }

    private static SoundnessProgram Leaf(string name, string effect) => new(name, effect, Depth: 1);

    private static SoundnessProgram Join(string combinator, SoundnessProgram first, SoundnessProgram second) =>
        new($"{combinator}({first.Name};{second.Name})", combinator switch
        {
            "seq" or "and" => "{\"" + combinator + "\":[" + first.Effect + "," + second.Effect + "]}",
            _ => "{\"" + combinator + "\":{\"effect\":" + first.Effect + ",\"" + combinator + "\":" + second.Effect + "}}",
        }, Depth: 2);
}
