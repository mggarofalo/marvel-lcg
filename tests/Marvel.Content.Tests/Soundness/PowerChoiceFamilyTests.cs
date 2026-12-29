using Marvel.Cards.Run;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Each power of the choices family runs exactly where it can be aimed, and acts on the cards its sentences name.</summary>
/// <remarks>
/// <see cref="SoundnessPropertyTests"/> holds the family's cells to the shared properties and to
/// <c>chosen</c>. A cell that was not offered would pass those without being held to anything, so
/// this class holds which cells are offered and that every form is drawn.
/// </remarks>
public sealed class PowerChoiceFamilyTests(ITestOutputHelper output)
{
    [Fact]
    [Rule("rr:ability.4")]
    [Rule("rr:initiating-abilities.step.2")]
    public void APowerWhoseEffectChoosesACardRunsWhereItCanBeAimedAndActsOnTheCardsItNames()
    {
        // rr:initiating-abilities.step.2: "If the card or ability does not have at least one
        // valid target, it cannot be played or initiated."
        var cells = SoundnessPowerChoices.Cells;
        foreach (var cell in cells)
            output.WriteLine($"{cell.Scene} {cell.Program.Name} {cell.Outcome} {string.Join("; ", cell.Failures.Select(failure => failure.Property + ": " + failure.Detail))}");

        var programs = SoundnessPowerChoices.Programs();
        Assert.Equal(4, programs.Count);
        Assert.Equal(programs.Count * SoundnessPowerChoices.Scenes.Length, cells.Count);
        // The allowlist holds the cells whose defeat the area projection does not declare;
        // SoundnessPropertyTests holds those to it exactly.
        Assert.All(cells, cell => Assert.DoesNotContain(cell.Failures, failure => failure.Property != "areas"));
        Assert.All(cells, cell =>
        {
            var runner = new AbilityRunner(SoundnessBook.Program(cell.Program.Effect, cost: cell.Program.Cost));
            bool aimed = SoundnessPowerChoices.Aimed(cell.Program, SoundnessScenes.Deal(cell.Scene, runner).World);
            Assert.Equal(aimed ? SoundnessOutcome.Ran : SoundnessOutcome.NotOffered, cell.Outcome);
        });
        Assert.All(programs, program => Assert.Contains(cells, cell => cell.Outcome == SoundnessOutcome.Ran && cell.Program == program));
    }
}
