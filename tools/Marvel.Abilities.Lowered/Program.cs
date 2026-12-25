using System.Text;
using Marvel.Tests;

namespace Marvel.Abilities.Lowered;

/// <summary>
/// Records, and prints, what each face of the ability book lowers to.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why this exists.</b> A rewrite of ability rows or of lowering should
/// leave every face it did not mean to touch lowering to the same program.
/// <c>LoweredAbilityTests</c> compares the shipped book against the digests
/// this tool writes, and names each face that differs; this tool records a
/// new baseline once a difference is intended, and prints the canonical text
/// so the difference can be read.
/// </para>
/// <para>
/// Run by hand and on no path a game takes. Its only input is
/// <c>datasets/abilities/abilities.json</c>, lowered exactly as the engine
/// lowers it.
/// </para>
/// </remarks>
internal static class Program
{
    private static int Main(string[] args) =>
        (args.Length == 0 ? "" : args[0]) switch
        {
            "write" => Write(),
            "dump" => Dump(args[1..]),
            _ => Usage(),
        };

    private static int Usage()
    {
        Console.Error.WriteLine(
            """
            Records and prints what each ability face lowers to.

              write           record the current digests in tests/Marvel.Content.Tests/Cards/lowered-abilities.digest
              dump [face...]  print the canonical lowered text of every face, or of the faces named
            """);
        return 2;
    }

    private static int Write()
    {
        var digests = LoweredFaces.Digests(Shipped());
        File.WriteAllText(DigestFile.Path, DigestFile.Format(digests), new UTF8Encoding(false));
        Console.Error.WriteLine($"wrote {digests.Count} face digests to {DigestFile.Path}");
        return 0;
    }

    private static int Dump(string[] faces)
    {
        var texts = LoweredFaces.Texts(Shipped());
        var unknown = faces.Where(face => !texts.ContainsKey(face)).ToList();
        if (unknown.Count > 0)
        {
            Console.Error.WriteLine($"no lowered face: {string.Join(' ', unknown)}");
            return 1;
        }

        var output = new StringBuilder();
        foreach (var (face, text) in texts.Where(pair => faces.Length == 0 || faces.Contains(pair.Key)))
        {
            output.Append(text).Append('\n');
        }

        Console.Out.Write(output.ToString());
        return 0;
    }

    private static Marvel.Cards.Dsl.AbilityProgram Shipped() =>
        LoweredFaces.Lower(File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")));
}
