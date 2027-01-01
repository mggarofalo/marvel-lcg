using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Marvel.Architecture.Tests;

/// <summary>The vocabulary gate sees every way a word is matched, and fails with what to do.</summary>
public sealed class DslVocabularyGateMechanismTests
{
    private const string Lowering = """
        enum Color { Red, Green }
        static class Lower
        {
            static int Read(string kind, Color color) => kind switch
            {
                "alpha" => 1,
                Names.Beta => 2,
                $"{Names.Beta}Gamma" => 3,
                _ when System.Enum.TryParse<Color>(kind, out var parsed) => (int)parsed,
                _ when kind == color.ToString() => 4,
                _ => throw new System.ArgumentException("not a supported word", "eachTime/effect"),
            };
        }
        """;

    private const string Elsewhere = """
        static class Names { internal const string Beta = "beta"; const string Unused = "delta"; }
        """;

    private static readonly DslVocabularyCeilings Open = new(Legacy: 1, Instructions: 1, Ours: 0, Structure: 0);

    [Fact]
    public void InventoryReadsConstantsFromAnywhereAndEnumsParsedOrPrintedByName()
    {
        CSharpCompilation compilation = Compile(("/src/Marvel.Cards/Dsl/Lower.cs", Lowering),
            ("/src/Marvel.Rules/Names.cs", Elsewhere));

        Assert.Equal(["Green", "Red", "alpha", "beta", "betaGamma"],
            DslVocabularyInventory.Words(compilation, IsLowering));
        Assert.Empty(DslVocabularyInventory.Escapes(compilation, IsLowering));
    }

    [Theory]
    [InlineData("static bool M(string a, string b) => a == b;", "Lower.cs: a == b")]
    [InlineData("static bool M(string a, string b) => a.StartsWith(b);", "Lower.cs: a.StartsWith(b)")]
    [InlineData("static bool M(string a, string b) => string.Equals(a, b);", "Lower.cs: string.Equals(a, b)")]
    [InlineData("static bool M(string a, string b) => a.Equals(b, System.StringComparison.Ordinal);",
        "Lower.cs: a.Equals(b, System.StringComparison.Ordinal)")]
    [InlineData("static bool M(string a, string b) => a.StartsWith(b, System.StringComparison.Ordinal);",
        "Lower.cs: a.StartsWith(b, System.StringComparison.Ordinal)")]
    [InlineData("static bool M(string a, string b) => string.Equals(a, b, System.StringComparison.Ordinal);",
        "Lower.cs: string.Equals(a, b, System.StringComparison.Ordinal)")]
    [InlineData("static object M(string a) => System.Enum.Parse(typeof(System.DayOfWeek), a);",
        "Lower.cs: System.Enum.Parse(typeof(System.DayOfWeek), a)")]
    public void ComparisonsWithNoConstantSideAreEscapes(string member, string escape)
    {
        CSharpCompilation compilation = Compile(("/src/Marvel.Cards/Dsl/Lower.cs", $"static class C {{ {member} }}"));

        Assert.Equal([escape], DslVocabularyInventory.Escapes(compilation, IsLowering));
    }

    [Fact]
    public void ComparisonsWithAConstantSideAreSeen()
    {
        CSharpCompilation compilation = Compile(("/src/Marvel.Cards/Dsl/Lower.cs",
            "static class C { static bool M(string a, int b) => a == \"x\" || b == 2 || a.Equals(\"y\"); }"));

        Assert.Empty(DslVocabularyInventory.Escapes(compilation, IsLowering));
        Assert.Equal(["x", "y"], DslVocabularyInventory.Words(compilation, IsLowering));
    }

    [Fact]
    public void AReviewedLedgerThatMatchesPasses()
    {
        Assert.Empty(Failures(["kernel heal effect rr:heal Healing removes damage.", "legacy old", "instruction Fixed"],
            ["heal", "old"], ["Fixed"]));
    }

