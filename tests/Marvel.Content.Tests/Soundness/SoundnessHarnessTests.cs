using Marvel.Content.Tests.Cards;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>The harness's own instruments can see what they are there to see.</summary>
public sealed class SoundnessHarnessTests
{
    [Fact]
    public void ReversingTheHiddenOrderChangesTheTopOfEveryDeck()
    {
        // A permutation that left each deck's top in place would hide nothing from the
        // hidden-information property, which compares offers before and after it.
        var world = SoundnessScenes.Deal("dealt", AuthoredCards.Runner()).World;
        var decks = new[] { world.Seats[0].Deck, world.AreaOf(DeckType.EncounterDeck) };
        var tops = decks.Select(deck => deck.Cards[^1]).ToList();

        SoundnessScenes.ReverseHiddenOrder(world);

        Assert.All(decks.Zip(tops), pair => Assert.NotSame(pair.Second, pair.First.Cards[^1]));
        Assert.All(decks.Zip(tops), pair => Assert.Same(pair.Second, pair.First.Cards[0]));
    }

    [Fact]
    public void TheGeneratorEnumeratesTheSameProgramsInTheSameOrder()
    {
        var first = SoundnessGrammar.Programs();
        var second = SoundnessGrammar.Programs();

        Assert.Equal(first.Select(program => program.Effect), second.Select(program => program.Effect));
        Assert.Equal(first.Count, first.Select(program => program.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(SoundnessGrammar.Leaves().Count + SoundnessGrammar.Selectors().Count(program => program.Depth == 1)
            + SoundnessGrammar.OutOfPlay().Count, first.Count(program => program.Depth == 1));
    }

    [Fact]
    public void ARandomDiscardIsCountedInWordsDrawn()
    {
        // The rng and determinism properties compare words drawn; a random discard draws one.
        var cells = SoundnessProbe.Run(SoundnessGrammar.Leaves().Single(program => program.Name == "discard(randomHand)"));

        var dealt = Assert.Single(cells, cell => cell.Scene == "dealt");

        Assert.Equal(SoundnessOutcome.Ran, dealt.Outcome);
        Assert.True(dealt.Drawn > 0, $"drew {dealt.Drawn} words");
    }
}
