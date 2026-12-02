using Xunit;

namespace Marvel.Godot.Tests;

public sealed class PileWordingTests
{
    [Theory]
    [InlineData(0, "Encounter deck · empty")]
    [InlineData(1, "Encounter deck · 1 card")]
    [InlineData(2, "Encounter deck · 2 cards")]
    public void NamedPileCountAgreesWithItsNoun(int count, string expected) =>
        Assert.Equal(expected, PileWording.Named("Encounter deck", count));

    [Theory]
    [InlineData(1, "1 concealed card")]
    [InlineData(3, "3 concealed cards")]
    public void ConcealedCountAgreesWithItsNoun(int count, string expected) =>
        Assert.Equal(expected, PileWording.Concealed(count));

    [Theory]
    [InlineData(false, "Empty")]
    [InlineData(true, "Deck\nEmpty")]
    public void EmptyNamedPileReadsEmptyLikeEveryOtherEmptyPile(bool stacked, string expected)
    {
        Assert.Equal(expected, PileWording.NamedFace("Deck", 0, stacked));
        Assert.Equal("Deck\nEmpty", PileWording.EmptyFace("Deck"));
    }

    [Theory]
    [InlineData(false, "Discard · 4")]
    [InlineData(true, "4\nDiscard")]
    public void OccupiedNamedPileShowsItsCount(bool stacked, string expected) =>
        Assert.Equal(expected, PileWording.NamedFace("Discard", 4, stacked));

    [Theory]
    [InlineData(0, "Empty")]
    [InlineData(5, "5")]
    public void CompactCountSpellsAnEmptyPileAsEmpty(int count, string expected) =>
        Assert.Equal(expected, PileWording.Compact(count));

    [Theory]
    [InlineData("EncounterDiscardPile", "Discard")]
    [InlineData("DiscardPile", "Discard")]
    [InlineData("EncounterDeck", "Deck")]
    [InlineData("PlayerDeck", "Deck")]
    public void KindFollowsTheZone(string zone, string expected) =>
        Assert.Equal(expected, PileWording.Kind(zone));
}