    [Fact]
    public void AKernelWordTheEngineChoseCitesOursUnderItsOwnCeiling()
    {
        var one = new DslVocabularyCeilings(Legacy: 1, Instructions: 1, Ours: 1, Structure: 0);
        Assert.Empty(Failures(["kernel use effect ours A macro use.", "legacy old", "instruction Fixed"],
            ["use", "old"], ["Fixed"], one));
        Assert.Equal(["2 kernel words citing 'ours', and the ceiling is 1. It may only go down: express the "
                + "behaviour with kernel words in card data instead."],
            Failures(["kernel use effect ours A macro use.", "kernel body effect ours A macro body.", "legacy old", "instruction Fixed"],
                ["use", "body", "old"], ["Fixed"], one));
        Assert.Contains(Failures(["kernel use effect ours", "legacy old", "instruction Fixed"], ["use", "old"], ["Fixed"], one),
            failure => failure.Contains("'kernel use effect ours' is not", StringComparison.Ordinal));
    }

    [Fact]
    public void AStructureWordNamesItsHomeAndHasItsOwnCeiling()
    {
        var one = new DslVocabularyCeilings(Legacy: 1, Instructions: 1, Ours: 0, Structure: 1);
        Assert.Empty(Failures(["structure amount effect The quantity slot of heal.", "legacy old", "instruction Fixed"],
            ["amount", "old"], ["Fixed"], one));
        Assert.Equal(["2 structure words, and the ceiling is 1. It may only go down: express the behaviour with "
                + "kernel words in card data instead."],
            Failures(["structure amount effect The quantity slot.", "structure abilities row A row's abilities.",
                "legacy old", "instruction Fixed"], ["amount", "abilities", "old"], ["Fixed"], one));
        Assert.Equal(["0 structure words, below the ceiling of 1. Lower the ceiling to 0 in DslVocabularyGateTests, "
                + "so it cannot grow back."],
            Failures(["legacy old", "instruction Fixed"], ["old"], ["Fixed"], one));
    }

    [Fact]
    public void AValueIsAKernelSortWithARuleAndNotAHomeForAStructureWord()
    {
        var one = new DslVocabularyCeilings(Legacy: 1, Instructions: 1, Ours: 0, Structure: 1);
        Assert.Empty(Failures(["kernel tough value rr:heal A status card type.", "legacy old", "instruction Fixed"],
            ["tough", "old"], ["Fixed"], one with { Structure = 0 }));
        Assert.Contains(Failures(["structure tough value A slot of a value.", "legacy old", "instruction Fixed"],
                ["tough", "old"], ["Fixed"], one),
            failure => failure.Contains("'structure tough value A slot of a value.' is not", StringComparison.Ordinal));
    }

    [Fact]
    public void AFieldIsAKernelSortWithARuleAndNotAHomeForAStructureWord()
    {
        var one = new DslVocabularyCeilings(Legacy: 1, Instructions: 1, Ours: 0, Structure: 1);
        Assert.Empty(Failures(["kernel often field rr:heal A printed limit.", "legacy old", "instruction Fixed"],
            ["often", "old"], ["Fixed"], one with { Structure = 0 }));
        Assert.Contains(Failures(["structure often field A slot of a field.", "legacy old", "instruction Fixed"],
                ["often", "old"], ["Fixed"], one),
            failure => failure.Contains("'structure often field A slot of a field.' is not", StringComparison.Ordinal));
    }

    [Fact]
    public void AStructureWordTheLoweringNoLongerMatchesMustBeDeleted()
    {
        var one = new DslVocabularyCeilings(Legacy: 1, Instructions: 1, Ours: 0, Structure: 1);
        Assert.Equal(["'amount' is no longer a word the lowering matches. Delete its line from "
                + "tests/Marvel.Architecture.Tests/dsl-vocabulary.txt."],
            Failures(["structure amount effect The quantity slot.", "legacy old", "instruction Fixed"],
                ["old"], ["Fixed"], one));
    }

