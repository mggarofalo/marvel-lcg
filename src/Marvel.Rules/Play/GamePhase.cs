using Marvel.Rules.Events;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Where a game is in the round structure.</summary>
/// <remarks>
/// The order is <c>rr:round-overview</c>'s: "1. Player phase begins. 2. Each
/// player takes a turn. 3. Player phase ends. 4. Villain phase begins." The
/// player phase is each player's turn in player order; once every turn has
/// ended, the player phase's end steps resolve once, as <see cref="EndPhase"/>.
/// </remarks>
public enum GamePhase
{
    /// <summary>Scenario setup abilities are awaiting a player decision.</summary>
    ScenarioSetup,
    /// <summary>Before round one. Each player may mulligan their opening hand.</summary>
    Mulligan,

    /// <summary>Player-card Setup abilities resolve before round one.</summary>
    PlayerSetup,

    /// <summary>A player is taking their turn.</summary>
    PlayerTurn,

    /// <summary>Every turn has ended and the player phase's end steps are resolving — <c>rr:end-of-player-phase</c>.</summary>
    EndPhase,

    /// <summary>Every player has finished. The villain acts.</summary>
    VillainPhase,

    /// <summary>Somebody has won.</summary>
    Over,
}
