using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Every generated program, on every canonical scene, is sound or its failure is allowlisted.</summary>
/// <remarks>
/// <c>soundness-allowlist.txt</c> holds the failures known today, one per line. It may only
/// shrink: a failure that is not listed fails this test, and so does a listed failure that
/// no longer happens, so a fix removes its line in the same change.
/// </remarks>
public sealed class SoundnessPropertyTests(ITestOutputHelper output)
{
    // The allowlist's length when it was written. A reviewed fix lowers it; nothing raises it.
    private const int Ceiling = 371;

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Cells = new(() =>
        [.. SoundnessGrammar.Programs().SelectMany(SoundnessProbe.Run)]);

    private static string AllowlistPath => RepositoryPaths.Repository("tests", "Marvel.Content.Tests", "Soundness", "soundness-allowlist.txt");

    [Fact]
    public void EveryFailureIsAllowlistedAndEveryAllowlistedFailureStillHappens()
    {
        var observed = Cells.Value.SelectMany(cell => cell.Keys).ToHashSet(StringComparer.Ordinal);
        var allowed = File.ReadAllLines(AllowlistPath)
            .Select(line => line.Split('#')[0].Trim())
            .Where(line => line.Length > 0)
            .ToList();

        var unlisted = observed.Except(allowed, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        var fixedFailures = allowed.Except(observed, StringComparer.Ordinal).ToList();
        // An unlisted failure is printed in the allowlist's own spelling, with what was seen.
        foreach (var cell in Cells.Value)
        {
            foreach (var failure in cell.Failures.Where(failure =>
                unlisted.Contains($"{failure.Property} {cell.Scene} {cell.Program.Name}", StringComparer.Ordinal)))
                output.WriteLine($"{failure.Property} {cell.Scene} {cell.Program.Name} # {failure.Detail}");
        }

        Assert.True(unlisted.Count == 0, "unlisted soundness failures:\n" + string.Join("\n", unlisted));
        Assert.True(fixedFailures.Count == 0, "these no longer fail; remove their lines:\n" + string.Join("\n", fixedFailures));
        Assert.Equal(allowed.Count, allowed.Distinct(StringComparer.Ordinal).Count());
        Assert.True(allowed.Count <= Ceiling, $"the allowlist holds {allowed.Count} lines; its ceiling is {Ceiling}");
    }

    [Fact]
    public void EveryCellIsReachedFromTheSharedScenes()
    {
        // A cell is reached when the engine decides it: refused at load, raised before offering,
        // not offered, or run. Every cell is dealt from one of the three shared scenes.
        var cells = Cells.Value;
        var outcomes = cells.GroupBy(cell => cell.Outcome).ToDictionary(group => group.Key, group => group.Count());
        output.WriteLine($"{cells.Count} cells: " + string.Join(", ", outcomes.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key} {pair.Value}")));
        output.WriteLine($"{cells.Count(cell => cell.Failures.Count > 0)} cells break at least one property");

        Assert.Equal(SoundnessGrammar.Programs().Count * SoundnessScenes.Names.Length, cells.Count);
        Assert.True(outcomes.GetValueOrDefault(SoundnessOutcome.Ran) > 0);
    }
}
