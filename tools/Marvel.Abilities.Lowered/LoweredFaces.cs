using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using Marvel.Cards.Dsl;

namespace Marvel.Abilities.Lowered;

/// <summary>
/// The canonical text of what each printed face lowers to, and its digest.
/// </summary>
/// <remarks>
/// <para>
/// A face's text holds everything the lowered program keeps by face: whether
/// it is authored or placement-only, its setup controller, its attachment
/// relation, counter pool, scheme destination and hand resource form, then
/// each compiled ability in authored order. The program's effect index and
/// temporary profiles are not written, because both are built from the
/// compiled abilities that are.
/// </para>
/// <para>
/// The digest is the first 16 hexadecimal digits of the SHA-256 of a face's
/// UTF-8 text. That length is an engine choice: it detects a changed face as
/// surely as the full hash for any book this repository will hold, at a
/// quarter of the size, and the file it lives in is never used as an identity.
/// </para>
/// </remarks>
internal static class LoweredFaces
{
    private const int DigestLength = 16;

    /// <summary>Lowers an ability file's text, exactly as the engine does.</summary>
    public static AbilityProgram Lower(string abilities) =>
        AbilityLowering.Book(AbilityCatalog.Parse(abilities));

    /// <summary>The canonical text of every face the program knows, by face id.</summary>
    public static ImmutableSortedDictionary<string, string> Texts(AbilityProgram program)
    {
        ArgumentNullException.ThrowIfNull(program);
        var faces = program.Authored
            .Concat(program.PlacementOnly)
            .Concat(program.ControlledByFirstPlayer)
            .Concat(program.Abilities.Select(ability => ability.Card))
            .Concat(program.AttachTo.Keys)
            .Concat(program.CounterPools.Keys)
            .Concat(program.SchemeDestinations.Keys)
            .Concat(program.HandResourceForms.Keys)
            .ToImmutableSortedSet(StringComparer.Ordinal);
        return faces.ToImmutableSortedDictionary(
            face => face, face => Text(program, face), StringComparer.Ordinal);
    }

    /// <summary>The digest of every face the program knows, by face id.</summary>
    public static ImmutableSortedDictionary<string, string> Digests(AbilityProgram program) =>
        Texts(program).ToImmutableSortedDictionary(
            pair => pair.Key, pair => Digest(pair.Value), StringComparer.Ordinal);

    /// <summary>The digest of one face's canonical text.</summary>
    public static string Digest(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..DigestLength].ToLowerInvariant();

    private static string Text(AbilityProgram program, string face)
    {
        var text = new StringBuilder();
        text.Append("face ").Append(face).Append('\n');
        Member(text, "authored", program.Authored.Contains(face));
        Member(text, "placementOnly", program.PlacementOnly.Contains(face));
        Member(text, "controlledByFirstPlayer", program.ControlledByFirstPlayer.Contains(face));
        Member(text, "attachTo", program.AttachTo.GetValueOrDefault(face));
        Member(text, "counterPool", program.CounterPools.GetValueOrDefault(face));
        Member(text, "schemeDestination", program.SchemeDestinations.TryGetValue(face, out var destination) ? destination : null);
        Member(text, "handResourceForm", program.HandResourceForms.GetValueOrDefault(face));
        var abilities = program.On(face);
        for (int index = 0; index < abilities.Length; index++)
        {
            Member(text, $"ability {index}", abilities[index]);
        }

        return text.ToString();
    }

    private static void Member(StringBuilder text, string name, object? value) =>
        text.Append(name).Append(": ").Append(CanonicalTree.Write(value)).Append('\n');
}
