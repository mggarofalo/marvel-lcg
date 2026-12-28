using Marvel.Content.Behavior;
using Marvel.Rules.State;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Programs that flip a card, on boards that hold a card of two sides and a card with a back.</summary>
/// <remarks>
/// The three shared scenes hold no card of two sides but the identity, so this family has
/// scenes of its own beside <c>dealt</c>. <c>formed</c> is <see cref="SoundnessForms"/>'s: the
/// hero face and 32031a Solid, an upgrade of two sides, attached to the identity.
/// <c>energised</c> is the hero face with 21002 Gamma attached, an upgrade of one side that
/// prints "Energy form"; <c>dormant</c> is the same with Gamma lying facedown, as Spectrum's
/// form upgrades lie until she changes to one. Both cards are made after the deal, as the form
/// family's is, so the boards are probes and not legal games. Neither card has a row.
/// <para>
/// Each selection stands in the <c>card</c> of a <c>flip</c> with no destination, faceup and
/// facedown. A flip is then the last step of a <c>seq</c>, the continuation of a <c>then</c>,
/// a branch of <c>if</c> and the body of <c>chooseCard</c>, where it is admitted, and the first
/// step of a <c>seq</c>, a step of <c>and</c> and the body of a repeat, where an effect could
/// follow it and the engine raises. <see cref="FlipFamilyTests"/> holds each program to its
/// answer on each scene. Which selections and positions are here is our choice.
/// </para>
/// </remarks>
internal static class SoundnessFlips
{
    internal static readonly string[] Scenes = ["dealt", "formed", "energised", "dormant"];

    /// <summary>The card with a back: Gamma, "Energy form".</summary>
    internal const string BackedCard = "21002";

    private const string Damage = "{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":1}}";

    /// <summary>The selections flipped: the two-sided card, the card with a back by title, while it grants its form and while it lies facedown, both cards, and the mover.</summary>
    internal static readonly (string Name, string Json)[] Selections =
    [
        ("[form mass]", "{\"select\":{\"form\":\"mass\"}}"),
        ("[titled Gamma]", "{\"select\":{\"kind\":\"upgrade\",\"title\":\"Gamma\"}}"),
        ("[form energy]", "{\"select\":{\"form\":\"energy\",\"owner\":\"you\"}}"),
        ("[facedown energy]", "{\"select\":{\"kind\":\"upgrade\",\"form\":\"energy\",\"faceUp\":\"false\",\"controller\":\"you\"}}"),
        ("[your upgrades]", "{\"select\":{\"kind\":\"upgrade\",\"controller\":\"you\"}}"),
        ("this", "\"this\""),
    ];

    private static readonly (string Name, string Slot)[] Destinations =
    [
        ("", ""),
        (",faceUp", ",\"to\":{\"faceUp\":\"true\"}"),
        (",faceDown", ",\"to\":{\"faceUp\":\"false\"}"),
    ];

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Probed = new(() =>
        [.. Programs().SelectMany(program => SoundnessProbe.Run(program, Scenes))]);

    /// <summary>Every cell of the family: each program on each of the four scenes.</summary>
    internal static IReadOnlyList<SoundnessCell> Cells => Probed.Value;

    /// <summary>The name of the program that flips one selection one way.</summary>
    internal static string Flipped(string selection, string destination = "") => $"flip({selection}{destination})";

    /// <summary>Each selection flipped each way, then a flip in each position of a larger program.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (name, cards) in Selections)
        {
            foreach (var (destination, slot) in Destinations)
                programs.Add(new(Flipped(name, destination), Flip(cards, slot), Depth: 1));
            if (name == "this") continue;
            string flip = Flip(cards, "");
            string exists = "{\"exists\":" + cards + "}";
            programs.Add(new($"seq(dealDamage;{Flipped(name)})", "{\"seq\":[" + Damage + "," + flip + "]}", Depth: 2));
            programs.Add(new($"then(dealDamage,{Flipped(name)})", "{\"then\":{\"effect\":" + Damage + ",\"then\":" + flip + "}}", Depth: 2));
            programs.Add(new($"if(exists({name}),{Flipped(name)})", "{\"if\":{\"test\":" + exists + ",\"then\":" + flip + "}}", Depth: 2));
            programs.Add(new($"chooseCard({name},flip(chosen))",
                "{\"chooseCard\":{\"from\":" + cards + ",\"effect\":" + Flip("\"chosen\"", "") + "}}", Depth: 2));
            programs.Add(new($"seq({Flipped(name)};dealDamage)", "{\"seq\":[" + flip + "," + Damage + "]}", Depth: 2));
            programs.Add(new($"and({Flipped(name)},dealDamage)", "{\"and\":[" + flip + "," + Damage + "]}", Depth: 2));
            programs.Add(new($"then({Flipped(name)},dealDamage)", "{\"then\":{\"effect\":" + flip + ",\"then\":" + Damage + "}}", Depth: 2));
            programs.Add(new($"forEach(2,{Flipped(name)})", "{\"forEach\":{\"count\":2,\"effect\":" + flip + "}}", Depth: 2));
        }
        return programs;
    }

    /// <summary>Arranges a scene of this family on the deal: the hero face, then Gamma, faceup for <c>energised</c> and facedown for <c>dormant</c>.</summary>
    internal static void Arrange(string name, CanonicalCoreScene scene)
    {
        scene.Apply(new SetSceneForm(0, SoundnessForms.HeroFace));
        var identity = scene.World.Seats[0].IdentityCard;
        var backed = scene.World.CreateCard(BackedCard, scene.World.AreaOf(DeckType.UpgradesArea, identity.Area.PlayArea, identity.ObjectId, 0));
        if (name == "dormant") backed.TurnFaceDown();
    }

    private static string Flip(string cards, string slot) => "{\"flip\":{\"card\":" + cards + slot + "}}";
}
