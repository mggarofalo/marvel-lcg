using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.State;

/// <summary>
/// Every quantity a card holds changes <c>World.Digest()</c>, on real printed cards.
/// </summary>
/// <remarks>
/// The digest is the comparison replay and determinism rest on, so a change it
/// cannot see lets two different boards share one digest
/// (<c>docs/state-digest-v4.md</c>).
/// </remarks>
public sealed class DigestCoverageTests
{
    private const string Identity = "01001b";   // Peter Parker
    private const string Ally = "01002";        // Black Cat, 2 hit points
    private const string Support = "01092";     // Helicarrier
    private const string MainScheme = "01097a"; // The Break-In!
    private const string SideScheme = "01107";  // Breakin' & Takin'

    private static readonly CardCatalog Cards =
        CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    [Rule("rr:remaining-hit-points.2")]
    [Fact]
    public void AnAllyRecordsItsRemainingHitPoints()
    {
        // "To calculate remaining hit points for an ally or minion, start with the
        // character's maximum hit points ... and subtract their sustained damage."
        var (world, ally) = Board(Ally, DeckType.HeroArea);
        Assert.Equal(2, Fields(world, ally)["health"]);

        ally.TakeDamage(1);

        Assert.Equal(1, Fields(world, ally)["health"]);
    }

    [Rule("rr:all-purpose-counter.1")]
    [Theory]
    [InlineData(Ally, DeckType.HeroArea, "c_web")]
    [InlineData(Identity, DeckType.HeroArea, "c_arrow")]
    [InlineData(Ally, DeckType.HeroArea, "k_threat")]
    [InlineData(Support, DeckType.HeroArea, "k_threat")]
    [InlineData(SideScheme, DeckType.SideSchemesArea, "k_threat")]
    [InlineData(MainScheme, DeckType.MainSchemesArea, "k_acceleration")]
    public void EveryHeldTokenIsRecorded(string face, DeckType area, string key)
    {
        // "All-purpose counters are considered tokens for all game purposes." A
        // counter no card kind registers is still on the card.
        var (world, card) = Board(face, area);
        string before = world.Digest().Canonical();

        card.PlaceTokens(key, 2);

        Assert.NotEqual(before, world.Digest().Canonical());
        Assert.Equal(2, Fields(world, card)[key]);
    }

    [Rule("rr:all-purpose-counter.1")]
    [Fact]
    public void AnEmptiedCounterStaysOnTheWireAtZero()
    {
        // Engine choice, the same one a registered pool makes: a key once held
        // is written at zero, so an emptied counter differs from one never held.
        var (world, ally) = Board(Ally, DeckType.HeroArea);
        string never = world.Digest().Canonical();

        ally.PlaceTokens("c_web", 1);
        ally.PlaceTokens("c_web", -1);

        Assert.Equal(0, Fields(world, ally)["c_web"]);
        Assert.NotEqual(never, world.Digest().Canonical());
    }

    [Fact]
    public void AHeldKeyAnotherSourceClaimsIsRefused()
    {
        // A token spelled like a trait would otherwise silently replace it.
        var (world, ally) = Board(Ally, DeckType.HeroArea);

        ally.PlaceTokens("t_HERO_FOR_HIRE", 1);

        var thrown = Assert.Throws<InvalidOperationException>(() => world.Digest());
        Assert.Contains("t_HERO_FOR_HIRE", thrown.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ARegisteredPoolIsWrittenOnce()
    {
        // A main scheme registers `k_threat` once in play; the held
        // count fills that key rather than being merged a second time.
        var (world, scheme) = Board(MainScheme, DeckType.MainSchemesArea);

        scheme.PlaceTokens("k_threat", 3);

        Assert.Equal(3, Fields(world, scheme)["k_threat"]);
    }

    private static (World World, Card Card) Board(string face, DeckType area)
    {
        var world = new World(Cards, 1);
        world.CreateSeat("player");
        world.Seats[0].IdentityCard = world.CreateCard(Identity, world.Seats[0].Hero);
        var card = face == Identity
            ? world.Seats[0].IdentityCard
            : world.CreateCard(face, area == DeckType.HeroArea ? world.Seats[0].Hero : world.AreaOf(area));
        return (world, card);
    }

    private static IReadOnlyDictionary<string, long> Fields(World world, Card card) =>
        world.Digest().Cards.Single(record => record.Id == card.ObjectId).Fields;
}
