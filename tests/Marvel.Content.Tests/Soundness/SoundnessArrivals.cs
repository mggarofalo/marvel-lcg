namespace Marvel.Content.Tests.Soundness;

/// <summary>Programs whose earlier step moves a card into an open area a later step reads.</summary>
/// <remarks>
/// The mover goes to its owner's discard pile or hand, by a move, a discard or a defeat, and a
/// later choice, selection or test reads that area. rr:discard-pile.2 makes a discard pile open, so admission may know the card
/// will be there; on a scene whose area is otherwise empty the later step has the mover and
/// nothing else to act on. Which moves and readers are drawn is our choice.
/// </remarks>
internal static class SoundnessArrivals
{
    private static readonly (string Name, string Json, string Area)[] Moves =
    [
        ("moveCard(this,ownerDiscard)", "{\"moveCard\":{\"card\":\"this\",\"to\":\"ownerDiscardPile\"}}", "yourDiscardPile"),
        ("discard(this)", "{\"discard\":\"this\"}", "yourDiscardPile"),
        ("moveCard(this,ownerHand)", "{\"moveCard\":{\"card\":\"this\",\"to\":\"ownerHand\"}}", "yourHand"),
        // rr:defeat.1: "If an ally, minion, or side scheme is defeated, it is discarded." The mover has fewer than 9 hit points.
        ("dealDamage(this,9)", "{\"dealDamage\":{\"cards\":\"this\",\"amount\":9}}", "yourDiscardPile"),
    ];

    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (name, move, area) in Moves)
        {
            string cards = "{\"select\":{\"in\":\"" + area + "\",\"kind\":\"ally\"}}";
            string reader = "{" + area + ":ally}";
            programs.Add(new($"seq({name};chooseCard({reader},moveCard(removed)))",
                "{\"seq\":[" + move + ",{\"chooseCard\":{\"from\":" + cards
                + ",\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"removedFromGame\"}}}}]}", Depth: 2));
            programs.Add(new($"seq({name};moveCard({reader},removed))",
                "{\"seq\":[" + move + ",{\"moveCard\":{\"cards\":" + cards + ",\"to\":\"removedFromGame\"}}]}", Depth: 2));
            programs.Add(new($"seq({name};if(exists{reader},dealDamage))",
                "{\"seq\":[" + move + ",{\"if\":{\"test\":{\"exists\":" + cards
                + "},\"then\":{\"dealDamage\":{\"cards\":{\"query\":\"villain\"},\"amount\":1}}}}]}", Depth: 2));
            // Under then, admission does not yet read the area as the first step leaves it, so on
            // an otherwise empty area this is not offered; where it is offered it must be sound.
            programs.Add(new($"then({name};chooseCard({reader},moveCard(removed)))",
                "{\"then\":{\"effect\":" + move + ",\"then\":{\"chooseCard\":{\"from\":" + cards
                + ",\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"removedFromGame\"}}}}}}", Depth: 2));
        }
        return programs;
    }
}
