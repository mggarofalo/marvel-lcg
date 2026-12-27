using Marvel.Cards.Dsl;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;
public sealed class ActionAbilityProjectedMovementChosenBindingRemembersTheTests
{
    [Rule("rr:in-play-and-out-of-play.4")]
    [Fact]
    public void ChosenBindingRemembersTheAreaWhereItWasSelected()
    {
        // `chosen` is an express reference to the selected in-play card, not
        // permission to follow it into a later out-of-play area. Its selection
        // origin therefore survives the first component's hand move.
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "chooseCard": {
              "from": { "titled": "Helicarrier" },
              "effect": { "seq": [
                { "moveCard": {"cards": "chosen", "to": "ownerHand"} },
                { "discard": "chosen" }
              ] }
            } }
            """);
        Card? source = null;
        Card? target = null;
        var(game, _) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            target = InPlay(board, "01092");
        }, hero: true, abilities: runner);
        var action = Assert.Single(game.Pending!.Affordances, option => option.Verb == Game.ActionVerb && option.AnchorId == source!.ObjectId);
        game.Resolve(Decision.Take(action.Id));
        game.Resolve(Decision.Take(target!.ObjectId));
        Assert.Equal(DeckType.HandsArea, target.Area.Type);
    }

    [Rule("rr:in-play-and-out-of-play.4")]
    [Rule("rr:removed-from-the-game")]
    [Fact]
    public void AreaNamedSelectorCanRemoveAnOutOfPlayCard()
    {
        // The selection expressly names the encounter discard pile, so the ability
        // may affect its matching out-of-play card. This is distinct from a
        // stale binding that merely follows a target after an earlier move.
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "moveCard": {"card": { "select": {
              "in": "encounterDiscardPile", "title": "Hydra Mercenary"
            } }, "to": "removedFromGame"} }
            """, cost: """{ "exhaust": "this" }""");
        Card? source = null;
        Card? target = null;
        var(game, world) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            target = board.CreateCard("01101", board.AreaOf(DeckType.EncounterDiscardPile));
        }, hero: true, abilities: runner);
        var action = Assert.Single(game.Pending!.Affordances, option => option.Verb == Game.ActionVerb && option.AnchorId == source!.ObjectId);
        game.Resolve(Decision.Take(action.Id));
        Assert.Equal(DeckType.RemovedArea, target!.Area.Type);
        Assert.Contains(target, world.AreaOf(DeckType.RemovedArea).Cards);
        Assert.False(source!.Ready);
    }

    [Rule("rr:cost.6")]
    [Rule("rr:search.1")]
    [Fact]
    public void AmbiguousOutOfPlayRemovalRaisesBeforeActionCost()
    {
        // A singular remove node cannot choose between two matching search
        // results. The ambiguity is found while the action is offered, before
        // its exhaust cost can change the source.
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "moveCard": {"card": { "select": {
              "in": "encounterDiscardPile", "title": "Hydra Mercenary"
            } }, "to": "removedFromGame"} }
            """, cost: """{ "exhaust": "this" }""");
        Card? source = null;
        Assert.Throws<RulesNotImplementedException>(() => Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            board.CreateCard("01101", board.AreaOf(DeckType.EncounterDiscardPile));
            board.CreateCard("08028", board.AreaOf(DeckType.EncounterDiscardPile));
        }, hero: true, abilities: runner));
        Assert.True(source!.Ready);
    }

    [Rule("rr:cost.6")]
    [Rule("rr:search.1")]
    [Fact]
    public void EarlierMoveCannotCreateRemovalAmbiguityAfterActionCost()
    {
        // The first component would add a second Hydra Mercenary to the named
        // discard pile. The singular second component cannot choose between
        // them, so the engine refuses the action before its exhaust cost or
        // the first discard changes the board.
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "seq": [
              { "discard": { "titled": "Hydra Mercenary" } },
              { "moveCard": {"card": { "select": {
                "in": "encounterDiscardPile", "title": "Hydra Mercenary"
              } }, "to": "removedFromGame"} }
            ] }
            """, cost: """{ "exhaust": "this" }""");
        Card? source = null;
        Card? inPlay = null;
        Card? discarded = null;
        Assert.Throws<RulesNotImplementedException>(() => Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            inPlay = board.CreateCard("01101", board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
            discarded = board.CreateCard("08028", board.AreaOf(DeckType.EncounterDiscardPile));
        }, hero: true, abilities: runner));
        Assert.True(source!.Ready);
        Assert.Equal(DeckType.EngagedEnemiesArea, inPlay!.Area.Type);
        Assert.Equal(DeckType.EncounterDiscardPile, discarded!.Area.Type);
    }

    [Rule("rr:cost.6")]
    [Rule("rr:search.1")]
    [Fact]
    public void EarlierMoveCannotCreateDiscardAmbiguityAfterActionCost()
    {
        // Every singular out-of-play consumer has the same atomicity boundary.
        // The move would need a player choice after the discard adds a
        // matching card, so the action is refused before either component or
        // its exhaust cost runs.
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "seq": [
              { "discard": { "titled": "Hydra Mercenary" } },
              { "moveCard": { "card": { "select": {
                "in": "encounterDiscardPile", "title": "Hydra Mercenary"
              } }, "to": "removedFromGame" } }
            ] }
            """, cost: """{ "exhaust": "this" }""");
        Card? source = null;
        Card? inPlay = null;
        Assert.Throws<RulesNotImplementedException>(() => Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            inPlay = board.CreateCard("01101", board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
            board.CreateCard("08028", board.AreaOf(DeckType.EncounterDiscardPile));
        }, hero: true, abilities: runner));
        Assert.True(source!.Ready);
        Assert.Equal(DeckType.EngagedEnemiesArea, inPlay!.Area.Type);
    }

    [Rule("rr:cost.6")]
    [Rule("rr:search.1")]
    [Fact]
    public void ASearchThatFindsTwoCopiesAsksOnceItsCostIsPaid()
    {
        // rr:search.1: "If a player finds multiple cards that satisfy the criteria of a search,
        // the player chooses among those options." What the areas hold is read once the search
        // resolves, after the cost (rr:cost.6), so the offer does not depend on it.
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "search": {
              "in": [ "encounterDeck", "encounterDiscardPile" ],
              "for": { "title": "Hydra Mercenary" },
              "then": { "moveCard": { "card": "chosen", "to": "removedFromGame" } }
            } }
            """, cost: """{ "exhaust": "this" }""");
        Card? source = null;
        Card? inDeck = null;
        Card? discarded = null;
        var(game, _) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            inDeck = board.CreateCard("08028", board.AreaOf(DeckType.EncounterDeck));
            discarded = board.CreateCard("08028", board.AreaOf(DeckType.EncounterDiscardPile));
        }, hero: true, abilities: runner);
        Assert.True(source!.Ready);
        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == source.ObjectId);
        var searched = game.Resolve(Decision.Take(action.Id));
        // The search is published once, when it begins; describing its question publishes nothing.
        Assert.Single(searched.Information, signal => signal.Kind == InformationKind.Search);
        Assert.False(source.Ready);
        Assert.Equal(Question.Element, game.Pending!.Asking);
        Assert.Contains(game.Pending.Affordances, option => option.AnchorId == inDeck!.ObjectId);
        Assert.Contains(game.Pending.Affordances, option => option.AnchorId == discarded!.ObjectId);
        Assert.All(game.Pending.Affordances, option => Assert.Equal("Hydra Mercenary", option.DisplayLabel));
        Assert.DoesNotContain(game.Resolve(Decision.Take(discarded!.ObjectId)).Information, signal => signal.Kind == InformationKind.Search);
        Assert.Equal(DeckType.RemovedArea, discarded.Area.Type);
        Assert.Equal(DeckType.EncounterDeck, inDeck!.Area.Type);
    }

    [Rule("rr:choose-option.2")]
    [Rule("rr:search.1")]
    [Fact]
    public void ChoiceFiltersAnOptionThatWouldMakeTheSuffixAmbiguous()
    {
        // The discard option is locally legal but would add a second matching
        // card before the singular suffix. It is filtered while the harmless
        // draw remains available, before either option changes the board.
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "seq": [
              { "choose": { "options": [
                { "discard": { "titled": "Hydra Mercenary" } },
                { "draw": { "player": "you", "count": 1 } }
              ] } },
              { "moveCard": {"card": { "select": {
                "in": "encounterDiscardPile", "title": "Hydra Mercenary"
              } }, "to": "removedFromGame"} }
            ] }
            """, cost: """{ "exhaust": "this" }""");
        Card? source = null;
        Card? inPlay = null;
        var(game, _) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            inPlay = board.CreateCard("01101", board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
            board.CreateCard("08028", board.AreaOf(DeckType.EncounterDiscardPile));
        }, hero: true, abilities: runner);
        var action = Assert.Single(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        game.Resolve(Decision.Take(action.Id));
        Assert.DoesNotContain(game.Pending!.Affordances, option => option.Id == 0);
        Assert.Contains(game.Pending.Affordances, option => option.Id == 1);
        Assert.Equal(DeckType.EngagedEnemiesArea, inPlay!.Area.Type);
    }

    [Rule("rr:cost.6")]
    [Rule("rr:choose-option.2")]
    [Fact]
    public void ChoiceWithNoContinuationSafeOptionIsNotOfferedBeforeCost()
    {
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            { "seq": [
              { "choose": { "options": [
                { "discard": { "titled": "Hydra Mercenary" } },
                { "discard": { "titled": "Hydra Mercenary" } }
              ] } },
              { "moveCard": {"card": { "select": {
                "in": "encounterDiscardPile", "title": "Hydra Mercenary"
              } }, "to": "removedFromGame"} }
            ] }
            """, cost: """{ "exhaust": "this" }""");
        Card? source = null;
        var(game, _) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            board.CreateCard("01101", board.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
            board.CreateCard("08028", board.AreaOf(DeckType.EncounterDiscardPile));
        }, hero: true, abilities: runner);
        Assert.DoesNotContain(game.Pending!.Affordances, option => option.AnchorId == source!.ObjectId);
        Assert.True(source!.Ready);
    }
}
