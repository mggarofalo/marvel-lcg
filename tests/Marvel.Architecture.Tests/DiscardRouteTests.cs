using Xunit;

namespace Marvel.Architecture.Tests;

/// <summary>
/// A card in play reaches a discard pile by one route, and the callers of that
/// route are a list somebody reviewed.
/// </summary>
public sealed class DiscardRouteTests
{
    private static string Root => Marvel.Tests.RepositoryPaths.Root;

    [Fact]
    public void TheUncheckedPlacementHasThreeCallers()
    {
        // World.MoveToTop applies the refusal first; Discard is the game's one
        // route from play into a discard pile; Arrange lays out a scene.
        Assert.Equal(
            [
                "src/Marvel.Rules/Play/Discard.cs:Commit",
                "src/Marvel.Rules/State/CardPlacement.cs:Arrange",
                "src/Marvel.Rules/State/World.cs:MoveToTop",
            ],
            DiscardRoutePolicy.Callers(Root, "src", "CardPlacement", "Place"));
    }

    [Fact]
    public void OnlyTheSceneBuilderArrangesABoard()
    {
        string[] callers = DiscardRoutePolicy.Callers(Root, "src", "CardPlacement", "Arrange");

        Assert.NotEmpty(callers);
        Assert.All(callers, caller => Assert.StartsWith(
            "src/Marvel.Content/Behavior/", caller, StringComparison.Ordinal));
    }

    [Fact]
    public void TheCallersOfTheSynchronousDiscardAreTheReviewedList()
    {
        // The list says who calls, not what each caller discards from; a new
        // caller fails here until the list is edited in review.
        string[] expected = File.ReadAllLines(Path.Combine(
                Root, "tests", "Marvel.Architecture.Tests", "discard-callers.txt"))
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .ToArray();

        string[] callers = DiscardRoutePolicy.Callers(Root, "src", "Discard", "Card", "CardFromEffect");

        Assert.True(expected.SequenceEqual(callers, StringComparer.Ordinal),
            "discard-callers.txt no longer lists the callers, which are:\n" + string.Join("\n", callers));
    }

    [Fact]
    public void TheScannerSeesQualifiedUnqualifiedAndGroupedCalls()
    {
        string directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(directory);
        try
        {
            File.WriteAllText(Path.Combine(directory, "Discard.cs"), """
                static class Discard
                {
                    static void Card() { }
                    static void Inside() { Card(); }
                }
                """);
            File.WriteAllText(Path.Combine(directory, "Other.cs"), """
                using static Marvel.Rules.Play.Discard;
                class Other
                {
                    Other() { global::Marvel.Rules.Play.Discard.Card(); }
                    void Qualified() { Rules.Play.Discard.Card(); State.Card(); new Card(1); }
                    void Grouped() { Run(Card); }
                    int Unrelated => card.Card;
                }
                """);

            Assert.Equal(
                ["Discard.cs:Inside", "Other.cs:Grouped", "Other.cs:Other", "Other.cs:Qualified"],
                DiscardRoutePolicy.Callers(directory, ".", "Discard", "Card"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
