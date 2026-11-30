using Marvel.Rules.Events;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using static Marvel.Rules.Play.Game;

namespace Marvel.Rules.Play;

/// <summary>Owns phases behavior for a game.</summary>
internal static class GamePhases
{

    /// <summary>
    /// Resolves one player's mulligan —
    /// <c>rr:appendix-ii-setup.step.15</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// "Each player may discard any number of cards from hand, and then draw
    /// up to their starting hand size. <i>(Do not shuffle these discarded
    /// cards back into their decks at this time.)</i>"
    /// </para>
    /// <para>
    /// <b>Discarded, not put back.</b> The parenthesis is the whole of the
    /// difference between this and a deck-bottom mulligan, and it is
    /// observable: the cards are in the discard pile, where
    /// <c>rr:player-deck.4</c> can shuffle them into a new deck later and
    /// where a card that reads a discard pile can see them.
    /// </para>
    /// <para>
    /// <b>Draw up to, not draw that many.</b> A player who discarded three
    /// draws back to their hand size rather than three cards, which is the
    /// same distinction <see cref="PhaseEnd.DrawToHandSize"/> makes.
    /// </para>
    /// <para>
    /// Campaign obligations drawn during this instruction enter play immediately
    /// and consume one draw; they do not cause a replacement draw.
    /// </para>
    /// </remarks>
    /// <param name="game">The game.</param>
    /// <param name="input">The answer, carrying the cards to discard.</param>
    internal static Resolution Mulligan(this Game game, Decision input)
    {
        var happened = new List<GameEvent>();
        var seat = game.world.Seats[game.Active];

        foreach (int id in input.Targets)
        {
            var card = game.world.Cards[id];
            if (card.Area != seat.Hand)
            {
                throw new RulesNotImplementedException(
                    $"card {id} is not in {seat.Name}'s hand, so it cannot be mulliganed");
            }

            Discard.Card(game.world, card, MulliganTrigger, happened);
        }

        ActivityBatches.Complete(happened, 0, "Discard", game.Active);
        int drawStart = happened.Count;
        DrawHandSize.Resolve(game.world, game.facts, game.Active, MulliganTrigger, happened);

        ActivityBatches.Complete(happened, drawStart, "Draw", game.Active);

        if (game.Next(game.Active) is { } player)
        {
            game.lifecycle.Activate(player);
            return game.lifecycle.Ask(game.MulliganPrompt(), GameAsker.Game, happened);
        }

        return game.BeginPlayerSetup(happened);
    }



    /// <summary>Carries on with whatever the game's position says follows.</summary>
    /// <remarks>
    /// The one place that maps the lifecycle's position to the procedure that
    /// continues it, after an agenda question is answered or a turn option has
    /// been put on the agenda.
    /// </remarks>
    internal static Resolution Continue(this Game game, List<GameEvent> happened) =>
        game.lifecycle.Underway switch
        {
            GamePhase.ScenarioSetup => game.ContinueScenarioSetup(happened),
            GamePhase.PlayerSetup => game.ContinuePlayerSetup(happened),
            GamePhase.PlayerTurn => game.lifecycle.Stage switch
            {
                PlayerPhaseStage.EndingTurn => game.ContinueTurnEnd(happened),
                PlayerPhaseStage.ResolvingForcedActions => game.ContinueForcedActions(happened),
                _ => game.ContinueTurn(happened),
            },
            GamePhase.VillainPhase => game.Work(happened),
            _ => throw new InvalidOperationException(
                $"the {game.lifecycle.Underway} phase does not continue from agenda work"),
        };

    /// <summary>
    /// Runs out whatever the turn just put on the agenda, then asks again.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A basic attack is <c>Steps.CharacterAttacks</c> and not a call, because
    /// <c>rr:attack-player-ability-type.step.7</c> puts abilities around it and
    /// one of them may ask the player something. So what follows a turn option
    /// is the agenda draining, and the turn prompt is put again only once it
    /// has.
    /// </para>
    /// <para>
    /// <c>rr:player-turn</c> is why the turn prompt comes back at all: "each
    /// option, <b>except 'change form'</b>, may be performed as many times as
    /// the player is able", so a turn is not over because one option was taken.
    /// </para>
    /// </remarks>
    internal static Resolution ContinueTurn(this Game game, List<GameEvent> happened)
    {
        if (Sequence.WorkWithWorldAbilities(game.world, game.facts, happened) is { } asked)
            return game.lifecycle.Ask(asked, GameAsker.Sequence, happened);

        // `rr:villain-defeat` -- the players can win in the middle of their own turn.
        if (game.world.IsOver) return game.lifecycle.Conclude(happened);

        if (game.world.Seats[game.Active].Eliminated) return game.FinishTurn(happened);

        return game.lifecycle.Ask(game.TurnPrompt(), GameAsker.Game, happened);
    }

    /// <summary>Runs out the villain phase, then begins the next round's player phase.</summary>
    internal static Resolution Work(this Game game, List<GameEvent> happened)
    {
        if (Sequence.WorkWithWorldAbilities(game.world, game.facts, happened) is { } asked)
            return game.lifecycle.Ask(asked, GameAsker.Sequence, happened);

        if (game.world.IsOver) return game.lifecycle.Conclude(happened);

        game.lifecycle.BeginPlayerPhase(happened);
        return game.BeginTurn(happened);
    }

    /// <summary>Begins the next participating player's turn, or settles the phase's Forced Actions.</summary>
    internal static Resolution AdvanceTurn(this Game game, List<GameEvent> happened)
    {
        if (game.lifecycle.FinishTurn() is { } player)
        {
            game.lifecycle.Activate(player);
            return game.BeginTurn(happened);
        }

        game.lifecycle.BeginForcedActions();
        return game.ContinueForcedActions(happened);
    }

    /// <summary>Finishes only the mandatory actions deferred to the phase boundary.</summary>
    internal static Resolution ContinueForcedActions(this Game game, List<GameEvent> happened)
    {
        if (Sequence.WorkWithWorldAbilities(game.world, game.facts, happened) is { } asked)
            return game.lifecycle.Ask(asked, GameAsker.Sequence, happened);

        if (game.world.IsOver) return game.lifecycle.Conclude(happened);

        game.lifecycle.Activate(game.world.FirstPlayer);
        var forced = game.TurnActions()
            .Where(ability => ability.Type == AbilityType.ForcedAction
                && !game.lifecycle.HasSatisfied(ability))
            .ToList();
        if (forced.Count > 0)
        {
            // `rr:action.2`: every legal Forced Action must resolve before the
            // player phase can end. The player still chooses its timing during
            // the phase; once the phase would end, declining is no longer an
            // answer. Costs and targets remain ordinary action questions.
            return game.lifecycle.Ask(game.ForcedActionsPrompt(forced), GameAsker.Game, happened);
        }

        game.lifecycle.EnterEndPhase();
        return game.BeginPhaseDiscards(happened);
    }

    internal static List<GameEvent> Answer(this Game game, Decision input)
    {
        var happened = new List<GameEvent>();
        if (game.Pending is { } asked)
        {
            Sequence.AnswerWithWorldAbilities(game.world, game.facts, asked, input, happened);
        }

        return happened;
    }

}
