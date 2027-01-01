using System.Text.Json;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>How many printed cards the engine has never seen could be written in the DSL today.</summary>
/// <remarks>
/// <c>held-out-cards.json</c> is test data, not a dataset: two samples of sixty unimplemented
/// cards drawn by one fixed rule at two sets of offsets. Every card has a row, the most faithful
/// one the DSL allows written from its printed text alone, and the primitives its text needs that
/// no word provides. Its class is computed from that row (<see cref="HeldOutClass"/>), not set by
/// hand. Rows for the first sample were authored against the DSL; nobody tunes the second toward
/// passing, so it measures a kernel no one has tuned to it. A sample's counts may only improve:
/// class a only grows and class d only shrinks.
/// </remarks>
public sealed class HeldOutCardTests(ITestOutputHelper output)
{
    private static readonly string[] Types =
        ["Ally", "Event", "Upgrade", "Support", "Minion", "Treachery", "Attachment", "SideScheme", "Hero", "Villain"];

    // The computed class counts of each sample when last reviewed: (class a, class d).
    private static readonly Dictionary<string, (int Authorable, int Missing)> Recorded = new(StringComparer.Ordinal)
    {
        ["authored"] = (22, 25),
        ["untuned"] = (24, 24),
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
    public void TheClassCountsComputedFromEachSamplesRowsOnlyImprove()
    {
        var failures = new List<string>();
        foreach (var sample in Samples)
        {
            string name = Text(sample, "name");
            var classes = Cards(sample).Select(card => (Code: Text(card, "code"), Class: HeldOutClass.Of(card))).ToList();
            foreach (var (code, grade) in classes)
                output.WriteLine($"{name} {code} {grade.Class} legacy=[{string.Join(",", grade.Legacy)}]"
                    + (grade.Refusal is null ? "" : " refused: " + grade.Refusal));
            int authorable = classes.Count(card => card.Class.Class == "a"), missing = classes.Count(card => card.Class.Class == "d");
            output.WriteLine($"{name}: a {authorable}, c {classes.Count - authorable - missing}, d {missing}");

            var (floor, ceiling) = Recorded[name];
            if (authorable < floor) failures.Add($"{name}: {authorable} class a cards, fewer than {floor}");
            if (missing > ceiling) failures.Add($"{name}: {missing} class d cards, more than {ceiling}");
        }
        Assert.Empty(failures);
    }

    private static List<JsonElement> Cards(JsonElement sample) => [.. sample.GetProperty("cards").EnumerateArray()];

    private static string Text(JsonElement element, string field) => element.GetProperty(field).GetString()!;
}
