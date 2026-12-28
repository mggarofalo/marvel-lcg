using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Each form a row can name is read as the board has it, on scenes where the player is in it and where they are not.</summary>
/// <remarks>
/// <see cref="SoundnessPropertyTests"/> holds the family's cells to the shared properties.
/// This holds each test to the answer: an Action whose whole effect waits on a form is
/// offered exactly while its player is in that form (rr:initiating-abilities.step.2), and the
/// forms of each scene are the ones <see cref="SoundnessForms"/> arranges.
/// </remarks>
public sealed class FormReadingTests(ITestOutputHelper output)
{
    [Rule("rr:form-change-form.6")]
    [Rule("rr:identity")]
    [Fact]
    public void AnEffectThatWaitsOnAFormIsOfferedExactlyWhileThePlayerIsInIt()
    {
        var cells = SoundnessForms.Cells.ToDictionary(cell => (cell.Program.Name, cell.Scene));
        var wrong = new List<string>();
        foreach (var (form, _, holds) in SoundnessForms.Named)
        {
            for (int scene = 0; scene < SoundnessForms.Scenes.Length; scene++)
            {
                var cell = cells[(SoundnessForms.Guarded(form), SoundnessForms.Scenes[scene])];
                output.WriteLine($"{cell.Scene} {cell.Program.Name}: {cell.Outcome}");
                var expected = holds[scene] ? SoundnessOutcome.Ran : SoundnessOutcome.NotOffered;
                if (cell.Outcome != expected) wrong.Add($"{cell.Scene} {cell.Program.Name}: {cell.Outcome}, expected {expected}");
            }
        }
        Assert.Empty(wrong);
    }

    [Fact]
    public void EveryProgramOfTheFamilyLoadsAndIsDecidedOnEveryScene()
    {
        var cells = SoundnessForms.Cells;
        foreach (var scene in cells.GroupBy(cell => cell.Scene))
            output.WriteLine(scene.Key + ": " + string.Join(", ", scene.GroupBy(cell => cell.Outcome).OrderBy(group => group.Key)
                .Select(group => $"{group.Key} {group.Count()}")));
        foreach (var cell in cells.Where(cell => cell.Outcome == SoundnessOutcome.RaisedBeforeOffer))
            output.WriteLine($"raised: {cell.Scene} {cell.Program.Name}");

        Assert.Equal(SoundnessForms.Programs().Count * SoundnessForms.Scenes.Length, cells.Count);
        // A form's type and title are data, so no program here is one the loader refuses.
        Assert.DoesNotContain(cells, cell => cell.Outcome == SoundnessOutcome.RefusedAtLoad);
    }

    [Rule("rr:form-change-form.5")]
    [Rule("rr:form-change-form.6")]
    [Theory]
    // The identity while its player is in a form: one card in that form and none outside it.
    [InlineData("identity(hero)", false, true, true, true)]
    [InlineData("identity(alter-ego)", true, false, false, false)]
    [InlineData("identity(Solid mass)", false, false, true, false)]
    [InlineData("identity(Phased mass)", false, false, false, false)]
    // The cards granting a form.
    [InlineData("[form mass]", false, false, true, false)]
    [InlineData("[your form mass]", false, false, true, false)]
    [InlineData("[form mass titled Solid]", false, false, true, false)]
    [InlineData("[form mass upgrade]", false, false, true, false)]
    [InlineData("[form hero]", false, true, true, true)]
    [InlineData("[form suit]", false, false, false, false)]
    public void ASelectionThatReadsAFormSelectsACardExactlyWhileOneIsInIt(string selection, bool dealt, bool heroic, bool formed, bool masked)
    {
        bool[] holds = [dealt, heroic, formed, masked];
        var cells = SoundnessForms.Cells.ToDictionary(cell => (cell.Program.Name, cell.Scene));
        for (int scene = 0; scene < SoundnessForms.Scenes.Length; scene++)
        {
            foreach (string program in new[] { $"if(exists({selection}),dealDamage)", $"placeCounters({selection})" })
            {
                var cell = cells[(program, SoundnessForms.Scenes[scene])];
                output.WriteLine($"{cell.Scene} {cell.Program.Name}: {cell.Outcome}");
                Assert.Equal(holds[scene] ? SoundnessOutcome.Ran : SoundnessOutcome.NotOffered, cell.Outcome);
            }
        }
    }
}
