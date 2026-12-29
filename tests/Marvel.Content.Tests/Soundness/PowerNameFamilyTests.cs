using Marvel.Cards.Run;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Each power of the names family runs exactly where it can be aimed, and acts on its named targets.</summary>
/// <remarks>
/// <see cref="SoundnessPropertyTests"/> holds the family's cells to the shared properties and to
/// <c>names</c>. A cell that was not offered would pass those without being held to anything, so
/// this class holds which cells are offered and that every form is drawn.
/// </remarks>
public sealed class PowerNameFamilyTests(ITestOutputHelper output)
{
    [Fact]
    [Rule("rr:target")]
    [Rule("rr:choose-game-element.3")]
    [Rule("rr:target.4")]
    [Rule("rr:initiating-abilities.step.2")]
    public void APowerAimedAtASelectionRunsWhereItCanBeAimedAndActsOnItsNamedTargets()
    {
        // rr:target: a chosen element "becomes the target of that function or ability for the
        // duration of that function's or ability's resolution".
        // rr:initiating-abilities.step.2: "If the card or ability does not have at least one
        // valid target, it cannot be played or initiated."
        var cells = SoundnessPowerNames.Cells;
        foreach (var cell in cells)
            output.WriteLine($"{cell.Scene} {cell.Program.Name} {cell.Outcome} {string.Join("; ", cell.Failures.Select(failure => failure.Property + ": " + failure.Detail))}");

        var programs = SoundnessPowerNames.Programs();
        Assert.Equal(programs.Count * SoundnessPowerNames.Scenes.Length, cells.Count);
        // The allowlist holds the cells whose defeat the area projection does not declare;
        // SoundnessPropertyTests holds those to it exactly.
        Assert.All(cells, cell => Assert.DoesNotContain(cell.Failures, failure => failure.Property != "areas"));
        Assert.All(cells, cell =>
        {
            var runner = new AbilityRunner(SoundnessBook.Program(cell.Program.Effect, cost: cell.Program.Cost));
            bool aimed = SoundnessPowerNames.Aimed(cell.Program, SoundnessScenes.Deal(cell.Scene, runner).World);
            Assert.Equal(aimed ? SoundnessOutcome.Ran : SoundnessOutcome.NotOffered, cell.Outcome);
        });
        // Counted 1 to 3, divided attack and thwart of 2 and 3, each scheme, and a scheme and a different one.
        Assert.Equal(9, programs.Count);
        Assert.Contains(cells, cell => cell.Outcome == SoundnessOutcome.Ran && cell.Program.Name.StartsWith("attack(count", StringComparison.Ordinal));
        Assert.Contains(cells, cell => cell.Outcome == SoundnessOutcome.Ran && cell.Program.Name.StartsWith("attack(dealDamage", StringComparison.Ordinal));
        Assert.Contains(cells, cell => cell.Outcome == SoundnessOutcome.Ran && cell.Program.Name.StartsWith("thwart(removeThreat(eased", StringComparison.Ordinal));
        Assert.Contains(cells, cell => cell.Outcome == SoundnessOutcome.Ran && cell.Program.Name.StartsWith("thwart(removeThreat(swept", StringComparison.Ordinal));
        Assert.Contains(cells, cell => cell.Outcome == SoundnessOutcome.Ran && cell.Program.Name.StartsWith("thwartDifferentSchemes", StringComparison.Ordinal));
        Assert.Contains(cells, cell => cell.Outcome == SoundnessOutcome.NotOffered);
    }
}
