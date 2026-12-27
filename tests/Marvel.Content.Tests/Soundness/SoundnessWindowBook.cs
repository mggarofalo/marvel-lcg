using Marvel.Cards.Dsl;
using Marvel.Rules.Timing;

namespace Marvel.Content.Tests.Soundness;

/// <summary>The shipped program with one generated window ability and a witness to its window.</summary>
/// <remarks>
/// <para>
/// A window nobody has an ability in closes without a prompt (<c>Offering</c>), so a trigger
/// that is rightly not offered would leave nothing to observe. The witness is an optional
/// ability with the same triggering condition and window and no role, on both faces of the
/// identity, which stays in play. The game stops at the witness's offer, and there the
/// harness reads whether the generated ability is offered beside it. The witness is never
/// taken. That device is ours.
/// </para>
/// <para>
/// The generated ability replaces the abilities of the card that bears it, and the witness
/// replaces the identity's, as the mover's Action does in <see cref="SoundnessBook"/>.
/// </para>
/// </remarks>
internal static class SoundnessWindowBook
{
    /// <summary>The ability is on the mover, Black Cat.</summary>
    internal const string OnMover = "mover";

    /// <summary>The ability is on both faces of the identity, which no scene removes from play.</summary>
    internal const string OnIdentity = "identity";

    /// <summary>Spider-Man and Peter Parker.</summary>
    internal static readonly string[] IdentityFaces = ["01001a", "01001b"];

    private const string WitnessEffect = "{\"placeCounters\":{\"card\":\"you\",\"counter\":\"witness\",\"count\":1}}";

    /// <summary>The program, or the same book without the generated ability when <paramref name="withProgram"/> is false.</summary>
    /// <exception cref="AbilityException">The loader refuses the program.</exception>
    internal static AbilityProgram Program(SoundnessWindowProgram program, bool withProgram = true)
    {
        string witness = Ability(program.Event, WitnessTiming(program), "", WitnessEffect);
        var own = new List<string>();
        if (program.Prelude is { } prelude) own.Add(Ability(program.Event, AbilityType.Interrupt, "", prelude));
        if (withProgram)
        {
            own.Add(Ability(program.Event, program.Timing,
                string.Concat(program.Roles.Select(role => ",\"" + role.Name + "\":" + role.Json)), program.Program.Effect));
        }
        bool onIdentity = program.Bearer == OnIdentity;
        var cards = IdentityFaces.Select(face => Card(face, onIdentity ? [witness, .. own] : [witness])).ToList();
        if (!onIdentity && own.Count > 0) cards.Add(Card(SoundnessBook.Mover, own));
        return SoundnessBook.Join("{\"cards\":[" + string.Join(",", cards) + "]}", [.. IdentityFaces, SoundnessBook.Mover]);
    }

    /// <summary>The witness's timing: the optional ability of the program's window.</summary>
    internal static AbilityType WitnessTiming(SoundnessWindowProgram program) =>
        program.Kind == WindowKind.Interrupt ? AbilityType.Interrupt : AbilityType.Response;

    private static string Card(string face, IEnumerable<string> abilities) =>
        "{\"card\":\"" + face + "\",\"abilities\":[" + string.Join(",", abilities) + "]}";

    private static string Ability(string condition, AbilityType timing, string roles, string effect) =>
        "{\"trigger\":{\"event\":\"" + condition + "\",\"timing\":\"" + timing + "\"" + roles + "},\"effect\":" + effect + "}";
}
