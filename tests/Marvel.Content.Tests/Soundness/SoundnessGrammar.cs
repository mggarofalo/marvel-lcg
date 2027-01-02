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
/// <c>chosen</c> then names, the cards of <c>exhaust</c> and <c>dealDamage</c>, and the one
/// card of <c>placeCounters</c>, which is the selection's only card or is not decided. Two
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
        ("villain", "\"theVillain\""),
        ("mainScheme", "\"theMainScheme\""),
    ];

    private static readonly string[] Combinators = ["seq", "and", "then", "otherwise"];

    // Each criterion of select alone, some together, and three the loader must refuse.
    internal static readonly (string Name, string Json)[] Filters =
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
        // The relations, over each shape of reference: a binding, the villain, a selection in
        // play and one in a discard pile; then a reference inside a reference, refused.
        ("sameSetAsThis", "{\"same\":{\"set\":\"this\"}}"),
        ("allyNotCopyOfThis", "{\"kind\":\"ally\",\"notSame\":{\"copy\":\"this\"}}"),
        ("minionOfVillainSet", "{\"kind\":\"minion\",\"same\":{\"set\":\"theVillain\"}}"),
        ("copyOfYourAlly", "{\"same\":{\"copy\":{\"select\":{\"kind\":\"ally\",\"controller\":\"you\"}}}}"),
        ("yoursNotOfDiscardedSet", "{\"controller\":\"you\",\"notSame\":{\"set\":{\"select\":{\"in\":\"yourDiscardPile\"}}}}"),
        ("allyWithoutAnotherCopy", "{\"kind\":\"ally\",\"notHosts\":{\"select\":{\"same\":{\"copy\":\"this\"},\"except\":\"this\"}}}"),
        ("yoursWithoutYourUpgrade", "{\"kind\":[\"ally\",\"hero\"],\"controller\":\"you\",\"notHosts\":{\"select\":{\"kind\":\"upgrade\",\"controller\":\"you\"}}}"),
        ("yoursWithYourUpgrade", "{\"kind\":[\"ally\",\"hero\"],\"controller\":\"you\",\"hosts\":{\"select\":{\"kind\":\"upgrade\",\"controller\":\"you\"}}}"),
        ("nestedReference", "{\"same\":{\"set\":{\"select\":{\"same\":{\"set\":{\"select\":{}}}}}}}"),
    ];

    // Each area outside play, hidden and open, alone and together, and two the loader must refuse.
    internal static readonly (string Name, string Json)[] OutOfPlayFilters =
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
        ("encounterDiscardOfVillainSet", "{\"in\":\"encounterDiscardPile\",\"same\":{\"set\":\"theVillain\"}}"),
    ];

    // The areas and criteria of a search: each area alone, decks with open areas, a deck's top
    // cards, four the loader must refuse, and two with a relation.
    private static readonly (string Name, string Json)[] Searches =
    [
        ("deckAlly", "\"in\":\"yourDeck\",\"for\":{\"kind\":\"ally\"}"),
        ("deckAny", "\"in\":\"yourDeck\",\"for\":{}"),
        ("deckTop3", "\"in\":\"yourDeck\",\"top\":3,\"for\":{}"),
        ("deckTop3Ally", "\"in\":\"yourDeck\",\"top\":3,\"for\":{\"kind\":\"ally\"}"),
        ("deckOrDiscardUpgrade", "\"in\":[\"yourDeck\",\"yourDiscardPile\"],\"for\":{\"kind\":\"upgrade\"}"),
        ("discardPile", "\"in\":\"yourDiscardPile\",\"for\":{}"),
        ("handAlly", "\"in\":\"yourHand\",\"for\":{\"kind\":\"ally\"}"),
        ("deckEvent", "\"in\":\"yourDeck\",\"for\":{\"kind\":\"event\"}"),
        ("encounterMinion", "\"in\":\"encounterDeck\",\"for\":{\"kind\":\"minion\"}"),
        ("encounterTop2", "\"in\":\"encounterDeck\",\"top\":2,\"for\":{}"),
        ("encounterDeckOrDiscard", "\"in\":[\"encounterDeck\",\"encounterDiscardPile\"],\"for\":{\"kind\":\"minion\"}"),
        ("setAside", "\"in\":\"scenarioSetAside\",\"for\":{}"),
        ("controlled", "\"in\":\"yourDeck\",\"for\":{\"controller\":\"you\"}"),
        ("discardTop", "\"in\":\"yourDiscardPile\",\"top\":2,\"for\":{}"),
        ("twoAreasTop", "\"in\":[\"yourDeck\",\"yourDiscardPile\"],\"top\":2,\"for\":{}"),
        ("criteriaWithArea", "\"in\":\"yourDeck\",\"for\":{\"in\":\"yourHand\"}"),
        ("deckNotCopyOfThis", "\"in\":\"yourDeck\",\"for\":{\"notSame\":{\"copy\":\"this\"}}"),
        ("deckOrDiscardSameSetAsThis", "\"in\":[\"yourDeck\",\"yourDiscardPile\"],\"for\":{\"same\":{\"set\":\"this\"}}"),
    ];

    // What a search does with the card it finds; the last holds a choice, which the loader refuses.
    private static readonly (string Name, string Json)[] SearchResults =
    [
        ("moveCard(yourHand)", "{\"moveCard\":{\"card\":\"chosen\",\"to\":\"yourHand\"}}"),
        ("moveCard(removed)", "{\"moveCard\":{\"card\":\"chosen\",\"to\":\"removedFromGame\"}}"),
        ("putIntoPlay", "{\"putIntoPlay\":{\"card\":\"chosen\"}}"),
        ("reveal", "{\"reveal\":\"chosen\"}"),
        ("chooseCard", "{\"chooseCard\":{\"from\":{\"select\":{}},\"effect\":{\"exhaust\":\"chosen\"}}}"),
    ];

    /// <summary>Every leaf, then the drawn programs of depth 2, then the selector, out-of-play, search, condition, conditional, subject, arrival, amount, repeat, cost, name, discard-until and removal families.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs() =>
        [.. MovingAndTokenPrograms(), .. Selectors(), .. PluralDiscards(), .. OutOfPlay(), .. SearchPrograms(), .. SoundnessConditionGrammar.Programs(),
            .. SoundnessConditions.Programs(), .. SoundnessSubjects.Programs(), .. SoundnessArrivals.Programs(),
            .. SoundnessAmountGrammar.Programs(), .. SoundnessRepeats.Programs(), .. SoundnessCosts.Programs(),
            .. SoundnessNames.Programs(), .. SoundnessDiscards.Programs(), .. SoundnessRemovals.Programs()];

    /// <summary>Every search with every result, then each followed by a draw and by a written shuffle of your deck.</summary>
    /// <remarks>
    /// A search is the only reader of a deck that asks: it finds nothing, one card or several, by
    /// what the scene's decks hold. A step after it resolves once the search has. The loader
    /// refuses a written shuffle of a deck the same ability searches.
    /// </remarks>
    internal static IReadOnlyList<SoundnessProgram> SearchPrograms()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (searchName, areas) in Searches)
        {
            foreach (var (resultName, then) in SearchResults)
                programs.Add(Leaf($"search({searchName},{resultName})", "{\"search\":{" + areas + ",\"then\":" + then + "}}"));
            string toHand = "{\"search\":{" + areas + ",\"then\":" + SearchResults[0].Json + "}}";
            programs.Add(new($"seq(search({searchName},moveCard(yourHand));draw(you))",
                "{\"seq\":[" + toHand + ",{\"draw\":{\"player\":\"you\",\"count\":1}}]}", Depth: 2));
            programs.Add(new($"seq(search({searchName},moveCard(yourHand));shuffle(yourDeck))",
                "{\"seq\":[" + toHand + ",{\"shuffle\":\"yourDeck\"}]}", Depth: 2));
        }
        return programs;
    }

    /// <summary>Every selection outside play in every position that takes cards, and in those that read an open area.</summary>
    /// <remarks>
    /// <c>moveCard</c> of each card selected goes to every destination, and <c>moveCard</c> of one card
    /// and <c>reveal</c> take one. Only such a take reads a hidden area, so <c>chooseCard</c>
    /// over a deck is refused when the book loads. Over open areas it loads: <c>chooseCard</c>
    /// asks among the cards of a discard pile, the set-aside area or your hand, and moves its
    /// answer. <c>discard</c> takes no card outside play. <see cref="SoundnessSubjects"/> gives
    /// these cards to the effects that act only in play.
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
            programs.Add(Leaf($"chooseCard({name},moveCard(yourHand))",
                "{\"chooseCard\":{\"from\":" + cards + ",\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"yourHand\"}}}}"));
            programs.Add(Leaf($"chooseCard({name},moveCard(removed))",
                "{\"chooseCard\":{\"from\":" + cards + ",\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"removedFromGame\"}}}}"));
        }
        return programs;
    }

    /// <summary>Every general selector in every card position, then two nested choices over each.</summary>
    /// <summary><c>discard</c> of every card a selection finds in play, alone and before a later step.</summary>
    internal static IReadOnlyList<SoundnessProgram> PluralDiscards()
    {
        (string Name, string Filter)[] selections =
        [
            ("allies", "{\"kind\":\"ally\"}"),
            ("yourUpgrades", "{\"kind\":\"upgrade\",\"controller\":\"you\"}"),
            ("minions", "{\"kind\":\"minion\"}"),
            ("othersOfThisSet", "{\"same\":{\"set\":\"this\"},\"except\":\"this\"}"),
        ];
        var programs = new List<SoundnessProgram>();
        foreach (var (name, filter) in selections)
        {
            string discard = "{\"discard\":{\"cards\":{\"select\":" + filter + "}}}";
            programs.Add(Leaf($"discardCards([{name}])", discard));
            programs.Add(new($"seq(discardCards([{name}]);draw(you))",
                "{\"seq\":[" + discard + ",{\"draw\":{\"player\":\"you\",\"count\":1}}]}", Depth: 2));
        }
        return programs;
    }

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
            programs.Add(Leaf($"placeCounters({name})",
                "{\"placeCounters\":{\"card\":" + cards + ",\"counter\":\"soundness\",\"count\":1}}"));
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
