using System.Text.Json;
using Marvel.Content.Tests.Play;
using Marvel.Rules.Play;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Cards;

/// <summary>Holds the book to stating the Uses keyword nowhere but in the card's own fact.</summary>
/// <remarks>
/// The lowering holds no card facts, so it cannot refuse a <c>startingCounters</c> field on a
/// card that prints Uses; the engine raises when such a card's pool is read. This gate is what
/// keeps the shipped book from reaching that raise.
/// </remarks>
public sealed class UsesFactTests
{
    private static readonly Dictionary<string, string?> PrintedUses = Printed();

    [Rule("rr:uses-x-type")]
    [Fact]
    public void NoRowWritesAPoolOnACardThatPrintsUses()
    {
        // "Enters play with N counters" is a printed sentence on a card with no Uses keyword:
        // such a pool is not discarded at zero.
        var pools = AuthoredCards.Book.CounterPools!;

        Assert.Equal(9, pools.Count);
        Assert.All(pools, pair =>
        {
            Assert.False(pair.Value.Uses, pair.Key);
            Assert.Null(Reveal.Uses(ActionAbilityCoreFixtures.CardCatalogData.Attributes(pair.Key)));
        });
    }

    [Rule("rr:uses-x-type")]
    [Rule("rr:per-player-icon")]
    [Fact]
    public void EveryAuthoredCardThatPrintsUsesTakesItsPoolFromTheFact()
    {
        var uses = AuthoredCards.Book.Authored.Where(PrintedUses.ContainsKey).OrderBy(card => card, StringComparer.Ordinal).ToList();

        Assert.Equal(16, uses.Count);
        Assert.All(uses, card => Assert.True(
            Reveal.Uses(ActionAbilityCoreFixtures.CardCatalogData.Attributes(card)) is { Uses: true } pool
            && pool.StartingFor(1) > 0, card));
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
