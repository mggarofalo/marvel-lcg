namespace Marvel.Content.Tests.Soundness;

/// <summary>Programs that give a card outside play to each effect that acts only on cards in play.</summary>
/// <remarks>
/// rr:in-play-and-out-of-play.4: "Card abilities only interact with, and can only target, cards
/// that are in play (unless the ability text specifically refers to an out-of-play area)." Each
/// effect is given a selection that names an area outside play, the answer of a choice among
/// cards outside play, and a card an earlier step moved out of play. The first two the loader
/// refuses; the third is known only on the board, where the effect passes the card by. Which
/// effects and areas are drawn is our choice.
/// </remarks>
internal static class SoundnessSubjects
{
    // {0} is the card the effect acts on.
    internal static readonly (string Name, string Json)[] Effects =
    [
        ("exhaust", "{{\"exhaust\":{0}}}"),
        ("ready", "{{\"ready\":{0}}}"),
        ("dealDamage", "{{\"dealDamage\":{{\"cards\":{0},\"amount\":1}}}}"),
        ("heal", "{{\"heal\":{{\"card\":{0},\"amount\":1}}}}"),
        ("setHitPoints", "{{\"setHitPoints\":{{\"card\":{0},\"amount\":1}}}}"),
        // The dial set to the hit points its own card prints (rr:hit-points.1).
        ("setHitPointsPrinted", "{{\"setHitPoints\":{{\"card\":{0},\"amount\":"
            + "{{\"measure\":{{\"of\":{0},\"total\":\"health\",\"printed\":\"true\"}}}}}}}}"),
        ("giveStatus", "{{\"giveStatus\":{{\"card\":{0},\"status\":\"stunned\"}}}}"),
        ("replaceStatus", "{{\"replaceStatus\":{{\"card\":{0},\"status\":\"tough\"}}}}"),
        ("removeStatuses", "{{\"removeStatuses\":{{\"cards\":{0},\"statuses\":[\"stunned\"]}}}}"),
        ("placeCounters", "{{\"placeCounters\":{{\"card\":{0},\"counter\":\"soundness\",\"count\":1}}}}"),
        ("placeThreat", "{{\"placeThreat\":{{\"scheme\":{0},\"amount\":1}}}}"),
        ("attach", "{{\"attach\":{{\"cards\":{0},\"to\":\"you\"}}}}"),
    ];

    private static readonly (string Name, string Json)[] Written =
    [
        ("{discardPile}", "{\"select\":{\"in\":\"yourDiscardPile\"}}"),
        ("{handAlly}", "{\"select\":{\"in\":\"yourHand\",\"kind\":\"ally\"}}"),
        ("{encounterDiscard}", "{\"select\":{\"in\":\"encounterDiscardPile\"}}"),
    ];

    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (name, json) in Effects)
        {
            string OnCard(string card) => string.Format(System.Globalization.CultureInfo.InvariantCulture, json, card);
            string chosen = OnCard("\"chosen\""), mover = OnCard("\"this\"");
            foreach (var (area, cards) in Written)
            {
                programs.Add(new($"{name}({area})", OnCard(cards), Depth: 1));
                programs.Add(new($"chooseCard({area},{name})",
                    "{\"chooseCard\":{\"from\":" + cards + ",\"effect\":" + chosen + "}}", Depth: 1));
            }
            programs.Add(new($"seq(moveCard(this,ownerDiscard);{name}(this))",
                "{\"seq\":[{\"moveCard\":{\"card\":\"this\",\"to\":\"ownerDiscardPile\"}}," + mover + "]}", Depth: 2));
            programs.Add(new($"seq(moveCard(this,ownerHand);{name}(this))",
                "{\"seq\":[{\"moveCard\":{\"card\":\"this\",\"to\":\"ownerHand\"}}," + mover + "]}", Depth: 2));
            programs.Add(new($"chooseCard([ally],seq(moveCard(chosen,ownerDiscard);{name}(chosen)))",
                "{\"chooseCard\":{\"from\":{\"select\":{\"kind\":\"ally\"}},\"effect\":{\"seq\":["
                + "{\"moveCard\":{\"card\":\"chosen\",\"to\":\"ownerDiscardPile\"}}," + chosen + "]}}}", Depth: 2));
        }
        return programs;
    }
}
