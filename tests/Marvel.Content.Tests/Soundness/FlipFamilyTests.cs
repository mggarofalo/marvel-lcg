using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Each flip is held to its answer on scenes with a card of two sides, a card with a back, and neither.</summary>
/// <remarks>
/// <see cref="SoundnessPropertyTests"/> holds the family's cells to the shared properties. This
/// holds each program to whether it is offered: a flip is offered exactly where it would turn a
/// card (rr:initiating-abilities.step.2), and raises wherever an effect could follow it.
/// </remarks>
public sealed class FlipFamilyTests(ITestOutputHelper output)
{
    // xunit theory rows are public, so they spell the two outcomes as words.
    private const string No = "no";
    private const string Ran = "ran";

    [Rule("rr:flip")]
    [Rule("rr:double-sided-card")]
    [Rule("rr:initiating-abilities.step.2")]
    [Theory]
    // A card of two sides is turned over; it is not flipped faceup, being faceup, and has no back to lie facedown on.
    [InlineData("flip([form mass])", No, Ran, No, No)]
    [InlineData("flip([form mass],faceUp)", No, No, No, No)]
    [InlineData("flip([form mass],faceDown)", No, No, No, No)]
    // A card with a back is turned the other way up, or the way asked when it does not lie so.
    [InlineData("flip([titled Gamma])", No, No, Ran, Ran)]
    [InlineData("flip([titled Gamma],faceUp)", No, No, No, Ran)]
    [InlineData("flip([titled Gamma],faceDown)", No, No, Ran, No)]
    // A facedown card grants no form, so the form criterion keeps it only while it is faceup.
    [InlineData("flip([form energy])", No, No, Ran, No)]
    [InlineData("flip([form energy],faceDown)", No, No, Ran, No)]
    [InlineData("flip([form energy],faceUp)", No, No, No, No)]
    // The faceUp criterion keeps the facedown card whose face would grant the form.
    [InlineData("flip([facedown energy])", No, No, No, Ran)]
    [InlineData("flip([facedown energy],faceUp)", No, No, No, Ran)]
    [InlineData("flip([facedown energy],faceDown)", No, No, No, No)]
    [InlineData("chooseCard([facedown energy],flip(chosen))", No, No, No, Ran)]
    // Every card selected that can be flipped is.
    [InlineData("flip([your upgrades])", No, Ran, Ran, Ran)]
    [InlineData("flip([your upgrades],faceUp)", No, No, No, Ran)]
    // A flip where nothing can follow it.
    [InlineData("seq(dealDamage;flip([form mass]))", Ran, Ran, Ran, Ran)]
    [InlineData("then(dealDamage,flip([titled Gamma]))", Ran, Ran, Ran, Ran)]
    [InlineData("if(exists([form mass]),flip([form mass]))", No, Ran, No, No)]
    [InlineData("chooseCard([your upgrades],flip(chosen))", No, Ran, Ran, Ran)]
    [InlineData("chooseCard([form mass],flip(chosen))", No, Ran, No, No)]
    public void AFlipIsOfferedExactlyWhereItWouldTurnACard(
        string program, string dealt, string formed, string energised, string dormant)
    {
        string[] expected = [dealt, formed, energised, dormant];
        var cells = SoundnessFlips.Cells.ToDictionary(cell => (cell.Program.Name, cell.Scene));
        for (int scene = 0; scene < SoundnessFlips.Scenes.Length; scene++)
        {
            var cell = cells[(program, SoundnessFlips.Scenes[scene])];
            output.WriteLine($"{cell.Scene} {cell.Program.Name}: {cell.Outcome}");
            Assert.Equal(expected[scene] == Ran ? SoundnessOutcome.Ran : SoundnessOutcome.NotOffered, cell.Outcome);
        }
    }

    [Theory]
    [InlineData("seq(flip([form mass]);dealDamage)")]
    [InlineData("and(flip([titled Gamma]),dealDamage)")]
    [InlineData("then(flip([your upgrades]),dealDamage)")]
    [InlineData("forEach(2,flip([form energy]))")]
    // What a facedown character in play is, no rule says; the mover is an ally of one side.
    [InlineData("flip(this)")]
    [InlineData("flip(this,faceDown)")]
    public void AFlipTheEngineDoesNotFollowRaisesBeforeItIsOffered(string program)
    {
        foreach (var cell in SoundnessFlips.Cells.Where(cell => cell.Program.Name == program))
        {
            output.WriteLine($"{cell.Scene} {cell.Program.Name}: {cell.Outcome}");
            Assert.Equal(SoundnessOutcome.RaisedBeforeOffer, cell.Outcome);
        }
    }

    [Fact]
    public void EveryProgramOfTheFamilyLoadsAndIsDecidedOnEveryScene()
    {
        var cells = SoundnessFlips.Cells;
        foreach (var scene in cells.GroupBy(cell => cell.Scene))
            output.WriteLine(scene.Key + ": " + string.Join(", ", scene.GroupBy(cell => cell.Outcome).OrderBy(group => group.Key)
                .Select(group => $"{group.Key} {group.Count()}")));
        Assert.Equal(SoundnessFlips.Programs().Count * SoundnessFlips.Scenes.Length, cells.Count);
        Assert.DoesNotContain(cells, cell => cell.Outcome == SoundnessOutcome.RefusedAtLoad);
        Assert.Contains(cells, cell => cell.Outcome == SoundnessOutcome.Ran);
    }
}
