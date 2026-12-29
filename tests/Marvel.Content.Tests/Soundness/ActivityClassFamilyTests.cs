using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Each class of the family is read and resolved, and the family draws attacks inside and outside every class.</summary>
/// <remarks>
/// <see cref="SoundnessPropertyTests"/> holds the family's cells to the allowlist. A program the
/// loader refused, or one whose labelled attack never resolved, would pass without being read.
/// </remarks>
public sealed class ActivityClassFamilyTests(ITestOutputHelper output)
{
    [Fact]
    [Rule("rr:overkill.1")]
    [Rule("rr:attack-player-ability-type.1")]
    [Rule("rr:attack-player-ability-type.2")]
    public void EveryClassIsReadForAttacksInsideAndOutsideIt()
    {
        // rr:attack-player-ability-type.1: "A hero or ally can use their basic attack power to
        // attack an enemy"; .2: "If a triggered ability is labeled as an attack ... resolving
        // that ability is considered to attack". rr:overkill.1: "If this attack defeats a minion".
        var cells = SoundnessActivityClasses.Cells;
        foreach (var cell in cells)
            output.WriteLine($"{cell.Scene} {cell.Program.Name} {cell.Outcome} {string.Join("; ", cell.Failures.Select(failure => failure.Property + ": " + failure.Detail))}");

        var programs = SoundnessActivityClasses.Programs();
        Assert.Equal(programs.Count, cells.Count);
        Assert.All(cells, cell => Assert.Equal(SoundnessOutcome.Ran, cell.Outcome));
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
        Assert.Contains(programs, drawn => drawn.MoverBasic && !drawn.MoverLabelled);
        Assert.Contains(programs, drawn => !drawn.MoverBasic && drawn.MoverLabelled);
        Assert.Contains(programs, drawn => drawn.MoverBasic && drawn.MoverLabelled);
        Assert.Contains(programs, drawn => drawn.IdentityBasic && !drawn.MoverBasic);
        Assert.Contains(programs, drawn => !drawn.MoverBasic && !drawn.MoverLabelled && !drawn.IdentityBasic);
    }
}
