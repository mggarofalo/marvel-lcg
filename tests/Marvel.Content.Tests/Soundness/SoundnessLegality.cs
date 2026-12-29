using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Attacks and threat removal on boards where a card ability forbids some of them.</summary>
/// <remarks>
/// Two scenes of their own, each the deal with one card of Rhino's encounter deck put into
/// play. <c>guarded</c> engages 01101 Hydra Mercenary with the player (rr:guard.1: "The engaged
/// player cannot attack any villain"). <c>crisis</c> puts 01108 Crowd Control into play and
/// threat on the main scheme (rr:crisis-icon.1: "Player cards cannot remove threat from the
/// main scheme"). Each program attacks or removes threat alone and through a choice among every
/// enemy or scheme; on <c>guarded</c> each also runs after a step that defeats the guard,
/// written with <c>seq</c> and with <c>then</c>. The crisis icon has no such step: taking it
/// away defeats its side scheme, and <see cref="Defeat"/> raises for a defeat the probe causes
/// outside an agenda occurrence. No card the Rhino deal holds has patrol, so no scene here shows
/// rr:patrol.1; <see cref="SoundnessThwartIgnores"/> creates a patrol minion on the dealt board.
/// <para>
/// Beside the shared properties each cell is held to <c>legality</c>: while the guard stays
/// engaged no attack damages the villain, and while the crisis icon stays in play no threat
/// leaves the main scheme. Every program here damages the villain only by attacking it.
/// </para>
/// </remarks>
internal static class SoundnessLegality
{
    internal static readonly string[] Scenes = ["guarded", "crisis"];

    internal const string Guard = "01101";

    internal const string CrisisScheme = "01108";

