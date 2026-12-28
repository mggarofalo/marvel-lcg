using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Attacks whose own effect says what the attack gains.</summary>
/// <remarks>
/// Each program attacks the minion engaged on the <c>guarded</c> scene (01101 Hydra Mercenary,
/// 3 hit points) for 5 damage, with a leading <c>grant</c> of each keyword a rule defines on an
/// attack (<see cref="Keywords.Granted"/>): alone, under an <c>if</c> whose test holds, and under
/// one whose test does not.
/// <para>
/// Beside the shared properties each cell is held to <c>scope</c>. rr:overkill.1: "If this
/// attack defeats a minion, deal the damage beyond its hit points to the villain", so the
/// villain takes the 2 excess damage exactly when the attack gained overkill. The keyword is the
/// attack's and no card's: after the attack no character has it, no effect granting it is left
/// registered, and the attacker's next basic attack does not have it.
/// </para>
/// Which keywords, tests and amounts are drawn is our choice.
/// </remarks>
internal static class SoundnessAttackGrants
{
    internal static readonly string[] Scenes = ["guarded"];

    private const int Damage = 5;
    private const int MinionHitPoints = 3;

    private const string Minion = "{\"select\":{\"kind\":\"minion\",\"engagedWith\":\"you\"}}";
    private const string Holds = "{\"exists\":{\"select\":{\"kind\":\"villain\"}}}";
    private const string Fails = "{\"exists\":{\"select\":{\"kind\":\"sideScheme\"}}}";

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Probed = new(() =>
        [.. Programs().SelectMany(program => SoundnessProbe.Run(program, Scenes)).Select(Held)]);

    /// <summary>Every cell of the family.</summary>
    internal static IReadOnlyList<SoundnessCell> Cells => Probed.Value;

    /// <summary>The attack with no grant, then with each keyword in each of the three positions.</summary>
    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram> { new("attack(dealDamage)", Attack(""), Depth: 1) };
        foreach (string keyword in Keywords.Granted.Order(StringComparer.Ordinal))
        {
            string grant = "{\"grant\":{\"keyword\":\"" + keyword + "\",\"during\":\"attack\"}}";
            programs.Add(new($"attack(grant({keyword});dealDamage)", Attack(grant + ","), Depth: 1));
            programs.Add(new($"attack(if(holds,grant({keyword}));dealDamage)",
                Attack("{\"if\":{\"test\":" + Holds + ",\"then\":" + grant + "}},"), Depth: 1));
            programs.Add(new($"attack(if(fails,grant({keyword}));dealDamage)",
                Attack("{\"if\":{\"test\":" + Fails + ",\"then\":" + grant + "}},"), Depth: 1));
        }
        return programs;
    }

    /// <summary>Whether the program's attack gains overkill on the scene.</summary>
    internal static bool GainsOverkill(SoundnessProgram program) =>
        program.Name.Contains("grant(" + Keywords.Overkill + ")", StringComparison.Ordinal)
        && !program.Name.Contains("fails", StringComparison.Ordinal);

    private static string Attack(string leading) =>
        "{\"chooseCard\":{\"from\":" + Minion + ",\"effect\":{\"attack\":{\"target\":\"chosen\",\"effect\":{\"seq\":["
        + leading + "{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":" + Damage + "}},"
        + "{\"placeCounters\":{\"card\":\"this\",\"counter\":\"soundness\",\"count\":1}}]}}}}}";

    // Runs the cell's program again from the deal and reads the villain, the registry and every character.
    private static SoundnessCell Held(SoundnessCell cell)
    {
        if (cell.Outcome != SoundnessOutcome.Ran) return cell;
        var runner = new AbilityRunner(SoundnessBook.Program(cell.Program.Effect, cost: cell.Program.Cost));
        var scene = SoundnessScenes.Deal(cell.Scene, runner);
        var world = scene.World;
        var (offer, _) = SoundnessProbe.Offer(scene, runner, [], out _);
        if (offer is null) return cell;
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        long before = villain.Damage;
        var holders = Holders(world);
        if (!SoundnessProbe.Execute(scene, runner, offer.Value, [])) return cell;
        var failures = cell.Failures.ToList();
        long excess = GainsOverkill(cell.Program) ? Damage - MinionHitPoints : 0;
        if (villain.Damage - before != excess)
            failures.Add(new("scope", $"the villain took {villain.Damage - before} excess damage where the attack's keywords give {excess}"));
        if (world.Effects.Active().Any(effect => Keywords.Granted.Contains(effect.Kind)))
            failures.Add(new("scope", "an effect granting an attack keyword is still registered after the attack"));
        var hero = world.Seats[0].IdentityCard;
        if (Holders(world).Except(holders).Any())
            failures.Add(new("scope", "a card in play has a keyword after the attack that it did not have before"));
        foreach (string keyword in Keywords.Granted)
        {
            if (AttackKeywords.Has(world, hero, hero, keyword, basic: true))
                failures.Add(new("scope", $"the identity's next basic attack has {keyword}"));
        }
        return cell with { Failures = failures };
    }

    // Every card in play with each attack keyword it has, printed or granted.
    private static HashSet<(int Card, string Keyword)> Holders(World world) =>
        [.. world.Cards.Where(card => DeckTypes.IsInPlay(card.Area.Type))
            .SelectMany(card => Keywords.Granted.Where(keyword => Keywords.Has(world, card, keyword, world.Facts))
                .Select(keyword => (card.ObjectId, keyword)))];
}
