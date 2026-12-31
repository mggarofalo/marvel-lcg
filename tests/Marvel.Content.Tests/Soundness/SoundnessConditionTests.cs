using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>What the engine decides of a condition or a count over the general selector.</summary>
public sealed class SoundnessConditionTests(ITestOutputHelper output)
{
    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Cells = new(() =>
        [.. SoundnessConditionGrammar.Programs().SelectMany(SoundnessProbe.Run)]);

    [Fact]
    public void AConditionOrCountOverAHiddenAreaIsRefusedAtLoadAndOverAnyOtherSelectionIsDecided()
    {
        // rr:search: a deck is looked through only by a search, so a condition or an amount may
        // not say what one holds. Every other selection is public, on the board asked about and on
        // the board an earlier step leaves, so the engine answers and never raises.
        foreach (var cell in Cells.Value.Where(cell => cell.Outcome == SoundnessOutcome.RaisedBeforeOffer))
            output.WriteLine($"{cell.Scene} {cell.Program.Name}");
        string[] hidden = ["{deckAlly}", "{deckOrDiscardUpgrade}", "{encounterMinion}", "{heroInDeck}"];
        string[] malformed = ["[event]", "{controlledInHand}", "[nestedReference]"];

        Assert.All(Cells.Value, cell => Assert.Equal(
            hidden.Concat(malformed).Any(name => cell.Program.Name.Contains(name, StringComparison.Ordinal)),
            cell.Outcome == SoundnessOutcome.RefusedAtLoad));
        Assert.DoesNotContain(Cells.Value, cell => cell.Outcome == SoundnessOutcome.RaisedBeforeOffer);
    }

    [Fact]
    public void AConditionAndACountAreStatedFromTheirRecordsAlone()
    {
        // A phrase says what must hold and what is measured, never the board's answer.
        var minions = new AbilityCardSelection.Filtered(new AbilityCardFilter([CardKind.Minion]) { Trait = "DEFENDER" });

        Assert.Equal("there is a DEFENDER minion in play", AbilityConditionPhrase.Of(new AbilityCondition.Exists(minions)));
        Assert.Equal("the number of all DEFENDER minions", AbilityValuePhrase.Amount(new AbilityNumber.Count(minions)));
    }

    [Fact]
    public void ATestAnEarlierStepDecidesIsJudgedOnTheBoardThatStepLeaves()
    {
        // The player is in alter-ego form on every scene, and on the spent scene holds no ally in
        // hand, so each test is false when the Action is offered and true once the first step has
        // resolved. Each then draws, and the draw's areas are declared (no areas failure).
        string[] decided =
        [
            "seq(changeForm(you,hero);if(exists([hero]),draw(you)))",
            "seq(moveCard(this,ownerHand);if(exists({handAlly}),draw(you)))",
            "then(moveCard(this,ownerHand);if(exists({handAlly}),draw(you)))",
        ];
        var cells = Cells.Value.Where(cell => decided.Contains(cell.Program.Name) && cell.Scene == "spent").ToList();

        Assert.Equal(3, cells.Count);
        Assert.All(cells, cell => Assert.Equal(SoundnessOutcome.Ran, cell.Outcome));
        Assert.All(cells, cell => Assert.Empty(cell.Failures));
    }
}
