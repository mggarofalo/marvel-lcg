extern alias lowered;

using System.Text.Json.Nodes;
using Marvel.Tests;
using Xunit;
using DigestFile = lowered::Marvel.Abilities.Lowered.DigestFile;
using FaceChanges = lowered::Marvel.Abilities.Lowered.FaceChanges;
using LoweredFaces = lowered::Marvel.Abilities.Lowered.LoweredFaces;

namespace Marvel.Content.Tests.Cards;

/// <summary>
/// Holds every face of the shipped ability book to the program it lowered to
/// when the digests were last recorded.
/// </summary>
/// <remarks>
/// A rewrite of ability rows or of lowering that means to change nothing
/// passes this unchanged. One that means to change some faces fails here,
/// naming them, until the new baseline is recorded with the tool's
/// <c>write</c> command and the change to the digest file is reviewed.
/// </remarks>
public sealed class LoweredAbilityTests
{
    private static readonly Lazy<string> Shipped =
        new(() => File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")));

    [Fact]
    public void EveryShippedFaceLowersToItsRecordedProgram()
    {
        var recorded = DigestFile.Parse(File.ReadAllText(DigestFile.Path));
        var changes = FaceChanges.Between(recorded, LoweredFaces.Digests(LoweredFaces.Lower(Shipped.Value)));

        Assert.True(changes.None,
            "The lowered program of these faces differs from tests/Marvel.Content.Tests/Cards/lowered-abilities.digest:\n"
            + changes
            + "\nTo read the difference, run `dotnet run --project tools/Marvel.Abilities.Lowered -- dump <face>...` "
            + "on this branch and on its base, and diff the two. If the difference is intended, record it with "
            + "`dotnet run --project tools/Marvel.Abilities.Lowered -- write`.");
    }

    [Fact]
    public void TheRecordedFileIsWhatTheToolWrites()
    {
        string committed = File.ReadAllText(DigestFile.Path);

        Assert.Equal(committed, DigestFile.Format(DigestFile.Parse(committed)));
    }

    [Fact]
    public void ReformattingTheBookChangesNoFace()
    {
        var original = LoweredFaces.Digests(LoweredFaces.Lower(Shipped.Value));
        string compact = JsonNode.Parse(Shipped.Value)!.ToJsonString();
        Assert.NotEqual(Shipped.Value, compact);

        var changes = FaceChanges.Between(original, LoweredFaces.Digests(LoweredFaces.Lower(compact)));

        Assert.True(changes.None, changes.ToString());
    }

    [Fact]
    public void ChangingOneEffectAmountReportsExactlyThatFace()
    {
        var original = LoweredFaces.Digests(LoweredFaces.Lower(Shipped.Value));
        var book = JsonNode.Parse(Shipped.Value)!;
        var spiderSense = book["cards"]!.AsArray().Single(card => (string?)card!["card"] == "01001a")!;
        var draw = spiderSense["abilities"]![0]!["effect"]!["draw"]!;
        Assert.Equal(1, (int)draw["count"]!);
        draw["count"] = 2;

        var changes = FaceChanges.Between(original, LoweredFaces.Digests(LoweredFaces.Lower(book.ToJsonString())));

        Assert.Equal(["01001a"], changes.Changed);
        Assert.Empty(changes.Added);
        Assert.Empty(changes.Removed);
    }

    [Fact]
    public void ChangesNameAddedAndRemovedFacesApart()
    {
        var recorded = new Dictionary<string, string> { ["a"] = "1", ["b"] = "2", ["c"] = "3" };
        var current = new Dictionary<string, string> { ["a"] = "1", ["b"] = "9", ["d"] = "4" };

        var changes = FaceChanges.Between(recorded, current);

        Assert.Equal(["b"], changes.Changed);
        Assert.Equal(["d"], changes.Added);
        Assert.Equal(["c"], changes.Removed);
        Assert.Equal("changed: b\nadded: d\nremoved: c", changes.ToString());
        Assert.False(changes.None);
    }

    [Theory]
    [InlineData("01001a\n")]
    [InlineData("01001a 1 2\n")]
    [InlineData("01001a 1\n01001a 2\n")]
    public void AnUnreadableDigestLineIsRefused(string text)
    {
        Assert.Throws<FormatException>(() => DigestFile.Parse(text));
    }
}