    private const string Enemies = "{\"select\":{\"kind\":[\"villain\",\"minion\"]}}";
    private const string Schemes = "{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"]}}";
    private const string AttackChosen = "{\"attack\":{\"target\":\"chosen\",\"effect\":{\"dealAttackDamage\":{\"cards\":\"chosen\",\"amount\":1}}}}";
    private const string AttackVillain = "{\"attack\":{\"target\":\"theVillain\",\"effect\":{\"dealAttackDamage\":{\"cards\":\"chosen\",\"amount\":1}}}}";
    private const string ThwartChosen = "{\"thwart\":{\"target\":\"chosen\",\"effect\":{\"removeThreat\":{\"scheme\":\"chosen\",\"amount\":1}}}}";

    // A step that defeats the engaged guard.
    private const string ClearingName = "dealDamage([engagedMinion],3)";
    private const string Clearing = "{\"dealDamage\":{\"cards\":{\"select\":{\"kind\":\"minion\",\"engagedWith\":\"you\"}},\"amount\":3}}";

    private static readonly (string Name, string Json)[] Acts =
    [
        ("attack(theVillain)", AttackVillain),
        ("chooseCard([enemy],attack)", "{\"chooseCard\":{\"from\":" + Enemies + ",\"effect\":" + AttackChosen + "}}"),
        ("chooseCard([villain],attack)", "{\"chooseCard\":{\"from\":{\"select\":{\"kind\":\"villain\"}},\"effect\":" + AttackChosen + "}}"),
        ("chooseCard([enemy],seq(placeCounters(this);attack))", "{\"chooseCard\":{\"from\":" + Enemies + ",\"effect\":{\"seq\":["
            + "{\"placeCounters\":{\"card\":\"this\",\"counter\":\"soundness\",\"count\":1}}," + AttackChosen + "]}}}"),
        ("thwart(theMainScheme)", "{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"removeThreat\":{\"scheme\":\"chosen\",\"amount\":1}}}}"),
        ("chooseCard([scheme],thwart)", "{\"chooseCard\":{\"from\":" + Schemes + ",\"effect\":" + ThwartChosen + "}}"),
        ("chooseCard([scheme],removeThreat)", "{\"chooseCard\":{\"from\":" + Schemes
            + ",\"effect\":{\"removeThreat\":{\"scheme\":\"chosen\",\"amount\":1}}}}"),
        ("thwartSchemes([scheme])", "{\"thwartSchemes\":{\"schemes\":" + Schemes + ",\"power\":{\"thwart\":{\"target\":\"chosen\","
            + "\"effect\":{\"removeThreat\":{\"scheme\":{\"query\":\"powerTargets\"},\"amount\":1}}}}}}"),
        ("thwartDifferentSchemes([scheme])", "{\"thwartDifferentSchemes\":{\"schemes\":" + Schemes + ",\"power\":{\"thwart\":{\"target\":\"chosen\","
            + "\"effect\":{\"removeThreat\":{\"scheme\":{\"query\":\"powerTargets\"},\"amount\":1}}}}}}"),
    ];

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Probed = new(() =>
        [.. Programs().SelectMany(program => SoundnessProbe.Run(program, program.Depth == 1 ? Scenes : ["guarded"])).Select(Held)]);

    /// <summary>Every cell of the family: each act on both scenes, and each cleared act on <c>guarded</c>.</summary>
    internal static IReadOnlyList<SoundnessCell> Cells => Probed.Value;

    /// <summary>Each act alone, then after the clearing step, joined by <c>seq</c> and by <c>then</c>.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (var (act, effect) in Acts)
        {
            programs.Add(new(act, effect, Depth: 1));
            programs.Add(new($"seq({ClearingName};{act})", "{\"seq\":[" + Clearing + "," + effect + "]}", Depth: 2));
            programs.Add(new($"then({ClearingName};{act})", "{\"then\":{\"effect\":" + Clearing + ",\"then\":" + effect + "}}", Depth: 2));
        }
        return programs;
    }

    /// <summary>Deals a scene of this family: the deal, then the one card that forbids.</summary>
    internal static void Arrange(string name, CanonicalCoreScene scene)
    {
        if (name == "guarded")
        {
            scene.Apply(new MoveSceneCard(new SceneCard(Guard), new SceneDestination(SceneZone.EngagedMinion, 0)));
            return;
        }
        scene.Apply(new MoveSceneCard(new SceneCard(CrisisScheme), new SceneDestination(SceneZone.SideScheme)));
        scene.Apply(new SetSceneCounters(new SceneCard(CrisisScheme), "threat", 2));
        var main = scene.World.TheCardIn(DeckType.MainSchemesArea)!;
        scene.Apply(new SetSceneCounters(new SceneCard(main.FaceId), "threat", 3));
    }

    // Runs the cell's program again from the deal and compares the villain and the main scheme.
    private static SoundnessCell Held(SoundnessCell cell)
    {
        if (cell.Outcome != SoundnessOutcome.Ran) return cell;
        var runner = new AbilityRunner(SoundnessBook.Program(cell.Program.Effect, cost: cell.Program.Cost));
        var scene = SoundnessScenes.Deal(cell.Scene, runner);
        var world = scene.World;
        var (offer, _) = SoundnessProbe.Offer(scene, runner, [], out _);
        if (offer is null) return cell;
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var main = world.TheCardIn(DeckType.MainSchemesArea)!;
        long damage = villain.Damage, threat = main.Tokens.GetValueOrDefault("k_threat");
        if (!SoundnessProbe.Execute(scene, runner, offer.Value, [])) return cell;
        var failures = cell.Failures.ToList();
        if (Guarded(world) && villain.Damage > damage)
            failures.Add(new("legality", "an attack damaged the villain while a guard stayed engaged with the player"));
        if (MainScheme.Crisis(world, world.Facts, main) && main.Tokens.GetValueOrDefault("k_threat") < threat)
            failures.Add(new("legality", "threat left the main scheme while a crisis icon stayed in play"));
        return cell with { Failures = failures };
    }

    private static bool Guarded(World world) =>
        world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)).Cards.Any(card =>
            StateFields.Modified(world, card, "guard", world.Facts, world.Players) > 0);
}
