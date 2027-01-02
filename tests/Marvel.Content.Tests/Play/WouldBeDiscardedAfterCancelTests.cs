using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>A would-be-discarded step scheduled by an effect that first cancelled the step it interrupts.</summary>
public sealed class WouldBeDiscardedAfterCancelTests
{
    [Rule("rr:interrupt.3.1")]
    [Rule("rr:then.1")]
    [Fact]
    public void WebbedUpsOwnDiscardWaitsForAWindowAfterItCancelledTheAttack()
    {
        // Webbed Up cancels the attack and then discards itself in one effect.
        // With an interrupt waiting for that discard (rr:interrupt.3.1), the
        // discard is a step scheduled after the attack's own step was cancelled.
        // The interrupt moves Webbed Up elsewhere, and "Then, stun that enemy"
        // still resolves (ruling:9abcb89111e37613; rr:then.1).
        var board = CardsInWindowsTests.Attacking();
        var world = board.World;
        var book = System.Text.Json.Nodes.JsonNode.Parse(
            File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")))!;
        book["cards"]!.AsArray().Single(card => (string?)card!["card"] == "02049")!["abilities"] =
            System.Text.Json.Nodes.JsonNode.Parse("""
                [{"trigger":{"event":"WhenCardWouldBeDiscardedFromPlay","timing":"ForcedInterrupt","would":true},
                  "effect":{"moveCard":{"card":"trigger.subject","to":"removedFromGame"}}}]
                """);
        var abilities = new AbilityRunner(Marvel.Cards.Dsl.AbilityCatalog.Parse(book.ToJsonString()));
        world.Abilities = abilities;
        var rhino = world.TheCardIn(DeckType.VillainArea)!;
        CardPlacement.Arrange(board.Charge, world.AreaOf(DeckType.EncounterDiscardPile));
        world.CreateCard("02049", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var webbed = world.CreateCard(AuthoredCards.WebbedUp, world.Seats[0].Hand);
        World.MoveToTop(webbed, world.AreaOf(DeckType.UpgradesArea, rhino.Area.PlayArea, rhino.ObjectId));

        var asked = Sequence.Work(world, world.Facts, abilities, []);

        Assert.Null(asked);
        Assert.Equal(DeckType.RemovedArea, webbed.Area.Type);
        Assert.True(Statuses.Has(world, rhino, Statuses.Stunned));
        Assert.Null(world.Attack);
        Assert.False(world.Agenda.IsBusy);
    }
}
