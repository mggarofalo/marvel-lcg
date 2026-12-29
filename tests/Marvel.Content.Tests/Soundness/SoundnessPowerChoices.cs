using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Attacks and thwarts whose effect chooses a card for a later sentence.</summary>
/// <remarks>
/// rr:ability.4: an ability's sentences resolve in order, so the card a later sentence acts on is
/// chosen on the board the earlier ones left. Each program is one power: an attack that damages
/// its enemy and then another enemy, an attack with no target that damages each minion and then
/// an enemy, and a thwart that removes threat from its scheme and then from a different scheme,
/// once as a sequence and once after <c>then</c>. The scenes are the deal, <c>guarded</c>
/// (rr:guard.1), <c>crisis</c> (rr:crisis-icon.1) and <c>threatened</c>.
/// <para>
/// Beside the shared properties each cell that ran is held to <c>chosen</c>: an attack removes no
/// threat and a thwart deals no damage, and while every card the power could be aimed at when it
/// began is still in play, nothing outside those cards was touched, no card was acted on more
/// often than the power's sentences name it, and as many were acted on as the sentences name or
/// as there were. A card leaving play changes what the later sentence may choose, so those cells
/// are held to the shared properties alone.
/// </para>
/// Which amounts and scenes are drawn is our choice.
/// </remarks>
internal static class SoundnessPowerChoices
{
    internal static readonly string[] Scenes = SoundnessPowerNames.Scenes;

