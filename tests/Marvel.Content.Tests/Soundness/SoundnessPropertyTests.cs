using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Every generated program, as an Action and in a window, on every canonical scene, is sound or its failure is allowlisted.</summary>
/// <remarks>
/// <c>soundness-allowlist.txt</c> holds the failures known today, one per line. It may only
/// shrink: a failure that is not listed fails this test, and so does a listed failure that
/// no longer happens, so a fix removes its line in the same change.
/// </remarks>
public sealed class SoundnessPropertyTests(ITestOutputHelper output)
{
    // The allowlist's length. A reviewed fix lowers it; only the first cells of a new property or family raise it.
    private const int Ceiling = 11;

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Generated = new(() =>
        [.. SoundnessGrammar.Programs().SelectMany(SoundnessProbe.Run)]);

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Windows = new(() =>
        [.. SoundnessWindowGrammar.Programs().SelectMany(SoundnessWindowProbe.Run)]);

    // The generated cells, then every probed shipped row's, then the window cells, then the legality, form, flip, attack-grant, activity-grant, thwart-ignores, activity-class, power-name, power-choice and declared-area families'.
    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Cells = new(() =>
        [.. Generated.Value, .. SoundnessShippedRows.Cells, .. Windows.Value, .. SoundnessLegality.Cells, .. SoundnessForms.Cells, .. SoundnessFlips.Cells,
            .. SoundnessAttackGrants.Cells, .. SoundnessActivityGrants.Cells, .. SoundnessThwartIgnores.Cells, .. SoundnessActivityClasses.Cells,
            .. SoundnessPowerNames.Cells, .. SoundnessPowerChoices.Cells, .. SoundnessDeclaredAreas.Cells]);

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
        var cells = Generated.Value;
        var outcomes = cells.GroupBy(cell => cell.Outcome).ToDictionary(group => group.Key, group => group.Count());
        output.WriteLine($"{cells.Count} cells: " + string.Join(", ", outcomes.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key} {pair.Value}")));
        output.WriteLine($"{cells.Count(cell => cell.Failures.Count > 0)} cells break at least one property");

        Assert.Equal(SoundnessGrammar.Programs().Count * SoundnessScenes.Names.Length, cells.Count);
        Assert.True(outcomes.GetValueOrDefault(SoundnessOutcome.Ran) > 0);
    }

    [Fact]
    public void EveryWindowIsReachedFromTheSharedScenes()
    {
        // A window is reached when the game stops in it at the witness's offer. The role
        // family changes nothing before its window, so each of its cells reaches it on every
        // scene. An effect cell does not when its forced effect ends the game or takes the
        // witness's card out of play first.
        var cells = Windows.Value;
        var roles = SoundnessWindowGrammar.RolePrograms().Select(program => program.Program.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var group in cells.GroupBy(cell => cell.Outcome).OrderBy(group => group.Key))
            output.WriteLine($"{group.Key} {group.Count()}");
        output.WriteLine($"{cells.Count} window cells; {cells.Count(cell => cell.Failures.Count > 0)} break at least one property");

        Assert.Equal(SoundnessWindowGrammar.Programs().Count * SoundnessScenes.Names.Length, cells.Count);
        Assert.All(cells.Where(cell => roles.Contains(cell.Program.Name)), cell =>
            Assert.True(cell.Outcome is SoundnessOutcome.Ran or SoundnessOutcome.NotOffered, $"{cell.Scene} {cell.Program.Name}: {cell.Outcome}"));
        // The scenes decide these forms both ways, so neither answer is the only one the harness sees.
        var resolved = cells.Where(cell => roles.Contains(cell.Program.Name) && cell.Program.Name.Contains('=', StringComparison.Ordinal))
            .GroupBy(cell => cell.Program.Name[(cell.Program.Name.LastIndexOf(':') + 1)..])
            .ToDictionary(form => form.Key, form => (Ran: form.Count(cell => cell.Outcome == SoundnessOutcome.Ran), Of: form.Count()));
        foreach (var form in resolved.OrderBy(form => form.Key, StringComparer.Ordinal))
            output.WriteLine($"{form.Key}: resolved in {form.Value.Ran} of {form.Value.Of} cells");
        Assert.All(DecidedBothWays, form => Assert.InRange(resolved[form].Ran, 1, resolved[form].Of - 1));
    }

    private static readonly string[] DecidedBothWays =
    [
        "subject=[sideScheme]", "subject=[untraited]",
        "actor=this", "actor=theVillain", "actor=[ally]", "actor=[enemy]", "actor=[titled]", "actor=[traited]", "actor=[yours]",
        "target=this", "target=you", "target=theVillain", "target=[ally]", "target=[identity]", "target=[titled]", "target=[owned]",
    ];

    [Fact]
    public void EveryShippedAbilityThatReadsAPoolOutsidePlayIsProbed()
    {
        // An ability is exercised when the mover is offered it on one of the scenes. 04157
        // Emergency Teleporter's effect chooses an ally in your deck or discard pile.
        var abilities = SoundnessShippedRows.Abilities();
        var exercised = SoundnessShippedRows.Exercised;
        var cells = SoundnessShippedRows.Cells;
        output.WriteLine($"{abilities.Count} shipped abilities name a pool outside play; {exercised.Count} were offered");
        foreach (var group in cells.GroupBy(cell => cell.Outcome).OrderBy(group => group.Key))
            output.WriteLine($"{group.Key} {group.Count()}");

        Assert.Equal(abilities.Count * SoundnessScenes.Names.Length, cells.Count);
        Assert.Contains("row(04157/0)", exercised);
    }
}
