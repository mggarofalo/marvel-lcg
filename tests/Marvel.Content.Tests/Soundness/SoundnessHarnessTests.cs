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
    public void ReplacingTheHiddenMembershipKeepsEachDecksSizeAndNoneOfItsCards()
    {
        // The membership property compares offers before and after; a replacement that left
        // a dealt card in a deck, or changed a deck's size, would hide nothing or change a public fact.
        foreach (string scene in SoundnessScenes.Names)
        {
            var world = SoundnessScenes.Deal(scene, AuthoredCards.Runner()).World;
            var dealt = SoundnessScenes.HiddenDecks(world).Select(deck => deck.Cards.ToList()).ToList();
            var faces = world.Cards.Select(card => card.FaceId).ToHashSet(StringComparer.Ordinal);

            SoundnessScenes.ReplaceHiddenMembership(world);

            Assert.DoesNotContain(SoundnessScenes.PlayerReplacement, faces);
            Assert.DoesNotContain(SoundnessScenes.EncounterReplacement, faces);
            Assert.All(SoundnessScenes.HiddenDecks(world).Zip(dealt), pair =>
            {
                Assert.Equal(pair.Second.Count, pair.First.Cards.Count);
                Assert.Empty(pair.First.Cards.Intersect(pair.Second));
            });
        }
    }

    [Fact]
    public void FilledDecksHaveTheSameSizeWhicheverFacesTheyHold()
    {
        var one = SoundnessScenes.Deal("dealt", AuthoredCards.Runner()).World;
        var every = SoundnessScenes.Deal("dealt", AuthoredCards.Runner()).World;

        SoundnessScenes.FillHiddenDecks(one, everyFace: false);
        SoundnessScenes.FillHiddenDecks(every, everyFace: true);

        Assert.Equal(SoundnessScenes.HiddenDecks(one).Select(deck => deck.Cards.Count),
            SoundnessScenes.HiddenDecks(every).Select(deck => deck.Cards.Count));
        Assert.All(SoundnessScenes.HiddenDecks(one), deck => Assert.Single(deck.Cards.Select(card => card.FaceId).Distinct()));
        Assert.All(SoundnessScenes.HiddenDecks(every), deck =>
            Assert.Equal(deck.Cards.Count, deck.Cards.Select(card => card.FaceId).Distinct().Count()));
    }

    [Fact]
    public void TheGeneratorEnumeratesTheSameProgramsInTheSameOrder()
    {
        var first = SoundnessGrammar.Programs();
        var second = SoundnessGrammar.Programs();

        Assert.Equal(first.Select(program => program.Effect), second.Select(program => program.Effect));
        Assert.Equal(first.Count, first.Select(program => program.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(SoundnessGrammar.Leaves().Count + SoundnessGrammar.Selectors().Count(program => program.Depth == 1)
            + SoundnessGrammar.PluralDiscards().Count(program => program.Depth == 1)
            + SoundnessGrammar.OutOfPlay().Count + SoundnessGrammar.SearchPrograms().Count(program => program.Depth == 1)
            + SoundnessConditionGrammar.Programs().Count(program => program.Depth == 1)
            + SoundnessConditions.Programs().Count(program => program.Depth == 1)
            + SoundnessSubjects.Programs().Count(program => program.Depth == 1)
            + SoundnessAmountGrammar.Programs().Count(program => program.Depth == 1)
            + SoundnessRepeats.Programs().Count(program => program.Depth == 1)
            + SoundnessCosts.Programs().Count(program => program.Depth == 1)
            + SoundnessNames.Programs().Count(program => program.Depth == 1)
            + SoundnessDiscards.Programs().Count(program => program.Depth == 1),
            first.Count(program => program.Depth == 1));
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
