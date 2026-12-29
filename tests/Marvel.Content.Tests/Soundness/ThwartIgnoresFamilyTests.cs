using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Each thwart of the ignores family is offered exactly when it ignores everything binding its target.</summary>
/// <remarks>
/// <see cref="SoundnessPropertyTests"/> holds the family's cells to the shared properties and to
/// <c>scope</c>. A cell that was not offered would pass those without being held to anything, so
/// this class holds which cells are offered.
/// </remarks>
public sealed class ThwartIgnoresFamilyTests(ITestOutputHelper output)
{
    [Fact]
    [Rule("rr:ignore")]
    [Rule("rr:crisis-icon.1")]
    [Rule("rr:patrol.1")]
    [Rule("rr:initiating-abilities.step.2")]
    public void AProgramRunsExactlyWhenItIgnoresEverythingBindingTheMainScheme()
    {
        // rr:ignore: "An ability that ignores some ability, icon, or cost treats that ability,
        // icon, or cost as not being in effect or present while that ability is resolving."
        // rr:initiating-abilities.step.2: "If the card or ability does not have at least one
        // valid target, it cannot be played or initiated."
        var cells = SoundnessThwartIgnores.Cells;
        foreach (var cell in cells)
            output.WriteLine($"{cell.Scene} {cell.Program.Name} {cell.Outcome} {string.Join("; ", cell.Failures.Select(failure => failure.Property + ": " + failure.Detail))}");

        Assert.Equal(SoundnessThwartIgnores.Programs().Count * SoundnessThwartIgnores.Scenes.Length, cells.Count);
        Assert.All(cells, cell => Assert.Equal(
            SoundnessThwartIgnores.Legal(cell.Program, cell.Scene) ? SoundnessOutcome.Ran : SoundnessOutcome.NotOffered, cell.Outcome));
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
        // Granted, not granted, under a test that holds and one that fails, on every scene; both answers drawn on each bound scene.
        Assert.Equal(1 + 3 * SoundnessThwartIgnores.Sets().Count, SoundnessThwartIgnores.Programs().Count);
        foreach (string scene in SoundnessThwartIgnores.Scenes.Where(scene => SoundnessThwartIgnores.Binding(scene).Count > 0))
        {
            Assert.Contains(cells, cell => cell.Scene == scene && cell.Outcome == SoundnessOutcome.Ran);
            Assert.Contains(cells, cell => cell.Scene == scene && cell.Outcome == SoundnessOutcome.NotOffered);
        }
    }
}
