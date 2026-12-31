namespace Marvel.Content.Tests.Soundness;

/// <summary>Programs that discard from a deck until a card meeting criteria is discarded.</summary>
/// <remarks>
/// rr:encounter-deck.2 and rr:player-deck.3: the discard ends at the first card that meets the
/// criteria or when the deck is empty. The criteria are the general selector's, so the family
/// draws a card's own criteria and a relation to a card named before the first discard, from a
/// player's deck and from the encounter deck. The last program states no criterion, which the
/// loader refuses. Which criteria and results are drawn is our choice.
/// </remarks>
internal static class SoundnessDiscards
{
    private static readonly (string Name, string Json)[] Discards =
    [
        ("yourDeck,[ally],yourHand", "\"from\":\"yourDeck\",\"for\":{\"kind\":\"ally\"},\"then\":\"yourHand\""),
        ("yourDeck,[event],yourHand", "\"from\":\"yourDeck\",\"for\":{\"kind\":\"event\"},\"then\":\"yourHand\""),
        ("yourDeck,[sameSetAsYou],yourHand", "\"from\":\"yourDeck\",\"for\":{\"same\":{\"set\":\"you\"}},\"then\":\"yourHand\""),
        ("yourDeck,[notCopyOfThis],yourHand", "\"from\":\"yourDeck\",\"for\":{\"notSame\":{\"copy\":\"this\"}},\"then\":\"yourHand\""),
        ("encounterDeck,[minion],putIntoPlay", "\"from\":\"encounterDeck\",\"for\":{\"kind\":\"minion\"},\"then\":\"putIntoPlayFirstPlayer\""),
        ("encounterDeck,[sameSetAsNoCard],reveal",
            "\"from\":\"encounterDeck\",\"for\":{\"same\":{\"set\":{\"select\":{\"kind\":\"environment\"}}}},\"then\":\"reveal\""),
        ("yourDeck,[],yourHand", "\"from\":\"yourDeck\",\"for\":{},\"then\":\"yourHand\""),
    ];

    /// <summary>Each discard alone, then each followed by a draw, which resolves on the deck the discard leaves.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (name, fields) in Discards)
        {
            string discard = "{\"discardUntil\":{" + fields + "}}";
            programs.Add(new($"discardUntil({name})", discard, Depth: 1));
            programs.Add(new($"seq(discardUntil({name});draw(you))",
                "{\"seq\":[" + discard + ",{\"draw\":{\"player\":\"you\",\"count\":1}}]}", Depth: 2));
        }
        return programs;
    }
}
