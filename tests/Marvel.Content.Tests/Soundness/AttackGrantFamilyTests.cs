using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Each attack of the grant family resolves, so its scope property is read and not skipped.</summary>
/// <remarks>
/// <see cref="SoundnessPropertyTests"/> holds the family's cells to the shared properties and to
/// <c>scope</c>. A cell that was not offered would pass that property without being held to it.
/// </remarks>
public sealed class AttackGrantFamilyTests(ITestOutputHelper output)
{
    [Fact]
    [Rule("rr:overkill.1")]
    [Rule("rr:lasting-effects.6")]
    public void EveryProgramRunsAndTheFamilyDrawsBothAnswers()
    {
        // "If this attack defeats a minion, deal the damage beyond its hit points to the villain."
        var cells = SoundnessAttackGrants.Cells;
        foreach (var cell in cells)
            output.WriteLine($"{cell.Scene} {cell.Program.Name} {cell.Outcome} {string.Join("; ", cell.Failures.Select(failure => failure.Property + ": " + failure.Detail))}");

        Assert.Equal(SoundnessAttackGrants.Programs().Count * SoundnessAttackGrants.Scenes.Length, cells.Count);
        Assert.All(cells, cell => Assert.Equal(SoundnessOutcome.Ran, cell.Outcome));
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
        Assert.Contains(cells, cell => SoundnessAttackGrants.GainsOverkill(cell.Program));
        Assert.Contains(cells, cell => !SoundnessAttackGrants.GainsOverkill(cell.Program));
    }
}
