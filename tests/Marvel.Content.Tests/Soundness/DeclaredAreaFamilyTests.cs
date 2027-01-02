using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Each program that names a declared area is held to its answer on boards that stock, drain and only bring the areas.</summary>
/// <remarks>
/// <see cref="SoundnessPropertyTests"/> holds the family's cells to the shared properties:
/// what an offer says does not depend on a declared deck's order or membership, the areas the
/// query declares cover every area a resolution changes, and offering draws nothing. This holds
/// each program to whether it is offered.
/// </remarks>
public sealed class DeclaredAreaFamilyTests(ITestOutputHelper output)
{
    // xunit theory rows are public, so they spell the two outcomes as words.
    private const string No = "no";
    private const string Ran = "ran";

    [Rule("rr:in-play-and-out-of-play.4")]
    [Rule("rr:move.2")]
    [Rule("rr:initiating-abilities.step.2")]
    [Theory]
    // A card in play, a deck's top and a random hand card go into the pile wherever there is one to move.
    [InlineData("place(this)", Ran, Ran, Ran)]
    [InlineData("place(topOf yours)", Ran, Ran, Ran)]
    [InlineData("place(random hand)", Ran, Ran, Ran)]
    // The declared deck gives its top card while it or its discard pile, which refills it, holds one.
    [InlineData("place(topOf deck)", Ran, Ran, No)]
    [InlineData("reveal(topOf deck)", Ran, Ran, No)]
    [InlineData("beneath(topOf deck)", Ran, Ran, No)]
    // The open places are read as they lie: a selection there moves what it finds.
    [InlineData("place([discard])", Ran, Ran, No)]
    [InlineData("remove([pile])", Ran, No, No)]
    [InlineData("return([your pile])", Ran, No, No)]
    [InlineData("damage(count [pile])", Ran, No, No)]
    [InlineData("if(exists([pile]),dealDamage)", Ran, No, No)]
    [InlineData("chooseCard([pile],remove(chosen))", Ran, No, No)]
    // rr:shuffle: a card joining a deck is a change whatever the deck holds; with none to join,
    // a deck of fewer than two cards is not changed by shuffling it.
    [InlineData("shuffleIn(this)", Ran, Ran, Ran)]
    [InlineData("shuffleIn([pile])", Ran, No, No)]
    [InlineData("shuffleIn([discard])", Ran, Ran, No)]
    // A later step reads the pile as the earlier one leaves it.
    [InlineData("seq(place(this);damage(count [pile]))", Ran, Ran, Ran)]
    // A card taken from a hidden deck is not followed into the pile, as one taken into a discard
    // pile is not, so the choice is judged by the pile as it lies: narrower on the drained board.
    [InlineData("seq(place(topOf deck);chooseCard([pile],remove(chosen)))", Ran, No, No)]
    [InlineData("seq(shuffleIn([pile]);reveal(topOf deck))", Ran, No, No)]
    public void AProgramIsOfferedExactlyWhereItWouldChangeTheBoard(string program, string stocked, string drained, string bare)
    {
        string[] expected = [stocked, drained, bare];
        var cells = SoundnessDeclaredAreas.Cells.ToDictionary(cell => (cell.Program.Name, cell.Scene));
        for (int scene = 0; scene < SoundnessDeclaredAreas.Scenes.Length; scene++)
        {
            var cell = cells[(program, SoundnessDeclaredAreas.Scenes[scene])];
            output.WriteLine($"{cell.Scene} {cell.Program.Name}: {cell.Outcome}");
            Assert.Equal(expected[scene] == Ran ? SoundnessOutcome.Ran : SoundnessOutcome.NotOffered, cell.Outcome);
        }
    }

    [Fact]
    public void EveryProgramOfTheFamilyLoadsAndIsSoundOnEveryScene()
    {
        var cells = SoundnessDeclaredAreas.Cells;

        Assert.Equal(SoundnessDeclaredAreas.Programs().Count * SoundnessDeclaredAreas.Scenes.Length, cells.Count);
        Assert.DoesNotContain(cells, cell => cell.Outcome is SoundnessOutcome.RefusedAtLoad or SoundnessOutcome.RaisedBeforeOffer);
        Assert.Empty(cells.SelectMany(cell => cell.Failures.Select(failure => $"{failure.Property} {cell.Scene} {cell.Program.Name}: {failure.Detail}")));
    }
}
