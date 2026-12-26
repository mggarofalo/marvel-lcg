using System.Text.Json;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>How many printed cards the engine has never seen could be written in the DSL today.</summary>
/// <remarks>
/// <c>held-out-cards.json</c> is test data, not a dataset: two samples of sixty unimplemented
/// cards drawn by one fixed rule at two sets of offsets. Each card's class was authored by
/// reading its printed text against the DSL vocabulary, not by running a game. Rows were
/// written for the first sample only, and the loader is run on them here; nobody authors
/// against the second, so it measures a kernel no one has tuned to it. A class may only
/// improve: class a only grows and class d only shrinks.
/// </remarks>
public sealed class HeldOutCardTests
{
    private static readonly string[] Types =
        ["Ally", "Event", "Upgrade", "Support", "Minion", "Treachery", "Attachment", "SideScheme", "Hero", "Villain"];

    // Class b, kernel words the loader refuses, is decided only by running the loader.
    private static readonly string[] Classes = ["a", "c", "d"];

    // The class counts each sample was classified with: (class a, class d).
    private static readonly Dictionary<string, (int Authorable, int Missing)> Recorded = new(StringComparer.Ordinal)
    {
        ["authored"] = (3, 38),
        ["untuned"] = (4, 25),
    };

    private static readonly Lazy<JsonDocument> Fixture = new(() => JsonDocument.Parse(File.ReadAllText(
        RepositoryPaths.Repository("tests", "Marvel.Content.Tests", "Soundness", "held-out-cards.json"))));

    private static IEnumerable<JsonElement> Samples => Fixture.Value.RootElement.GetProperty("samples").EnumerateArray();

    [Fact]
    public void EachSampleHoldsSixPrintedCardsOfEachTypeAndTheSamplesShareNone()
    {
        using var printed = JsonDocument.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));
        var types = printed.RootElement.GetProperty("cards").EnumerateArray()
            .ToDictionary(card => card.GetProperty("card_id").GetString()!, card => card.GetProperty("type").GetString());
        var codes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var sample in Samples)
        {
            var cards = Cards(sample);
            Assert.Equal(Types.Select(type => (type, 6)), Types.Select(type => (type, cards.Count(card => Text(card, "type") == type))));
            Assert.All(cards, card => Assert.Equal(Text(card, "type"), types[Text(card, "code")]));
            Assert.All(cards, card => Assert.True(codes.Add(Text(card, "code")), Text(card, "code")));
        }
    }

    [Fact]
    public void TheClassCountsOfEachSampleOnlyImprove()
    {
        foreach (var sample in Samples)
        {
            string name = Text(sample, "name");
            var cards = Cards(sample);
            Assert.All(cards, card => Assert.Contains(Text(card, "class"), Classes));
            // Class a needs nothing; class c needs only words that exist; class d lacks a primitive.
            Assert.All(cards.Where(card => Text(card, "class") == "a"), card => Assert.Empty(Words(card, "legacy").Concat(Words(card, "missing"))));
            Assert.All(cards.Where(card => Text(card, "class") == "c"), card => Assert.Empty(Words(card, "missing")));
            Assert.All(cards.Where(card => Text(card, "class") == "d"), card => Assert.NotEmpty(Words(card, "missing")));

            var (authorable, missing) = Recorded[name];
            Assert.True(cards.Count(card => Text(card, "class") == "a") >= authorable, $"{name}: fewer class a cards than {authorable}");
            Assert.True(cards.Count(card => Text(card, "class") == "d") <= missing, $"{name}: more class d cards than {missing}");
        }
    }

    [Fact]
    public void EveryAuthoredRowLoadsOrIsRefusedAsRecorded()
    {
        // A row is the part of the card the DSL can express; a class a row is all of it, so it loads.
        var authored = Samples.Single(sample => Text(sample, "name") == "authored");
        foreach (var card in Cards(authored))
        {
            bool lowers = card.GetProperty("lowers").GetBoolean();
            string? refusal = Refusal(card.GetProperty("row").GetRawText());
            Assert.True(lowers == refusal is null, $"{Text(card, "code")}: recorded lowers={lowers}, loader said {refusal ?? "OK"}");
            Assert.True(Text(card, "class") != "a" || lowers, $"{Text(card, "code")} is class a and does not load");
        }
    }

    private static string? Refusal(string row)
    {
        try
        {
            _ = new AbilityRunner(AbilityLowering.Book(AbilityCatalog.Parse(row)));
            return null;
        }
        catch (AbilityException error)
        {
            return error.Message;
        }
    }

    private static List<JsonElement> Cards(JsonElement sample) => [.. sample.GetProperty("cards").EnumerateArray()];

    private static string Text(JsonElement element, string field) => element.GetProperty(field).GetString()!;

    private static IEnumerable<string> Words(JsonElement card, string field) =>
        card.GetProperty(field).EnumerateArray().Select(word => word.GetString()!);
}
