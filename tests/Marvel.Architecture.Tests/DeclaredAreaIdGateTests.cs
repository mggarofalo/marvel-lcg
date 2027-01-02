using System.Text.Json;
using Marvel.Tests;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Marvel.Architecture.Tests;

/// <summary>Holds the engine and its clients to naming no declared area: an id is setup data.</summary>
/// <remarks>
/// <c>datasets/setup/setup.json</c> declares each out-of-play place a rules insert defines, and
/// a card row names one by its id. What a place does is decided by its declared facts, so source
/// that spelt an id would be a scenario word kept in a string instead of an enum. This gate is
/// the engine's choice; <c>docs/places.md</c>, "Declared areas", states it.
/// </remarks>
public sealed class DeclaredAreaIdGateTests
{
    [Fact]
    public void NoSourceFileSpellsADeclaredAreaId()
    {
        string[] ids = DeclaredIds(File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")));
        Assert.NotEmpty(ids);
        string source = RepositoryPaths.Repository("src");
        string[] sites = Directory.EnumerateFiles(source, "*.*", SearchOption.AllDirectories)
            .Where(path => Path.GetExtension(path) is ".cs" or ".gd")
            .Where(path => !Path.GetRelativePath(source, path).Split(Path.DirectorySeparatorChar)
                .Any(part => part is "bin" or "obj" or ".godot"))
            .Order(StringComparer.Ordinal)
            .SelectMany(path => Sites(path, File.ReadAllText(path), ids))
            .ToArray();

        Assert.True(sites.Length == 0,
            "A declared area's id belongs in datasets/setup/setup.json and the rows that name it, not in source:"
            + Environment.NewLine + string.Join(Environment.NewLine, sites));
    }

    [Theory]
    [InlineData("A.cs", "class A { string Id => \"side_scheme_deck\"; }", 1)]
    [InlineData("A.cs", "class A { string Zone => $\"DeclaredDeck:{\"x\"}side_scheme_deck\"; }", 1)]
    [InlineData("A.cs", "class A { string Raw => \"\"\"{\"area\": \"side_scheme_deck\"}\"\"\"; }", 1)]
    [InlineData("A.cs", "class A { /* side_scheme_deck */ string SideSchemeDeck => \"side-scheme deck\"; }", 0)]
    [InlineData("a.gd", "var zone = \"DeclaredDeck:side_scheme_deck\"", 1)]
    [InlineData("a.gd", "var zone = \"DeclaredDeck\"", 0)]
    public void ASpelledIdIsFoundInALiteralAndNowhereElse(string path, string source, int found)
    {
        Assert.Equal(found, Sites(path, source, ["side_scheme_deck"]).Count());
    }

    [Fact]
    public void ADecksDiscardPileIdIsHeldToo()
    {
        Assert.Equal(["a_deck", "a_pile", "b_pile"], DeclaredIds("""
            {"areas": {"a_deck": {"discard_pile": {"id": "a_pile"}}, "b_pile": {}}}
            """));
    }

    /// <summary>Every id the setup dataset declares: each area's, then its discard pile's.</summary>
    internal static string[] DeclaredIds(string setup)
    {
        using var document = JsonDocument.Parse(setup);
        return document.RootElement.TryGetProperty("areas", out var areas)
            ? [.. areas.EnumerateObject().SelectMany(area =>
                area.Value.TryGetProperty("discard_pile", out var pile)
                    ? new[] { area.Name, pile.GetProperty("id").GetString()! }
                    : [area.Name])]
            : [];
    }

    /// <summary>Each place a source file spells one of the ids: a C# string literal, or any line of a script.</summary>
    internal static IEnumerable<string> Sites(string path, string source, IReadOnlyCollection<string> ids) =>
        Path.GetExtension(path) == ".cs"
            ? CSharpSyntaxTree.ParseText(source).GetRoot().DescendantTokens()
                .Where(token => token.IsKind(SyntaxKind.StringLiteralToken)
                    || token.IsKind(SyntaxKind.InterpolatedStringTextToken)
                    || token.IsKind(SyntaxKind.Utf8StringLiteralToken)
                    || token.IsKind(SyntaxKind.SingleLineRawStringLiteralToken)
                    || token.IsKind(SyntaxKind.MultiLineRawStringLiteralToken))
                .Where(token => ids.Any(id => token.ValueText.Contains(id, StringComparison.Ordinal)))
                .Select(token => $"{path}:{token.GetLocation().GetLineSpan().StartLinePosition.Line + 1}: {token.ValueText}")
            : source.Split('\n')
                .Select((line, index) => (line, index))
                .Where(item => ids.Any(id => item.line.Contains(id, StringComparison.Ordinal)))
                .Select(item => $"{path}:{item.index + 1}: {item.line.Trim()}");
}
