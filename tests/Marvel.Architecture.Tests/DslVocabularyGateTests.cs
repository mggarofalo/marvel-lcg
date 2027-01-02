using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Marvel.Tests;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Marvel.Architecture.Tests;

/// <summary>Holds the card DSL to a reviewed vocabulary, so single-use words cannot be added.</summary>
/// <remarks>
/// Cards stay data, so that adding one never needs a build; the cost is that
/// a word added for one card regrows the tail. Every word the lowering
/// matches is kernel (a distinct mechanic, with its sort and the rule that
/// makes it one), structure (the shape of a row or an argument slot of a
/// sort, with the envelope or sort it belongs to) or legacy (today's tail,
/// which may only shrink). See
/// docs/card-dsl.md, "The vocabulary gate".
/// </remarks>
public sealed class DslVocabularyGateTests
{
    /// <summary>Our choice: the ceilings are today's counts. Lower them as words are retired.</summary>
    /// <remarks>
    /// The ours ceiling rises only by reviewed exception, for a general mechanic no rule names, and the
    /// structure ceiling only when a kernel word needs a new argument slot or a rule names a part of the
    /// envelope.
    /// </remarks>
    private static readonly DslVocabularyCeilings Ceilings = new(Legacy: 308, Instructions: 35, Ours: 6, Structure: 78);

    private static readonly (string Project, int Ceiling)[] CardCodeCeilings =
        [("Marvel.Rules", 125), ("Marvel.Cards", 0), ("Marvel.Content", 21)];

    private static readonly Regex CardCode = new(@"^\d{5}[A-Za-z]?$", RegexOptions.CultureInvariant);

    private static readonly Lazy<CSharpCompilation> Cards = new(() =>
        PresentationSourceCompilation.Compile(Path.Combine(RepositoryPaths.Root, "src", "Marvel.Cards")));

    [Fact]
    public void EveryLoweringWordIsReviewedAsKernelStructureOrLegacy()
    {
        var ledger = DslVocabularyLedger.Parse(File.ReadAllLines(LedgerPath));
        SortedSet<string> words = DslVocabularyInventory.Words(Cards.Value, IsLowering);
        string[] failures = DslVocabularyGate.Failures(
            ledger, words, FixedInstructions(), Citable(), Ceilings);

        Assert.True(failures.Length == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>Comparisons of two data values, reviewed: neither side is a book word the lowering names.</summary>
    private static readonly string[] ReviewedComparisons =
    [
        // Two card codes from the book, matched to each other.
        "AbilityActivityClassLowering.cs: entry.Key.Card == ability.Card",
        "AbilityBook.cs: string.Equals(ability.Card, card, StringComparison.Ordinal)",
        // The resource types a resource ability generates, matched to the row's own declaration; each is read by name first.
        "AbilityJsonReader.cs: string.Equals( ResourceTypes(effect.Argument, card), printedResources, StringComparison.Ordinal)",
        // Two locations in the expanded book: whether a failure lies inside a macro's use site.
        "AbilityMacroExpansion.cs: path.StartsWith(site, StringComparison.Ordinal)",
        // Expect's callers pass the expected word as a constant, which the inventory reads at the call.
        "AbilityLowering.cs: string.Equals(Text(value, location), expected, StringComparison.Ordinal)",
    ];

    [Fact]
    public void TheLoweringMatchesNoWordTheInventoryCannotSee()
    {
        string[] escapes = DslVocabularyInventory.Escapes(Cards.Value, IsLowering);
        string[] unseen = escapes.Except(ReviewedComparisons, StringComparer.Ordinal).ToArray();
        string[] stale = ReviewedComparisons.Except(escapes, StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0 && stale.Length == 0,
            "The vocabulary gate reads constants and enums parsed by name. Compare a book word with a "
            + "constant, or parse it with Enum.TryParse<T>:" + Environment.NewLine
            + string.Join(Environment.NewLine, unseen)
            + Environment.NewLine + "Reviewed comparisons that no longer exist:" + Environment.NewLine
            + string.Join(Environment.NewLine, stale));
    }

    [Theory]
    [InlineData("Marvel.Rules")]
    [InlineData("Marvel.Cards")]
    [InlineData("Marvel.Content")]
    public void CardCodeLiteralsOnlyGoDown(string project)
    {
        string[] sites = CardCodeSites(Path.Combine(RepositoryPaths.Root, "src", project)).ToArray();
        int ceiling = CardCodeCeilings.Single(item => item.Project == project).Ceiling;
        string[] failures = DslVocabularyGate.Ratchet($"card-code literals in src/{project}", sites.Length, ceiling)
            .Select(failure => failure + " Card codes belong in datasets/, not engine source.")
            .ToArray();

        Assert.True(failures.Length == 0,
            string.Join(Environment.NewLine, failures.Concat(sites)));
    }

    internal static IEnumerable<string> CardCodeSites(string directory) =>
        Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !Path.GetRelativePath(directory, path).Split(Path.DirectorySeparatorChar)
                .Any(part => part is "bin" or "obj"))
            .Order(StringComparer.Ordinal)
            .SelectMany(path => CardCodeSites(path, File.ReadAllText(path)));

    internal static IEnumerable<string> CardCodeSites(string path, string source) =>
        CSharpSyntaxTree.ParseText(source).GetRoot().DescendantTokens()
            .Where(token => token.IsKind(SyntaxKind.StringLiteralToken)
                || token.IsKind(SyntaxKind.InterpolatedStringTextToken)
                || token.IsKind(SyntaxKind.Utf8StringLiteralToken)
                || token.IsKind(SyntaxKind.SingleLineRawStringLiteralToken)
                || token.IsKind(SyntaxKind.MultiLineRawStringLiteralToken))
            .Where(token => CardCode.IsMatch(token.ValueText))
            .Select(token => $"{Path.GetFileName(path)}:"
                + $"{token.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: {token.ValueText}");

    private static string LedgerPath =>
        RepositoryPaths.Repository("tests", "Marvel.Architecture.Tests", "dsl-vocabulary.txt");

    private static bool IsLowering(string path) =>
        path.Replace('\\', '/').Contains("/src/Marvel.Cards/Dsl/", StringComparison.Ordinal);

    private static HashSet<string> FixedInstructions() =>
        typeof(Marvel.Cards.Dsl.AbilityCatalog).Assembly
            .GetType("Marvel.Cards.Dsl.AbilityFixedInstruction", throwOnError: true)!
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => field.Name)
            .ToHashSet(StringComparer.Ordinal);

    private static HashSet<string> Citable()
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (string index in new[]
            { RepositoryPaths.Dataset("rules-reference", "index.json"), RepositoryPaths.Dataset("rules-packs", "index.json") })
        {
            using var document = JsonDocument.Parse(File.ReadAllBytes(index));
            ids.UnionWith(document.RootElement.GetProperty("entries").EnumerateArray()
                .Select(entry => entry.GetProperty("id").GetString()!));
        }
        return ids;
    }
}
