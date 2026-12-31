using Marvel.Cards.Run;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Content.Tests.Soundness;

/// <summary>A card modified for the activity in progress, in an ally's attack, an enemy's attack and an attack made inside each.</summary>
/// <remarks>
/// <para>
/// Each program answers an attack a producer makes. A bare grant modifies the attacker for the
/// attack or the activation the window belongs to. A nested program makes an attack of its own
/// and modifies its bearer inside it, so the grant belongs to the attack inside and the attack
/// around it must not read it (rr:lasting-effects.5: "A lasting effect expires as soon as the
/// timing point specified by its duration is reached").
/// </para>
/// <para>
/// A window whose attack has ended offers no bare grant (rr:lasting-effects.6: "can only be
/// initiated during that time period"). An ally's attack is no activation (rr:activation).
/// </para>
/// Which windows and effects are drawn is our choice.
/// </remarks>
internal static class SoundnessActivityGrants
{
    /// <summary>The scene the family's damage is counted on.</summary>
    internal const string Scene = "dealt";

    private const string Initiated = "WhenAttackInitiated";
    private const string Ends = "WhenAttackEnds";
    private const string Used = "WhenBasicPowerInitiated";

    private static readonly (string Producer, string Event, AbilityType Timing)[] Windows =
    [
        (SoundnessProducers.AllyAttack, Initiated, AbilityType.Interrupt),
        (SoundnessProducers.VillainAttack, Initiated, AbilityType.Interrupt),
        (SoundnessProducers.AllyAttack, Ends, AbilityType.Response),
        (SoundnessProducers.VillainAttack, Ends, AbilityType.Response),
    ];

    // rr:basic-power.1: an ally's basic attack is a use of a basic power; an enemy's attack is not.
    private static readonly string[] Uses = [SoundnessProducers.AllyAttack, SoundnessProducers.VillainAttack];

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Probed = new(() =>
        [.. Programs().SelectMany(SoundnessWindowProbe.Run)]);

    /// <summary>Every cell of the family, on every shared scene.</summary>
    internal static IReadOnlyList<SoundnessCell> Cells => Probed.Value;

