using System.Text.Json;
using Marvel.Content.Tests.Play;
using Marvel.Rules.Play;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Cards;

/// <summary>Holds each row that restates the Uses keyword to the card's own printed fact.</summary>
/// <remarks>
/// A row's <c>startingCounters</c> wins over the card's Uses attribute when both are present, so
/// a row that disagreed with its card would silently change the card. The row field is an
/// authored copy of a printed keyword; this gate is what holds the copy to the print.
/// </remarks>
public sealed class UsesFactTests
{
    private static readonly Dictionary<string, string?> PrintedUses = Printed();

    [Rule("rr:uses-x-type")]
    [Rule("rr:per-player-icon")]
    [Fact]
    public void EveryRowThatRestatesUsesEqualsItsCardsFact()
    {
        var restating = AuthoredCards.Book.CounterPools!.Where(pair => pair.Value.Uses)
            .OrderBy(pair => pair.Key, StringComparer.Ordinal).ToList();

        Assert.Equal(16, restating.Count);
        Assert.All(restating, pair =>
        {
            var fact = Reveal.Uses(ActionAbilityCoreFixtures.CardCatalogData.Attributes(pair.Key));
            Assert.Equal(fact, pair.Value);
            Assert.All(Enumerable.Range(1, 4), players =>
                Assert.Equal(fact!.StartingFor(players), pair.Value.StartingFor(players)));
        });
    }

    [Rule("rr:uses-x-type")]
    [Fact]
    public void NoRowPlacesCountersWithoutUsesOnACardThatPrintsUses()
    {
        // "Enters play with N counters" is a printed sentence on a card with no Uses keyword:
        // such a pool is not discarded at zero.
        var plain = AuthoredCards.Book.CounterPools!.Where(pair => !pair.Value.Uses).Select(pair => pair.Key).ToList();

        Assert.Equal(9, plain.Count);
        Assert.All(plain, card => Assert.Null(Reveal.Uses(ActionAbilityCoreFixtures.CardCatalogData.Attributes(card))));
    }

    [Rule("rr:uses-x-type")]
    [Fact]
    public void EveryPrintedUsesKeywordIsASpellingTheReaderTakes()
    {
        // Every card in the pool, whether or not the book has a row for it.
        Assert.Equal(86, PrintedUses.Count);
        Assert.All(PrintedUses, pair => Assert.True(
            Reveal.Uses(new Dictionary<string, string>(StringComparer.Ordinal) { ["Uses"] = pair.Value! }) is { Uses: true } pool
            && pool.StartingFor(1) > 0, pair.Key));
    }

    private static Dictionary<string, string?> Printed()
    {
        using var cards = JsonDocument.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));
        return cards.RootElement.GetProperty("cards").EnumerateArray()
            .Where(card => card.TryGetProperty("attributes", out var attributes)
                && attributes.ValueKind == JsonValueKind.Object && attributes.TryGetProperty("Uses", out _))
            .ToDictionary(card => card.GetProperty("card_id").GetString()!,
                card => card.GetProperty("attributes").GetProperty("Uses").GetString(), StringComparer.Ordinal);
    }
}
