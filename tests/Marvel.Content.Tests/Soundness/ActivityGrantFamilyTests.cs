using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Each program of the activity-grant family is offered exactly while its activity is in progress, and modifies that activity alone.</summary>
/// <remarks>
/// <see cref="SoundnessPropertyTests"/> holds the family's cells to the shared properties. A cell
/// that was never offered passes those without being held to anything, so this class holds which
/// cells are offered and what each one's grant did.
/// </remarks>
public sealed class ActivityGrantFamilyTests(ITestOutputHelper output)
{
    [Fact]
    [Rule("rr:lasting-effects.6")]
    [Rule("rr:activation")]
    [Rule("rr:basic-power.1")]
    public void AProgramIsOfferedExactlyWhileItsActivityIsInProgress()
    {
        // "A lasting effect that expires at the end of a specified time period can only be
        // initiated during that time period."
        var programs = SoundnessActivityGrants.Programs();
        var cells = SoundnessActivityGrants.Cells.Where(cell => cell.Scene == SoundnessActivityGrants.Scene).ToList();
        foreach (var cell in cells) output.WriteLine($"{cell.Program.Name} {cell.Outcome}");

        Assert.Equal(programs.Count, cells.Count);
        foreach (var program in programs)
        {
            var cell = Assert.Single(cells, cell => cell.Program.Name == program.Program.Name);
            // rr:basic-power.1: an enemy's attack is no use of a basic power, so that window never opens for it.
            var closed = SoundnessActivityGrants.AnswersUse(program) ? SoundnessOutcome.WindowNotReached : SoundnessOutcome.NotOffered;
            Assert.Equal(SoundnessActivityGrants.PeriodOpen(program) ? SoundnessOutcome.Ran : closed, cell.Outcome);
        }
        Assert.Contains(programs, program => !SoundnessActivityGrants.PeriodOpen(program));
        Assert.Contains(programs, program => SoundnessActivityGrants.AnswersUse(program) && !SoundnessActivityGrants.PeriodOpen(program));
    }

    [Fact]
    [Rule("rr:lasting-effects.5")]
    public void AGrantModifiesItsOwnActivityAndNoOther()
    {
        // "A lasting effect expires as soon as the timing point specified by its duration is reached."
        int held = 0;
        foreach (var program in SoundnessActivityGrants.Programs().Where(SoundnessActivityGrants.PeriodOpen))
        {
            var added = SoundnessActivityGrants.Added(program);
            output.WriteLine($"{program.Program.Name} {added}");
            Assert.NotNull(added);
            var (villain, identity) = SoundnessActivityGrants.Expected(program);
            Assert.Equal((villain, identity, 0), added.Value);
            held++;
        }
        Assert.Equal(10, held);
    }
}