    private const string Enemies = "{\"select\":{\"kind\":[\"villain\",\"minion\"]}}";
    private const string OtherEnemies = "{\"select\":{\"kind\":[\"villain\",\"minion\"],\"except\":{\"bound\":\"first\"}}}";
    private const string Schemes = "{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"]}}";
    private const string OtherSchemes = "{\"select\":{\"kind\":[\"mainScheme\",\"sideScheme\"],\"except\":{\"bound\":\"first\"}}}";
    private const string Deal = "{\"dealDamage\":{\"cards\":\"chosen\",\"amount\":1}}";
    private const string Remove = "{\"removeThreat\":{\"scheme\":\"chosen\",\"amount\":1}}";

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Probed = new(() =>
        [.. Programs().SelectMany(program => SoundnessProbe.Run(program, Scenes)).Select(Held)]);

    /// <summary>Every cell of the family.</summary>
    internal static IReadOnlyList<SoundnessCell> Cells => Probed.Value;

    internal static IReadOnlyList<SoundnessProgram> Programs() =>
    [
        new("attack(chosen;another enemy)",
            "{\"chooseCard\":{\"from\":" + Enemies + ",\"as\":\"first\",\"effect\":{\"attack\":{\"target\":\"chosen\",\"effect\":{\"seq\":["
            + Deal + ",{\"chooseCard\":{\"from\":" + OtherEnemies + ",\"effect\":" + Deal + "}}]}}}}}", Depth: 2),
        new("attack(each minion;an enemy)",
            "{\"attack\":{\"effect\":{\"seq\":[{\"dealDamage\":{\"cards\":{\"select\":{\"kind\":\"minion\"}},\"amount\":1}},"
            + "{\"chooseCard\":{\"from\":" + Enemies + ",\"effect\":" + Deal + "}}]}}}", Depth: 2),
        new("thwart(chosen;a different scheme)",
            "{\"chooseCard\":{\"from\":" + Schemes + ",\"as\":\"first\",\"effect\":{\"thwart\":{\"target\":\"chosen\",\"effect\":{\"seq\":["
            + Remove + ",{\"chooseCard\":{\"from\":" + OtherSchemes + ",\"effect\":" + Remove + "}}]}}}}}", Depth: 2),
        new("thwart(chosen;then a different scheme)",
            "{\"chooseCard\":{\"from\":" + Schemes + ",\"as\":\"first\",\"effect\":{\"thwart\":{\"target\":\"chosen\",\"effect\":{\"then\":{\"effect\":"
            + Remove + ",\"then\":{\"chooseCard\":{\"from\":" + OtherSchemes + ",\"effect\":" + Remove + "}}}}}}}}", Depth: 2),
    ];

    /// <summary>Whether the program can be initiated on a dealt scene: something it can be aimed at is there.</summary>
    internal static bool Aimed(SoundnessProgram program, World world) => SoundnessPowerNames.Aimed(program, world);

    // Runs the cell's program again from the deal and compares what every enemy and scheme lost.
    private static SoundnessCell Held(SoundnessCell cell)
    {
        if (cell.Outcome != SoundnessOutcome.Ran) return cell;
        var runner = new AbilityRunner(SoundnessBook.Program(cell.Program.Effect, cost: cell.Program.Cost));
        var scene = SoundnessScenes.Deal(cell.Scene, runner);
        var world = scene.World;
        var (offer, _) = SoundnessProbe.Offer(scene, runner, [], out _);
        if (offer is null) return cell;
        bool attack = cell.Program.Name.StartsWith("attack", StringComparison.Ordinal);
        var aimed = (attack ? BasicPowers.Attackable(world, world.Facts, 0) : SoundnessPowerNames.Removable(world)).ToList();
        int minions = aimed.Count(card => world.Facts.Kind(card.FaceId) == CardKind.Minion);
        var damage = world.Cards.ToDictionary(card => card.ObjectId, card => card.Damage);
        var threat = world.Cards.ToDictionary(card => card.ObjectId, card => card.Tokens.GetValueOrDefault("k_threat"));
        if (!SoundnessProbe.Execute(scene, runner, offer.Value, [])) return cell;
        // The ally whose ability this is takes its own consequential damage, which is no part
        // of what the power does to its targets.
        var dealt = world.Cards.Where(card => card.FaceId != SoundnessBook.Mover && card.Damage != damage[card.ObjectId])
            .ToDictionary(card => card.ObjectId, card => (long)(card.Damage - damage[card.ObjectId]));
        var removed = world.Cards.Where(card => card.Tokens.GetValueOrDefault("k_threat") != threat[card.ObjectId])
            .ToDictionary(card => card.ObjectId, card => threat[card.ObjectId] - card.Tokens.GetValueOrDefault("k_threat"));
        bool splash = cell.Program.Name.Contains("each minion", StringComparison.Ordinal);
        var broken = Broken(attack, splash, minions, aimed, attack ? dealt : removed, attack ? removed : dealt);
        return cell with { Failures = [.. cell.Failures, .. broken.Select(detail => new SoundnessFailure("chosen", detail))] };
    }

    private static IEnumerable<string> Broken(bool attack, bool splash, int minions, List<Card> aimed,
        Dictionary<int, long> acted, Dictionary<int, long> other)
    {
        string power = attack ? "an attack" : "a thwart";
        if (other.Count != 0) yield return attack ? "an attack removed threat" : "a thwart dealt damage";
        if (aimed.Any(card => !DeckTypes.IsInPlay(card.Area.Type))) yield break;
        var ids = aimed.Select(card => card.ObjectId).ToHashSet();
        if (!acted.Keys.All(ids.Contains)) yield return $"{power} acted on a card it could not be aimed at";
        foreach (string detail in splash ? Splashed(minions, aimed.Count, acted) : Named(power, aimed.Count, acted)) yield return detail;
    }

    // Each minion once, and one enemy once more.
    private static IEnumerable<string> Splashed(int minions, int aimed, Dictionary<int, long> acted)
    {
        long total = minions + Math.Min(1, aimed);
        if (acted.Values.Sum() != total) yield return $"{acted.Values.Sum()} damage was dealt where {total} is named";
        if (acted.Values.Any(amount => amount > 2)) yield return "an enemy was dealt damage more than twice";
    }

    private static IEnumerable<string> Named(string power, int aimed, Dictionary<int, long> acted)
    {
        int named = Math.Min(2, aimed);
        if (acted.Values.Any(amount => amount != 1)) yield return $"{power} acted on its first card again where another is named";
        if (acted.Count != named) yield return $"{acted.Count} cards were acted on where {named} are named";
    }
}
