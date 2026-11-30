using Marvel.Rules.Events;

namespace Marvel.Rules.Play;

/// <summary>Publishes setup decisions through the normal game answer lifecycle.</summary>
internal static class GameScenarioSetup
{
    internal static Resolution ContinueScenarioSetup(this Game game, List<GameEvent> events)
    {
        game.world.ScenarioSetup!.Advance(game.world, events);
        if (game.world.IsOver) return game.lifecycle.Conclude(events);
        if (game.world.ScenarioSetup?.Pending is { } asked) return game.lifecycle.AskForSeat(asked, events);
        game.lifecycle.EnterMulligan();
        return game.lifecycle.Ask(game.MulliganPrompt(), GameAsker.Game, events);
    }
}
