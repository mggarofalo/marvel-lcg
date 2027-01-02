using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>How many printed cards nobody has written toward could be written in the DSL.</summary>
/// <remarks>
/// <c>blind-held-out-cards.json</c> is test data, not a dataset: sixty unimplemented cards drawn
/// by a seeded rule its notes state, each authored once from its printed text. The two samples
/// of <see cref="HeldOutCardTests"/> are rewritten as primitives land, so they measure the work
/// done on them; this one is frozen, so it measures the vocabulary. No row is rewritten by hand: a
/// digest of the cards holds them, and a class moves only when the ledger or the loader does.
/// The one change a row takes is the mechanical sweep that respells the shipped book when a
/// spelling is deleted, run over this file by the same script in the same change.
/// The sample, its freezing and the digest are our choices; no rule speaks of them.
/// </remarks>
public sealed class BlindHeldOutCardTests(ITestOutputHelper output)
{
    private static readonly string[] Types =
        ["Ally", "Event", "Upgrade", "Support", "Minion", "Treachery", "Attachment", "SideScheme", "Hero", "Villain"];

    // The computed class counts the sample is held to: class a may not fall below the first,
    // class d may not rise above the second. A row is never respelt by hand to keep them: when a
    // spelling a frozen row uses is removed from the DSL, the sweep that respells the book
    // respells the row, and a row the sweep cannot respell stops loading and raises the ceiling,
    // named in the change. 42001a Angel is class a because limitPerPhase is a
    // kernel word; 46029 Sauron and 16184 On the Hunt because activatingEnemy and the enemy
    // slot of giveAdditionalBoost are; 32043 Attack Training, 32094 Gauntlet Beam and 36033
    // Switchblade because attachTo is; 50009 The Iliad
    // because its Uses keyword is the card's fact and its row states only abilities; 40015
    // Fantomex because putIntoPlay names no place, the card's type giving it.
    private const int Authorable = 17;
    private const int Missing = 29;

    // SHA-256 of the sample's cards as System.Text.Json writes them without whitespace.
    private const string Frozen = "5F36960EC6D8F59BC508FA2953C4A1AF3C0B6B50F28AB4B633050AA7B55EF887";

    private static readonly Lazy<JsonDocument> Fixture = new(() => Read("blind-held-out-cards.json"));

    private static JsonElement Sample => Fixture.Value.RootElement.GetProperty("samples")[0];

    [Fact]
    public void TheSampleHoldsSixPrintedCardsOfEachTypeAndNoneOfTheOtherSamples()
    {
        using var printed = JsonDocument.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));
        var types = printed.RootElement.GetProperty("cards").EnumerateArray()
            .ToDictionary(card => card.GetProperty("card_id").GetString()!, card => card.GetProperty("type").GetString());
        using var others = Read("held-out-cards.json");
        var taken = others.RootElement.GetProperty("samples").EnumerateArray()
            .SelectMany(sample => sample.GetProperty("cards").EnumerateArray())
            .Select(card => Text(card, "code")).ToHashSet(StringComparer.Ordinal);

        var cards = Cards();
        Assert.Equal(Types.Select(type => (type, 6)), Types.Select(type => (type, cards.Count(card => Text(card, "type") == type))));
        Assert.All(cards, card => Assert.Equal(Text(card, "type"), types[Text(card, "code")]));
        Assert.All(cards, card => Assert.True(taken.Add(Text(card, "code")), Text(card, "code")));
    }

    [Fact]
    public void NoCardOfTheSampleHasChangedSinceItWasAuthored()
    {
        string cards = JsonSerializer.Serialize(Sample.GetProperty("cards"));
        string digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(cards)));
        Assert.True(Frozen == digest,
            $"blind-held-out-cards.json is frozen: its rows are not respelt when a primitive lands. The cards now digest to {digest}.");
    }

    [Fact]
    public void TheClassCountsComputedFromTheFrozenRowsDoNotWorsen()
    {
        var classes = Cards().Select(card => (Code: Text(card, "code"), Class: HeldOutClass.Of(card))).ToList();
        foreach (var (code, grade) in classes)
            output.WriteLine($"blind {code} {grade.Class} legacy=[{string.Join(",", grade.Legacy)}]"
                + (grade.Refusal is null ? "" : " refused: " + grade.Refusal));
        int authorable = classes.Count(card => card.Class.Class == "a"), missing = classes.Count(card => card.Class.Class == "d");
        output.WriteLine($"blind: a {authorable}, c {classes.Count - authorable - missing}, d {missing}");

        Assert.True(authorable >= Authorable, $"{authorable} class a cards, fewer than {Authorable}");
        Assert.True(missing <= Missing, $"{missing} class d cards, more than {Missing}");
    }

    private static JsonDocument Read(string file) => JsonDocument.Parse(File.ReadAllText(
        RepositoryPaths.Repository("tests", "Marvel.Content.Tests", "Soundness", file)));

    private static List<JsonElement> Cards() => [.. Sample.GetProperty("cards").EnumerateArray()];

    private static string Text(JsonElement element, string field) => element.GetProperty(field).GetString()!;
}
