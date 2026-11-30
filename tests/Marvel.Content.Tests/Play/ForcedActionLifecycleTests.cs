using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class ForcedActionLifecycleTests
{
    private const string Helicarrier = "01092";

    [Rule("rr:action.2")]
    [Fact]
    public void AForcedActionSatisfiedLastRoundIsOwedAgainThisRound()
    {
        // rr:action.2: a Forced Action "must be resolved by the player during
        // the player phase". Resolving it once satisfies one player phase, and
        // the next round's player phase owes it again.
        var runner = Runner(AuthoredCards.AuntMay, "ForcedAction", """{ "draw": { "player": "you", "count": 1 } }""", includeAuthored: true);
        var (game, _) = Playing(board => InPlay(board, AuthoredCards.AuntMay), abilities: runner);

        game.Resolve(Decision.Decline);
        Assert.True(game.IsForcedResolutionPrompt);
        game.Resolve(Decision.Take(Assert.Single(game.Pending!.Affordances).Id));
        Assert.Equal(GamePhase.EndPhase, game.Phase);
        ToNextRound(game);

        game.Resolve(Decision.Decline);

        Assert.Equal(2, game.Round);
        Assert.Equal(GamePhase.PlayerTurn, game.Phase);
        Assert.True(game.IsForcedResolutionPrompt);
        Assert.False(game.Pending!.Cancellable);
    }

    [Rule("rr:action.2")]
    [Rule("rr:player-turn.6")]
    [Fact]
    public void OwedForcedActionsOfferNoOffTurnMenu()
    {
        // rr:player-turn.6 lets another player trigger an Action "during the
        // active player's turn". Once every turn has ended, the phase-boundary
        // Forced Action question is no turn, so nobody else is offered a menu.
        var runner = new AbilityRunner(AbilityCatalog.Parse($$"""
            { "cards": [
              { "card": "{{AuthoredCards.AuntMay}}", "abilities": [
                { "trigger": { "event": "WhenActionTriggered", "timing": "ForcedAction", "subject": "game" },
                  "effect": { "draw": { "player": "you", "count": 1 } } } ] },
              { "card": "{{Helicarrier}}", "abilities": [
                { "trigger": { "event": "WhenActionTriggered", "timing": "Action", "subject": "game" },
                  "effect": { "draw": { "player": "you", "count": 1 } } } ] }
            ] }
            """));
        Card? helicarrier = null;
        var (game, _) = Playing(board =>
        {
            InPlay(board, AuthoredCards.AuntMay);
            helicarrier = board.CreateCard(Helicarrier,
                board.AreaOf(DeckType.SupportsArea, PlayArea.Of(1), cardOwner: 1));
        }, heroes: ["spider_man", "captain_marvel"], abilities: runner);
        Assert.Contains(game.PromptFor(1)!.Affordances, option => option.AnchorId == helicarrier!.ObjectId);

        game.Resolve(Decision.Decline);
        game.Resolve(Decision.Decline);

        Assert.True(game.IsForcedResolutionPrompt);
        Assert.Equal(0, game.Pending!.Player);
        Assert.Same(game.Pending, game.PromptFor(0));
        Assert.Null(game.PromptFor(1));
    }

    private static void ToNextRound(Game game)
    {
        int round = game.Round;
        for (int step = 0; game.Round == round && game.Pending is { } asked && step < 50; step++)
            game.Resolve(Answer(game, asked));
        Assert.Equal(round + 1, game.Round);
    }

    private static Decision Answer(Game game, Prompt asked)
    {
        if (asked.Affordances.SingleOrDefault(option => option.Verb == Game.EndPhaseVerb) is { } discard)
        {
            // rr:end-of-player-phase.step.1: discard down to hand size.
            var seat = game.State.Seats[asked.Player];
            long limit = PhaseEnd.HandSize(game.State, seat, game.State.Facts);
            int[] excess = [.. seat.Hand.Cards.Take(Math.Max(0, seat.Hand.Cards.Count - (int)limit))
                .Select(card => card.ObjectId)];
            return Decision.Take(discard.Id, excess, []);
        }
        return asked.Cancellable || asked.Affordances.Count == 0
            ? Decision.Decline : Decision.Take(asked.Affordances[0].Id);
    }
}
