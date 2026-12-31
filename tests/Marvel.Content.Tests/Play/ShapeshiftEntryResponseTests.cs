using System.Text.Json;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Hulkling's held-out row (56029a), played: an upgrade paid for from hand enters play and the row answers it.</summary>
/// <remarks>
/// The row is read from the held-out file, so the scene holds the row a reader of the printed
/// card wrote and not a copy of it. The Shapeshift upgrades have no rows here: only their
/// kind, trait and controller are read.
/// </remarks>
public sealed class ShapeshiftEntryResponseTests
{
    private const string Hulkling = "56029a", HulkShape = "56033", ArmoredShape = "56034", Helicarrier = "01092";

    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [Rule("rr:enters-play")]
    [Rule("rr:forced.1")]
    [Rule("rr:first-player.3")]
    public void PlayingAShapeshiftUpgradeDiscardsEachOtherOneYouControlAndReadiesHulkling(int first, int second)
    {
        // 56029a: "After a Shapeshift upgrade enters play under your control, discard each other
        // Shapeshift upgrade you control and ready Hulkling."
        var (world, runner, seat) = Board();
        var old = world.CreateCard(HulkShape, world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var unrelated = world.CreateCard(Helicarrier, world.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0));
        var played = world.CreateCard(ArmoredShape, seat.Hand);
        seat.IdentityCard!.Exhaust();

        Assert.Equal(1, Play(world, runner, seat, played, first, second));

        Assert.Equal(DeckType.UpgradesArea, played.Area.Type);
        Assert.Equal(DeckType.DiscardPile, old.Area.Type);
        Assert.Equal(DeckType.SupportsArea, unrelated.Area.Type);
        Assert.True(seat.IdentityCard.Ready);
        Assert.Empty(world.Agenda.Outstanding);
    }

    [Fact]
    [Rule("rr:enters-play")]
    public void AnotherPlayersShapeshiftUpgradeIsNeitherAnsweredNorDiscarded()
    {
        // "under your control" and "you control": the other player's upgrade is not Hulkling's player's.
        var (world, runner, seat) = Board(players: 2);
        var theirs = world.CreateCard(HulkShape, world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(1), cardOwner: 1));
        var played = world.CreateCard(ArmoredShape, world.Seats[1].Hand);
        seat.IdentityCard!.Exhaust();

        Assert.Equal(0, Play(world, runner, world.Seats[1], played));

        Assert.Equal(DeckType.UpgradesArea, played.Area.Type);
        Assert.Equal(DeckType.UpgradesArea, theirs.Area.Type);
        Assert.False(seat.IdentityCard.Ready);
    }

    [Fact]
    [Rule("rr:enters-play")]
    public void AnUpgradeWithoutTheTraitIsNotAnswered()
    {
        var (world, runner, seat) = Board();
        var shape = world.CreateCard(HulkShape, world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var played = world.CreateCard("01035", seat.Hand);
        seat.IdentityCard!.Exhaust();

        Assert.Equal(0, Play(world, runner, seat, played));

        Assert.Equal(DeckType.UpgradesArea, shape.Area.Type);
        Assert.False(seat.IdentityCard.Ready);
    }

    private static int Play(World world, AbilityRunner runner, Seat seat, Card card, params int[] order)
    {
        int cost = int.Parse(world.Facts.Attributes(card.FaceId)["Cost"], System.Globalization.CultureInfo.InvariantCulture);
        var paying = Enumerable.Range(0, cost).Select(_ => world.CreateCard("01088", seat.Hand).ObjectId).ToArray();
        CardPlay.Play(world, world.Facts, runner, seat, card, paying, []);
        // rr:forced.1: forced responses "must be resolved when their triggering conditions are met",
        // so the player is not asked whether to use it. The row joins its two effects with "and",
        // and rr:first-player.3 has the first player order simultaneous effects: that is all that is asked.
        int asked = 0;
        while (Sequence.Work(world, world.Facts, runner, []) is Prompt prompt)
        {
            Assert.Equal(Question.Order, prompt.Asking);
            Assert.StartsWith(Hulkling, prompt.Label, StringComparison.Ordinal);
            Sequence.Answer(world, world.Facts, runner, prompt, new Decision(prompt.Affordances.Single().Id, order), []);
            asked++;
        }
        return asked;
    }

    private static (World World, AbilityRunner Runner, Seat Seat) Board(int players = 1)
    {
        var world = new World(Cards, players);
        for (int p = 0; p < players; p++)
        {
            var seat = world.CreateSeat($"p{p}");
            seat.IdentityCard = world.CreateCard(p == 0 ? "56029a,56029b" : "01001a,01001b", seat.Hero);
            seat.IdentityCard.TurnTo(p == 0 ? Hulkling : "01001a");
            for (int i = 0; i < 12; i++) world.CreateCard("01088", seat.Deck);
        }
        world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        world.CreateCard("01097a", world.AreaOf(DeckType.MainSchemesArea));
        for (int i = 0; i < 12; i++) world.CreateCard("01120", world.AreaOf(DeckType.EncounterDeck));
        var runner = new AbilityRunner(AbilityCatalog.Parse(HeldOutRow()));
        world.Abilities = runner;
        return (world, runner, world.Seats[0]);
    }

    private static string HeldOutRow()
    {
        using var file = JsonDocument.Parse(File.ReadAllText(
            RepositoryPaths.Repository("tests", "Marvel.Content.Tests", "Soundness", "held-out-cards.json")));
        return file.RootElement.GetProperty("samples").EnumerateArray()
            .SelectMany(sample => sample.GetProperty("cards").EnumerateArray())
            .Single(card => card.GetProperty("code").GetString() == Hulkling)
            .GetProperty("row").GetRawText();
    }
}
