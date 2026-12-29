using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Thwarts of the main scheme whose own effect says what the thwart ignores.</summary>
/// <remarks>
/// Each program thwarts the main scheme for 1 with a leading <c>grant</c> of what it ignores:
/// none, each set of names a rule of a thwart reads (<see cref="Ignorable.During"/>), and each
/// set under an <c>if</c> whose test holds and under one whose test does not. The scenes put
/// threat on the main scheme and then nothing (<c>threatened</c>), 01108 Crowd Control
/// (<c>crisis</c>, rr:crisis-icon.1: "Player cards cannot remove threat from the main scheme"),
/// 16119, a minion with patrol, engaged with the player (<c>patrolled</c>, rr:patrol.1: "The
/// engaged player cannot thwart the main scheme"), and both (<c>beset</c>). The patrol minion is
/// not a card of the Rhino deal, so it is created on the dealt board.
/// <para>
/// rr:ignore: "An ability that ignores some ability, icon, or cost treats that ability, icon, or
/// cost as not being in effect or present while that ability is resolving." So a program is
/// offered exactly when everything binding the main scheme on its scene is in what it ignores
/// (<see cref="Legal"/>). Beside the shared properties each cell that ran is held to
/// <c>scope</c>: one threat left the main scheme, and after the thwart the player's next thwart
/// is bound again and no effect bound to an activity is left registered. A thwart made in a
/// window the ignoring thwart opens is held by <c>ThwartIgnoresTests</c>, which needs a second
/// card's ability.
/// </para>
/// Which names, tests and scenes are drawn is our choice.
/// </remarks>
internal static class SoundnessThwartIgnores
{
    internal static readonly string[] Scenes = ["threatened", "crisis", "patrolled", "beset"];

    private const string PatrolMinion = "16119";
    private const int Threat = 3;

    private const string Holds = "{\"exists\":{\"select\":{\"kind\":\"villain\"}}}";
    private const string Fails = "{\"not\":" + Holds + "}";

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Probed = new(() =>
        [.. Programs().SelectMany(program => SoundnessProbe.Run(program, Scenes)).Select(Held)]);

    /// <summary>Every cell of the family.</summary>
    internal static IReadOnlyList<SoundnessCell> Cells => Probed.Value;

    /// <summary>Every set of names a thwart can ignore, in the order the catalog's names sort.</summary>
    internal static IReadOnlyList<string[]> Sets()
    {
        string[] names = [.. Ignorable.During(Marvel.Rules.Timing.ActivityKind.Thwart).Order(StringComparer.Ordinal)];
        return [.. Enumerable.Range(1, (1 << names.Length) - 1)
            .Select(mask => names.Where((_, index) => (mask & (1 << index)) != 0).ToArray())];
    }

    /// <summary>The thwart with no grant, then with each set in each of the three positions.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram> { new("thwart(removeThreat)", Thwart(""), Depth: 1) };
        foreach (string[] set in Sets())
        {
            string name = string.Join("+", set);
            string grant = "{\"grant\":{\"ignores\":[" + string.Join(",", set.Select(thing => $"\"{thing}\"")) + "],\"during\":\"thwart\"}}";
            programs.Add(new($"thwart(grant({name});removeThreat)", Thwart(grant + ","), Depth: 1));
            programs.Add(new($"thwart(if(holds,grant({name}));removeThreat)",
                Thwart("{\"if\":{\"test\":" + Holds + ",\"then\":" + grant + "}},"), Depth: 1));
            programs.Add(new($"thwart(if(fails,grant({name}));removeThreat)",
                Thwart("{\"if\":{\"test\":" + Fails + ",\"then\":" + grant + "}},"), Depth: 1));
        }
        return programs;
    }

    /// <summary>What the program's thwart ignores.</summary>
    internal static IReadOnlySet<string> Ignored(SoundnessProgram program)
    {
        int open = program.Name.IndexOf("grant(", StringComparison.Ordinal);
        if (open < 0 || program.Name.Contains("fails", StringComparison.Ordinal)) return Ignorable.None;
        int from = open + "grant(".Length;
        return program.Name[from..program.Name.IndexOf(')', from)].Split('+').ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>What binds the main scheme on the scene.</summary>
    internal static IReadOnlySet<string> Binding(string scene) => scene switch
    {
        "crisis" => new HashSet<string> { Ignorable.Crisis },
        "patrolled" => new HashSet<string> { Ignorable.Patrol },
        "beset" => new HashSet<string> { Ignorable.Crisis, Ignorable.Patrol },
        _ => Ignorable.None,
    };

    /// <summary>Whether the program's thwart may be made on the scene: it ignores everything binding its target.</summary>
    internal static bool Legal(SoundnessProgram program, string scene) => Binding(scene).IsSubsetOf(Ignored(program));

    /// <summary>Deals a scene of this family: threat on the main scheme, then whatever binds it.</summary>
    internal static void Arrange(string name, CanonicalCoreScene scene)
    {
        if (name is "crisis" or "beset") SoundnessLegality.Arrange("crisis", scene);
        var main = scene.World.TheCardIn(DeckType.MainSchemesArea)!;
        scene.Apply(new SetSceneCounters(new SceneCard(main.FaceId), "threat", Threat));
        if (name is "patrolled" or "beset")
            scene.World.CreateCard(PatrolMinion, scene.World.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
    }

    private static string Thwart(string leading) =>
        "{\"thwart\":{\"target\":\"theMainScheme\",\"effect\":{\"seq\":[" + leading
        + "{\"removeThreat\":{\"scheme\":\"theMainScheme\",\"amount\":1}},"
        + "{\"placeCounters\":{\"card\":\"this\",\"counter\":\"soundness\",\"count\":1}}]}}}";

    // Runs the cell's program again from the deal and reads the main scheme, the next thwart and the registry.
    private static SoundnessCell Held(SoundnessCell cell)
    {
        if (cell.Outcome != SoundnessOutcome.Ran) return cell;
        var runner = new AbilityRunner(SoundnessBook.Program(cell.Program.Effect, cost: cell.Program.Cost));
        var scene = SoundnessScenes.Deal(cell.Scene, runner);
        var world = scene.World;
        var (offer, _) = SoundnessProbe.Offer(scene, runner, [], out _);
        if (offer is null) return cell;
        var main = world.TheCardIn(DeckType.MainSchemesArea)!;
        long before = main.Tokens.GetValueOrDefault("k_threat");
        if (!SoundnessProbe.Execute(scene, runner, offer.Value, [])) return cell;
        var failures = cell.Failures.ToList();
        long removed = before - main.Tokens.GetValueOrDefault("k_threat");
        if (removed != 1)
            failures.Add(new("scope", $"{removed} threat left the main scheme where the thwart removes 1"));
        bool bound = Binding(cell.Scene).Count > 0;
        if (bound == BasicPowers.Thwartable(world, world.Facts, 0).Any(scheme => scheme.ObjectId == main.ObjectId))
            failures.Add(new("scope", "the player's next thwart is not bound as the board binds it"));
        if (world.Effects.Registered.Any(effect => effect.Activity is not null))
            failures.Add(new("scope", "an effect bound to an activity is still registered after the thwart"));
        return cell with { Failures = failures };
    }
}
