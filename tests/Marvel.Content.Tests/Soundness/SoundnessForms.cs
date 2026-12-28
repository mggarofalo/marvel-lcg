using Marvel.Content.Behavior;
using Marvel.Rules.State;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Programs that read a player's form, on boards where the player is in each.</summary>
/// <remarks>
/// The three shared scenes leave the identity in alter-ego form, so this family has two scenes
/// of its own beside <c>dealt</c>. <c>heroic</c> is the deal with Spider-Man's hero face
/// showing. <c>formed</c> is <c>heroic</c> with one more card attached to the identity: 32031a
/// Solid, a double-sided upgrade whose faces print "Mass form" (rr:form-change-form.6), so the
/// player is in hero form and in Solid mass form. <c>masked</c> is <c>formed</c> with that card
/// turned facedown, where it shows no face and grants nothing. That card is made after the deal, which a
/// scene operation never does; the Spider-Man deal holds no card that grants a form, so the
/// board is a probe of what a form reading reads and not a legal game. The card has no row,
/// so nothing on it resolves.
/// <para>
/// Each form is read as the test of <c>if</c>, alone, negated and with an <c>else</c>, and
/// after a step that changes the identity's form. Each selection that reads a form, the
/// identity while its player is in one and the cards granting one, stands in each position a
/// card is read: one card, several, under <c>exists</c> and under <c>count</c>, and after a
/// form change. <see cref="FormReadingTests"/> holds each test to the forms its scene has.
/// Which forms and positions are here is our choice.
/// </para>
/// </remarks>
internal static class SoundnessForms
{
    internal static readonly string[] Scenes = ["dealt", "heroic", "formed", "masked"];

    /// <summary>The identity's hero face.</summary>
    internal const string HeroFace = "01001a";

    /// <summary>The faces of the card that grants a form: Solid, then Phased, both "Mass form".</summary>
    internal const string FormCard = "32031a,32031b";

    private const string Body = "{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":1}}";
    private const string Other = "{\"placeCounters\":{\"card\":\"this\",\"counter\":\"soundness\",\"count\":1}}";
    private const string Draw = "{\"draw\":{\"player\":\"you\",\"count\":1}}";

    /// <summary>Each form a test names, with whether a player in the forms of each scene is in it: dealt, heroic, formed, masked.</summary>
    internal static readonly (string Name, string Slots, bool[] Holds)[] Named =
    [
        ("hero", "\"form\":\"hero\"", [false, true, true, true]),
        ("alter-ego", "\"form\":\"alter-ego\"", [true, false, false, false]),
        ("mass", "\"form\":\"mass\"", [false, false, true, false]),
        ("Solid mass", "\"form\":\"mass\",\"title\":\"Solid\"", [false, false, true, false]),
        ("Phased mass", "\"form\":\"mass\",\"title\":\"Phased\"", [false, false, false, false]),
        ("Spider-Man hero", "\"form\":\"hero\",\"title\":\"Spider-Man\"", [false, true, true, true]),
        ("Solid hero", "\"form\":\"hero\",\"title\":\"Solid\"", [false, false, false, false]),
        ("energy", "\"form\":\"energy\"", [false, false, false, false]),
    ];

    // The cards granting a form, as select keeps them.
    private static readonly (string Name, string Json)[] Granting =
    [
        ("[form mass]", "{\"select\":{\"form\":\"mass\"}}"),
        ("[your form mass]", "{\"select\":{\"form\":\"mass\",\"owner\":\"you\"}}"),
        ("[form mass titled Solid]", "{\"select\":{\"form\":\"mass\",\"title\":\"Solid\"}}"),
        ("[form mass upgrade]", "{\"select\":{\"form\":\"mass\",\"kind\":\"upgrade\",\"controller\":\"you\"}}"),
        ("[form hero]", "{\"select\":{\"form\":\"hero\"}}"),
        ("[form suit]", "{\"select\":{\"form\":\"suit\"}}"),
    ];

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Probed = new(() =>
        [.. Programs().SelectMany(program => SoundnessProbe.Run(program, Scenes))]);

    /// <summary>Every cell of the family: each program on each of the four scenes.</summary>
    internal static IReadOnlyList<SoundnessCell> Cells => Probed.Value;

    /// <summary>The name of the program that deals damage only while the player is in the form.</summary>
    internal static string Guarded(string form) => $"if(inForm({form}),dealDamage)";

    /// <summary>Each form as a test, then each selection that reads a form in each position.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (name, slots, _) in Named)
        {
            string test = "{\"inForm\":{\"player\":\"you\"," + slots + "}}";
            string negated = "{\"not\":" + test + "}";
            programs.Add(new(Guarded(name), If(test, Body, null), Depth: 1));
            programs.Add(new($"if(not(inForm({name})),dealDamage)", If(negated, Body, null), Depth: 1));
            programs.Add(new($"if(inForm({name}),dealDamage,placeCounters)", If(test, Body, Other), Depth: 2));
            foreach (string to in new[] { "hero", "alter-ego" })
            {
                programs.Add(new($"seq(changeForm(you,{to});if(inForm({name}),draw(you)))",
                    "{\"seq\":[" + Change(to) + "," + If(test, Draw, null) + "]}", Depth: 2));
            }
        }
        var selections = Named.Select(form => (Name: $"identity({form.Name})", Json: "{\"inForm\":{\"player\":\"you\"," + form.Slots + "}}"))
            .Concat(Granting);
        foreach (var (name, cards) in selections)
        {
            string exists = "{\"exists\":" + cards + "}";
            programs.Add(new($"placeCounters({name})", "{\"placeCounters\":{\"card\":" + cards + ",\"counter\":\"soundness\",\"count\":1}}", Depth: 1));
            programs.Add(new($"exhaust({name})", "{\"exhaust\":" + cards + "}", Depth: 1));
            programs.Add(new($"if(exists({name}),dealDamage)", If(exists, Body, null), Depth: 1));
            programs.Add(new($"placeCounters(this,count({name}))",
                "{\"placeCounters\":{\"card\":\"this\",\"counter\":\"soundness\",\"count\":{\"count\":" + cards + "}}}", Depth: 1));
            foreach (string to in new[] { "hero", "alter-ego" })
            {
                programs.Add(new($"seq(changeForm(you,{to});if(exists({name}),draw(you)))",
                    "{\"seq\":[" + Change(to) + "," + If(exists, Draw, null) + "]}", Depth: 2));
            }
        }
        return programs;
    }

    /// <summary>Arranges a scene of this family on the deal: the hero face, then the card that grants a form, faceup for <c>formed</c> and facedown for <c>masked</c>.</summary>
    internal static void Arrange(string name, CanonicalCoreScene scene)
    {
        scene.Apply(new SetSceneForm(0, HeroFace));
        if (name == "heroic") return;
        var identity = scene.World.Seats[0].IdentityCard;
        var granting = scene.World.CreateCard(FormCard, scene.World.AreaOf(DeckType.UpgradesArea, identity.Area.PlayArea, identity.ObjectId, 0));
        if (name == "masked") granting.TurnFaceDown();
    }

    private static string Change(string to) => "{\"changeForm\":{\"player\":\"you\",\"to\":\"" + to + "\"}}";

    private static string If(string test, string then, string? otherwise) =>
        "{\"if\":{\"test\":" + test + ",\"then\":" + then + (otherwise is null ? "" : ",\"else\":" + otherwise) + "}}";
}