    /// <summary>Each window with the attacker modified for the attack, for the activation, and inside an attack of the bearer's own.</summary>
    internal static IReadOnlyList<SoundnessWindowProgram> Programs()
    {
        var programs = new List<SoundnessWindowProgram>();
        foreach (var (producer, condition, timing) in Windows)
        {
            string name = $"{timing}@{condition}/{producer}/{SoundnessWindowBook.OnMover}:";
            foreach (string activity in new[] { "attack", "activation" })
            {
                programs.Add(new(new(name + $"grant(trigger.actor,attack,{activity})", Grant("trigger.actor", activity), Depth: 1),
                    producer, SoundnessWindowBook.OnMover, condition, timing));
            }
            programs.Add(new(new(name + "attack(theVillain,grant(this,attack,attack);dealDamage)",
                    "{\"attack\":{\"target\":\"theVillain\",\"effect\":{\"seq\":[" + Grant("this", "attack")
                    + ",{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":1}}]}}}", Depth: 2),
                producer, SoundnessWindowBook.OnMover, condition, timing));
        }
        foreach (string producer in Uses)
        {
            string name = $"{AbilityType.Interrupt}@{Used}/{producer}/{SoundnessWindowBook.OnMover}:";
            programs.Add(new(new(name + "grant(trigger.actor,basicPower,basicPower)", InUse("trigger.actor"), Depth: 1),
                producer, SoundnessWindowBook.OnMover, Used, AbilityType.Interrupt));
            // "add its matching power": the amount is the user's own power in use, read when the grant is made.
            programs.Add(new(new(name + "grant(trigger.actor,basicPower,modified(trigger.actor,basicPower),basicPower)",
                    "{\"grant\":{\"card\":\"trigger.actor\",\"keyword\":\"basicPower\",\"amount\":{\"measure\":{\"of\": \"trigger.actor\", \"total\": \"basicPower\"}},\"during\":\"basicPower\"}}", Depth: 1),
                producer, SoundnessWindowBook.OnMover, Used, AbilityType.Interrupt));
            // The grant stands in an attack of the bearer's own and still names the use the ability answers.
            programs.Add(new(new(name + "attack(theVillain,grant(trigger.actor,basicPower,basicPower);dealDamage)",
                    "{\"attack\":{\"target\":\"theVillain\",\"effect\":{\"seq\":[" + InUse("trigger.actor")
                    + ",{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":1}}]}}}", Depth: 2),
                producer, SoundnessWindowBook.OnMover, Used, AbilityType.Interrupt));
        }
        return programs;
    }

    /// <summary>Whether the engine must offer the program: its activity is in progress at its window.</summary>
    internal static bool PeriodOpen(SoundnessWindowProgram program) =>
        program.Event == Used ? program.Producer == SoundnessProducers.AllyAttack
        : Nested(program)
        || (program.Event == Initiated
            && (program.Producer == SoundnessProducers.VillainAttack || !program.Program.Name.Contains(",activation)", StringComparison.Ordinal)));

    /// <summary>Whether the program answers a use of a basic power and modifies the power in use.</summary>
    internal static bool AnswersUse(SoundnessWindowProgram program) => program.Event == Used;

    /// <summary>Whether the program makes an attack of its own.</summary>
    internal static bool Nested(SoundnessWindowProgram program) =>
        program.Program.Name.Contains("attack(theVillain", StringComparison.Ordinal);

    /// <summary>What taking the program adds to the damage on the villain and on the identity, against declining it.</summary>
    /// <remarks>
    /// A bare grant adds 1 to what the attacker deals: to the villain when the ally attacks, to
    /// the identity when the villain does. A nested attack deals its own 1 to the villain and
    /// nothing more, whichever attack it was made in.
    /// </remarks>
    internal static (long Villain, long Identity) Expected(SoundnessWindowProgram program) =>
        // The use gets its 1 whether or not the grant stood in an attack made inside it, which deals its own 1.
        // The mover's printed ATK is 1, so its own matching power adds what a written 1 does.
        program.Event == Used ? (Nested(program) ? 2 : 1, 0)
        : Nested(program) || program.Producer == SoundnessProducers.AllyAttack ? (1, 0) : (0, 1);

    /// <summary>Plays the program taken and declined, and reads what taking it added and what it left registered.</summary>
    internal static (long Villain, long Identity, int Bound)? Added(SoundnessWindowProgram program)
    {
        var runner = new AbilityRunner(SoundnessWindowBook.Program(program));
        var taken = new SoundnessWindowRun(Scene, program, runner);
        var declined = new SoundnessWindowRun(Scene, program, runner);
        if (!taken.ToWindow([]) || !taken.Offered || !declined.ToWindow([])) return null;
        if (!taken.Finish(take: true, []) || !declined.Finish(take: false, [])) return null;
        return (Damage(taken.World, DeckType.VillainArea) - Damage(declined.World, DeckType.VillainArea),
            taken.World.Seats[0].IdentityCard.Damage - declined.World.Seats[0].IdentityCard.Damage,
            taken.World.Effects.Registered.Count(effect => effect.Activity is not null));
    }

    private static long Damage(World world, DeckType area) => world.AreaOf(area).Cards[0].Damage;

    private static string InUse(string card) =>
        "{\"grant\":{\"card\":\"" + card + "\",\"keyword\":\"basicPower\",\"amount\":1,\"during\":\"basicPower\"}}";

    private static string Grant(string card, string activity) =>
        "{\"grant\":{\"card\":\"" + card + "\",\"keyword\":\"attack\",\"amount\":1,\"during\":\"" + activity + "\"}}";
}