    [Fact]
    public void ANewWordFailsAndSaysHowToAddIt()
    {
        string failure = Assert.Single(Failures(["legacy old", "instruction Fixed"], ["old", "fresh"], ["Fixed"]));

        Assert.StartsWith("'fresh' is a new card DSL word.", failure, StringComparison.Ordinal);
        Assert.Contains("add 'kernel fresh <sort> <rr:|pack: rule id> <one-line justification>'", failure,
            StringComparison.Ordinal);
        Assert.Contains("add 'structure fresh <envelope or sort> <one-line justification>'", failure,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AWordTheLoweringNoLongerMatchesMustBeDeleted()
    {
        Assert.Equal(["'old' is no longer a word the lowering matches. Delete its line from "
                + "tests/Marvel.Architecture.Tests/dsl-vocabulary.txt."],
            Failures(["legacy old", "instruction Fixed"], [], ["Fixed"]));
    }

    [Theory]
    [InlineData("kernel heal effect rr:no-such-rule Healing removes damage.")]
    [InlineData("kernel heal effect ruling:heal Healing removes damage.")]
    public void AKernelWordMustCiteARuleThatExists(string line)
    {
        string failure = Assert.Single(Failures([line, "legacy old", "instruction Fixed"], ["heal", "old"], ["Fixed"]));

        Assert.StartsWith("kernel 'heal' cites", failure, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("kernel heal effect rr:heal")]
    [InlineData("kernel heal rr:heal Healing removes damage.")]
    [InlineData("kernel heal spell rr:heal Healing removes damage.")]
    [InlineData("legacy heal rr:heal")]
    [InlineData("legacy old")]
    [InlineData("kernel old effect rr:heal Duplicates a legacy word.")]
    [InlineData("structure old row Duplicates a legacy word.")]
    [InlineData("structure amount effect")]
    [InlineData("structure amount envelope The quantity slot.")]
    [InlineData("insruction Fixed")]
    public void AMalformedOrRepeatedLineFails(string line)
    {
        string[] failures = Failures(["legacy old", line, "instruction Fixed"], ["old"], ["Fixed"]);

        Assert.Contains(failures, failure => failure.Contains($"'{line}' is not", StringComparison.Ordinal));
    }

    [Fact]
    public void LegacyWordsMayNotGrowPastTheirCeiling()
    {
        string[] failures = Failures(["legacy old", "legacy older", "instruction Fixed"], ["old", "older"], ["Fixed"]);

        Assert.Equal(["2 legacy words, and the ceiling is 1. It may only go down: express the behaviour with "
            + "kernel words in card data instead."], failures);
    }

    [Fact]
    public void FixedInstructionsMayOnlyGoAway()
    {
        Assert.Equal(["AbilityFixedInstruction.Added is new. Fixed instructions may only go away: compose the "
                + "effect from kernel words instead."],
            Failures(["legacy old", "instruction Fixed"], ["old"], ["Fixed", "Added"]));
        Assert.Equal(["2 instruction members, and the ceiling is 1. It may only go down: express the behaviour "
                + "with kernel words in card data instead."],
            Failures(["legacy old", "instruction Fixed", "instruction Added"], ["old"], ["Fixed", "Added"]));
        Assert.Equal(["AbilityFixedInstruction.Fixed is gone. Delete 'instruction Fixed' from "
                + "tests/Marvel.Architecture.Tests/dsl-vocabulary.txt."],
            Failures(["legacy old", "instruction Fixed"], ["old"], []));
    }

    [Fact]
    public void CardCodeLiteralsAreWholeStringsOfFiveDigitsAndAnOptionalFace()
    {
        const string source = """
            class C { string[] codes = ["01001a", "11009", "01001A", $"12345b", "1234", "123456", "01001ab", "code 01001"]; }
            """;

        Assert.Equal(["C.cs:1: 01001a", "C.cs:1: 11009", "C.cs:1: 01001A", "C.cs:1: 12345b"],
            DslVocabularyGateTests.CardCodeSites("C.cs", source));
    }

    private static string[] Failures(
        string[] ledger, string[] words, string[] instructions, DslVocabularyCeilings? ceilings = null) =>
        DslVocabularyGate.Failures(DslVocabularyLedger.Parse(ledger), words.ToHashSet(StringComparer.Ordinal),
            instructions.ToHashSet(StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal) { "rr:heal" },
            ceilings ?? Open);

    private static bool IsLowering(string path) => path.Contains("/Dsl/", StringComparison.Ordinal);

    private static CSharpCompilation Compile(params (string Path, string Source)[] files)
    {
        CSharpCompilation compilation = CSharpCompilation.Create("DslVocabularySubject",
            files.Select(file => CSharpSyntaxTree.ParseText(file.Source,
                new CSharpParseOptions(LanguageVersion.Latest), file.Path)),
            PresentationSourceCompilation.References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.Empty(compilation.GetDiagnostics().Where(item => item.Severity == DiagnosticSeverity.Error));
        return compilation;
    }
}
