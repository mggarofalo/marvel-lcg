using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class DeclaredDeckRevealTests
{
    [Theory]
    [InlineData("experimental_weapons_deck")]
    [InlineData("side_scheme_deck")]
    [Rule("rr:reveal.step.4")]
    public void TheTopOfAShippedDeclaredDeckUsesTheEncounterRevealProcedure(string deck)
    {
        // Synthetic Core cards isolate the declared-deck forms from expansion admission.
        // rr:reveal.step.4: "If a player is instructed by card text to reveal an encounter card
        // from the encounter deck or any other game area, this same resolution procedure applies."
        Card? source = null;
        Card? encounter = null;
        Card? unrelated = null;
        var runner = Runner(AuthoredCards.AuntMay, "Action", "{\"reveal\":{\"topOf\":{\"area\":\"" + deck + "\"}}}",
            cost: """{"exhaust":"this"}""", includeAuthored: true);
        var (game, world) = Playing(board =>
        {
            ShippedAreas.Bring(board);
            source = InPlay(board, AuthoredCards.AuntMay);
            encounter = board.CreateCard(AuthoredCards.BombScare, board.DeclaredArea(deck));
            unrelated = board.CreateCard(AuthoredCards.HydraBomber, board.AreaOf(DeckType.AsideDeck));
        }, abilities: runner);
        var action = Assert.Single(game.Pending!.Affordances, offer => offer.AnchorId == source!.ObjectId);

        game.Resolve(Decision.Take(action.Id));

        Assert.Empty(world.DeclaredArea(deck).Cards);
        Assert.Equal(DeckType.DeclaredDeck, world.DeclaredArea(deck).Type);
        Assert.Equal(DeckType.AsideDeck, unrelated!.Area.Type);
        Assert.Equal(DeckType.SideSchemesArea, encounter!.Area.Type);
        Assert.True(encounter.FaceUp);
        // Bomb Scare starts with 2 and reveals with an additional 1 per hero.
        Assert.Equal(3, encounter.Tokens.GetValueOrDefault("k_threat"));
    }
}
