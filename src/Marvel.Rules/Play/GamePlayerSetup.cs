using Marvel.Rules.Events;
using Marvel.Rules.State;
using static Marvel.Rules.Play.Game;

namespace Marvel.Rules.Play;

/// <summary>Owns player-card setup scheduling and its decision continuations.</summary>
internal static class GamePlayerSetup
{
    /// <summary>
    /// Resolves player-card Setup abilities after every mulligan and before the
    /// first player phase — setup step 16.
    /// </summary>
    internal static Resolution BeginPlayerSetup(this Game game, List<GameEvent> happened)
    {
        game.lifecycle.EnterPlayerSetup();

        // pack:mc08:the-invocation-deck: the top is faceup "During the game".
        // Every player's mulligan has completed before this setup boundary.
        foreach (var seat in game.world.Seats)
            seat.InvocationDeck?.BeginGame(MulliganTrigger, happened);

        foreach (int player in game.world.PlayerOrder)
        {
            foreach (var card in game.world.SetupAbilities.PlayerSetupCards(game.world, player)
                         .DistinctBy(card => card.ObjectId)
                         .OrderBy(card => card.ObjectId))
            {
                if (!DeckTypes.IsInPlay(card.Area.Type)
                    || card.Area.PlayArea != PlayArea.Of(player))
                {
                    throw new InvalidOperationException(
                        $"card {card.ObjectId} was returned as a Setup card for player "
                        + $"{player}, but it is not in that player's play area");
                }

                game.playerSetup.Enqueue(card);
            }
        }

        return game.ContinuePlayerSetup(happened);
    }

    /// <summary>Drains setup work until it needs an answer or round one begins.</summary>
    internal static Resolution ContinuePlayerSetup(this Game game, List<GameEvent> happened)
    {
        while (true)
        {
            if (Sequence.WorkWithWorldAbilities(game.world, game.facts, happened) is { } asked)
                return game.lifecycle.AskForSeat(asked, happened);

            if (game.playerSetup.TryDequeue(out var card))
            {
                ActivityBatches.Append(happened, game.world.SetupAbilities.ExecuteSetup(game.world, card).Events);
                continue;
            }

            game.lifecycle.BeginPlayerPhase(happened);
            return game.BeginTurn(happened);
        }
    }
}
