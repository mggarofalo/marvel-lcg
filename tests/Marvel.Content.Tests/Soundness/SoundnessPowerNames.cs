using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Attacks and thwarts aimed at a selection, whose targets the power names with <c>as</c>.</summary>
/// <remarks>
/// rr:target: a chosen element "becomes the target of that function or ability for the duration
/// of that function's or ability's resolution". Each program aims a power at every enemy or
/// every scheme and has one instruction over the power's name: an attack counting 1, 2 or 3
/// targets (rr:choose-game-element.3: "simultaneously choose as many as are available, to a
/// maximum of the specified number"), an attack dividing a total of 2 or 3, a thwart of each
/// scheme (rr:target.4), a thwart dividing a total of 2 or 3, and the thwart of a scheme and a
/// different scheme with its power named. The scenes are the deal, <c>guarded</c>
/// (rr:guard.1), <c>crisis</c> (rr:crisis-icon.1) and <c>threatened</c>.
/// <para>
/// Beside the shared properties each cell that ran is held to <c>names</c>: what the board
/// lost is what the instruction says of the targets the engine allows. A counted attack deals
/// its amount to as many enemies as it counts or as can be attacked, each once; a divided one
/// deals its total; neither damages a villain a guard protects (ruling 4856d56ac3ed46f1:
/// "You cannot target the villain with Shield Toss if you are engaged with a Guard minion
/// because the damage is dealt simultaneously"). A thwart of each scheme removes its amount
/// from every scheme a thwart can be made against, a divided one its total or all there is,
/// and none leaves the main scheme under a crisis icon. Nothing else on the board is damaged.
/// </para>
/// Which counts, totals and scenes are drawn is our choice.
/// </remarks>
internal static class SoundnessPowerNames
{
    internal static readonly string[] Scenes = ["dealt", "guarded", "crisis", "threatened"];

    private const string Enemies = "{\"select\":{\"kind\":[\"villain\",\"minion\"]}}";
    private const string Schemes = "{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"]}}";

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Probed = new(() =>
        [.. Programs().SelectMany(program => SoundnessProbe.Run(program, Scenes)).Select(Held)]);

    /// <summary>Every cell of the family.</summary>
    internal static IReadOnlyList<SoundnessCell> Cells => Probed.Value;

    internal static IReadOnlyList<SoundnessProgram> Programs()
    {
        var programs = new List<SoundnessProgram>();
        foreach (int count in new[] { 1, 2, 3 })
            programs.Add(new($"attack(count {count};dealDamage(struck,1))",
                "{\"attack\":{\"target\":" + Enemies + ",\"count\":" + count + ",\"as\":\"struck\","
                + "\"effect\":{\"dealDamage\":{\"cards\":{\"bound\":\"struck\"},\"amount\":1}}}}", Depth: 1));
        foreach (int total in new[] { 2, 3 })
        {
            programs.Add(new($"attack(dealDamage(stung,total {total}))",
                "{\"attack\":{\"target\":" + Enemies + ",\"as\":\"stung\","
                + "\"effect\":{\"dealDamage\":{\"cards\":{\"bound\":\"stung\"},\"total\":" + total + "}}}}", Depth: 1));
            programs.Add(new($"thwart(removeThreat(eased,total {total}))",
                "{\"thwart\":{\"target\":" + Schemes + ",\"as\":\"eased\","
                + "\"effect\":{\"removeThreat\":{\"scheme\":{\"bound\":\"eased\"},\"total\":" + total + "}}}}", Depth: 1));
        }
        programs.Add(new("thwart(removeThreat(swept,1))",
            "{\"thwart\":{\"target\":" + Schemes + ",\"as\":\"swept\","
            + "\"effect\":{\"removeThreat\":{\"scheme\":{\"bound\":\"swept\"},\"amount\":1}}}}", Depth: 1));
        programs.Add(new("thwartDifferentSchemes(removeThreat(picked,1))",
            "{\"thwartDifferentSchemes\":{\"schemes\":" + Schemes + ",\"power\":{\"thwart\":{\"target\":\"chosen\",\"as\":\"picked\","
            + "\"effect\":{\"removeThreat\":{\"scheme\":{\"bound\":\"picked\"},\"amount\":1}}}}}}", Depth: 1));
        return programs;
    }

    /// <summary>The number a program's name states: its count, its total, or its amount.</summary>
    internal static int Stated(SoundnessProgram program) =>
        program.Name.Where(char.IsAsciiDigit).Select(digit => digit - '0').First();

    /// <summary>Whether the program can be initiated on a dealt scene: something it can be aimed at is there.</summary>
    internal static bool Aimed(SoundnessProgram program, World world) =>
        program.Name.StartsWith("attack", StringComparison.Ordinal)
            ? BasicPowers.Attackable(world, world.Facts, 0).Count > 0
            : Removable(world).Count > 0;

    // The schemes a thwart can be made against that hold threat (rr:thwart.1.1).
    private static IReadOnlyList<Card> Removable(World world) =>
        [.. BasicPowers.Thwartable(world, world.Facts, 0).Where(scheme => scheme.Tokens.GetValueOrDefault("k_threat") > 0)];

    // Runs the cell's program again from the deal and compares what every enemy and scheme lost.
    private static SoundnessCell Held(SoundnessCell cell)
    {
        if (cell.Outcome != SoundnessOutcome.Ran) return cell;
        var runner = new AbilityRunner(SoundnessBook.Program(cell.Program.Effect, cost: cell.Program.Cost));
        var scene = SoundnessScenes.Deal(cell.Scene, runner);
        var world = scene.World;
        var (offer, _) = SoundnessProbe.Offer(scene, runner, [], out _);
        if (offer is null) return cell;
        var attackable = BasicPowers.Attackable(world, world.Facts, 0).Select(card => card.ObjectId).ToHashSet();
        var removable = Removable(world).ToDictionary(card => card.ObjectId, card => card.Tokens.GetValueOrDefault("k_threat"));
        var damage = world.Cards.ToDictionary(card => card.ObjectId, card => card.Damage);
        var threat = world.Cards.ToDictionary(card => card.ObjectId, card => card.Tokens.GetValueOrDefault("k_threat"));
        if (!SoundnessProbe.Execute(scene, runner, offer.Value, [])) return cell;
        // The ally whose ability this is takes its own consequential damage, which is no part
        // of what the power does to its targets.
        var dealt = world.Cards.Where(card => card.FaceId != SoundnessBook.Mover && card.Damage != damage[card.ObjectId])
            .ToDictionary(card => card.ObjectId, card => (long)(card.Damage - damage[card.ObjectId]));
        var removed = world.Cards.Where(card => card.Tokens.GetValueOrDefault("k_threat") != threat[card.ObjectId])
            .ToDictionary(card => card.ObjectId, card => threat[card.ObjectId] - card.Tokens.GetValueOrDefault("k_threat"));
        var seen = new Seen(world, Stated(cell.Program), cell.Program.Name, dealt, removed);
        var broken = cell.Program.Name.StartsWith("attack", StringComparison.Ordinal) ? Attack(seen, attackable) : Thwart(seen, removable);
        return cell with { Failures = [.. cell.Failures, .. broken.Select(detail => new SoundnessFailure("names", detail))] };
    }

    private sealed record Seen(World World, int Stated, string Name, Dictionary<int, long> Dealt, Dictionary<int, long> Removed)
    {
        internal bool Divides => Name.Contains("total", StringComparison.Ordinal);

        internal bool Left(IEnumerable<int> cards) => cards.Any(id => !DeckTypes.IsInPlay(World.Cards[id].Area.Type));
    }

    private static IEnumerable<string> Attack(Seen seen, HashSet<int> attackable)
    {
        if (seen.Removed.Count != 0) yield return "an attack removed threat";
        if (!seen.Dealt.Keys.All(attackable.Contains)) yield return "an attack damaged a card that could not be attacked";
        // A defeated recipient leaves play and its damage with it, so a division is counted
        // only where every recipient stayed.
        if (seen.Divides)
        {
            if (seen.Dealt.Values.Sum() != seen.Stated && !seen.Left(attackable))
                yield return $"{seen.Dealt.Values.Sum()} damage was dealt where {seen.Stated} is divided";
            yield break;
        }
        int counted = Math.Min(seen.Stated, attackable.Count);
        if (seen.Dealt.Values.Any(amount => amount != 1)) yield return "a counted target was dealt its damage more than once";
        if (seen.Dealt.Count != counted) yield return $"{seen.Dealt.Count} enemies were damaged where {counted} are counted";
    }

    private static IEnumerable<string> Thwart(Seen seen, Dictionary<int, long> removable)
    {
        if (seen.Dealt.Count != 0) yield return "a thwart dealt damage";
        if (!seen.Removed.Keys.All(removable.ContainsKey)) yield return "a thwart removed threat from a scheme it could not be made against";
        if (seen.Divides)
        {
            long divided = Math.Min(seen.Stated, removable.Values.Sum());
            if (seen.Removed.Values.Sum() != divided && !seen.Left(removable.Keys))
                yield return $"{seen.Removed.Values.Sum()} threat left where {divided} is divided";
            yield break;
        }
        int thwarted = seen.Name.StartsWith("thwartDifferentSchemes", StringComparison.Ordinal) ? Math.Min(2, removable.Count) : removable.Count;
        if (seen.Removed.Count != thwarted || seen.Removed.Values.Any(amount => amount != 1))
            yield return $"{seen.Removed.Count} schemes lost threat where {thwarted} are thwarted for 1 each";
    }
}
