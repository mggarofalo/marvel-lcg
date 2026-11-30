using Marvel.Rules.Events;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>
/// Where a game is in the round structure, whose decision is open, and who asked it.
/// </summary>
/// <remarks>
/// <para>
/// Every phase and player-phase transition is a method here, so the order of
/// <c>rr:round-overview</c> — a player phase of one turn per player and then a
/// villain phase — is written once. Procedures decide <i>when</i> a transition
/// happens; this type decides what the game's position is afterwards.
/// </para>
/// <para>
/// The game being over has one source of truth: <see cref="World.Result"/>.
/// <see cref="Phase"/> reports <see cref="GamePhase.Over"/> from it rather than
/// storing a second copy, and <see cref="Conclude"/> is the single transition
/// that withdraws the open question once it holds.
/// </para>
/// </remarks>
internal sealed class GameLifecycle
{
    private readonly World world;
    private readonly HashSet<int> finishedTurns = [];
    private readonly HashSet<(int Card, int Incarnation, string Face, AbilityType Type, int Ordinal)>
        satisfiedForcedActions = [];
    private GamePhase underway;

    internal GameLifecycle(World world)
    {
        this.world = world;
        underway = GamePhase.Mulligan;
        Active = world.FirstPlayer;
    }

    /// <summary>The phase, or <see cref="GamePhase.Over"/> once the world has a result.</summary>
    internal GamePhase Phase => world.IsOver ? GamePhase.Over : underway;

    /// <summary>The phase whose procedure is running, whether or not the world has ended.</summary>
    /// <remarks>Dispatch uses it so a procedure that ended the game still finishes its own work.</remarks>
    internal GamePhase Underway => underway;

    /// <summary>The player-phase sub-state; <see cref="PlayerPhaseStage.TakingTurn"/> outside the player phase.</summary>
    internal PlayerPhaseStage Stage { get; private set; }

    /// <summary>The round number, from 1. Zero before round one begins.</summary>
    internal int Round { get; private set; }

    /// <summary>Whose decision is open.</summary>
    internal int Active { get; private set; }

    /// <summary>The open decision, or <c>null</c> when the game is over.</summary>
    internal Prompt? Pending { get; private set; }

    /// <summary>Who put <see cref="Pending"/>.</summary>
    internal GameAsker Asker { get; private set; }

    /// <summary>Puts a question and reports it.</summary>
    /// <exception cref="InvalidOperationException">The world already has a result.</exception>
    internal Resolution Ask(Prompt prompt, GameAsker asker, List<GameEvent> happened)
    {
        // rr:winning-the-game: "If the final villain stage is defeated, the
        // players win the game. If the final stage of the main scheme deck is
        // completed, the villain wins the game." Nothing is asked of anybody
        // after a game is over.
        if (world.IsOver)
            throw new InvalidOperationException("the game is over; no question may be put");
        Pending = prompt;
        Asker = asker;
        return new Resolution(world, prompt, happened);
    }

    /// <summary>Puts a question the agenda asked, making its addressee the active seat.</summary>
    internal Resolution AskForSeat(Prompt prompt, List<GameEvent> happened)
    {
        Active = prompt.Player;
        return Ask(prompt, GameAsker.Sequence, happened);
    }

    /// <summary>The one transition to a finished game.</summary>
    /// <exception cref="InvalidOperationException">The world has no result.</exception>
    internal Resolution Conclude(List<GameEvent> happened)
    {
        if (!world.IsOver)
            throw new InvalidOperationException("a game concludes only once its world has a result");
        world.Agenda.PlayerTurnOpen = false;
        // Resetting the stage and asker is unobservable once no question is open,
        // so their mutants are equivalent; it keeps a finished game's position
        // free of a stale mid-phase stage.
        Stage = PlayerPhaseStage.TakingTurn;
        Pending = null;
        Asker = GameAsker.Game;
        return new Resolution(world, null, happened);
    }

    /// <summary>Makes a player the one the next game-built question addresses.</summary>
    internal void Activate(int player) => Active = player;

    /// <summary>Scenario setup abilities await a decision.</summary>
    internal void EnterScenarioSetup() => Enter(GamePhase.ScenarioSetup);

    /// <summary>Setup step 15: mulligans in player order from the first player.</summary>
    internal void EnterMulligan()
    {
        Enter(GamePhase.Mulligan);
        Active = world.FirstPlayer;
    }

    /// <summary>Setup step 16: player-card Setup abilities.</summary>
    internal void EnterPlayerSetup() => Enter(GamePhase.PlayerSetup);

    /// <summary>
    /// <c>rr:player-phase</c>: a new round's player phase begins with the first player.
    /// </summary>
    internal void BeginPlayerPhase(List<GameEvent> happened)
    {
        Round++;
        happened.Add(new PhaseStarted("Player")
            { Round = Round, Trigger = "WhenPlayerPhaseBegins", Verb = "Phase_Started" });
        finishedTurns.Clear();
        satisfiedForcedActions.Clear();
        Enter(GamePhase.PlayerTurn);
        Active = world.FirstPlayer;
    }

    /// <summary>A player's turn begins and its turn-ending timing point becomes reachable.</summary>
    /// <remarks>
    /// The turn closes at its own ending timing point, which
    /// <see cref="PhaseTransitionProcedure"/> resolves before <see cref="FinishTurn"/>,
    /// or at <see cref="Conclude"/>. The player phase is left only through
    /// <see cref="FinishTurn"/>, so no turn is open outside it.
    /// </remarks>
    internal void BeginTurn(int player)
    {
        Require(GamePhase.PlayerTurn, PlayerPhaseStage.TakingTurn);
        Active = player;
        world.Agenda.PlayerTurnOpen = true;
    }

    /// <summary>The active turn's ending timing point and nested work begin to resolve.</summary>
    internal void BeginEndingTurn()
    {
        Require(GamePhase.PlayerTurn, PlayerPhaseStage.TakingTurn);
        Stage = PlayerPhaseStage.EndingTurn;
    }

    /// <summary>
    /// The active turn has ended; answers the next participating player, if any.
    /// </summary>
    /// <remarks>
    /// <c>rr:player-elimination.5</c> finishes an ability after eliminating its
    /// resolving player, while <c>rr:player-elimination.step.5</c> says that
    /// player no longer participates. Remembering completed seats avoids
    /// relying on the first-player token, which elimination itself may pass.
    /// </remarks>
    internal int? FinishTurn()
    {
        Require(GamePhase.PlayerTurn, PlayerPhaseStage.EndingTurn);
        Stage = PlayerPhaseStage.TakingTurn;
        finishedTurns.Add(Active);
        for (int offset = 1; offset < world.Players; offset++)
        {
            int player = (Active + offset) % world.Players;
            if (!finishedTurns.Contains(player) && !world.Seats[player].Eliminated) return player;
        }

        return null;
    }

    /// <summary>
    /// Every player has taken a turn; the Forced Actions owed before the phase ends resolve.
    /// </summary>
    internal void BeginForcedActions()
    {
        Require(GamePhase.PlayerTurn, PlayerPhaseStage.TakingTurn);
        Stage = PlayerPhaseStage.ResolvingForcedActions;
        Active = world.FirstPlayer;
    }

    /// <summary>Records that a Forced Action has resolved once this player phase.</summary>
    internal void SatisfyForcedAction(PendingAbility ability) =>
        satisfiedForcedActions.Add(KeyOf(ability));

    /// <summary>Whether a Forced Action has already resolved this player phase.</summary>
    internal bool HasSatisfied(PendingAbility ability) =>
        satisfiedForcedActions.Contains(KeyOf(ability));

    /// <summary><c>rr:end-of-player-phase</c>: the player phase's end steps begin.</summary>
    internal void EnterEndPhase()
    {
        Require(GamePhase.PlayerTurn, PlayerPhaseStage.ResolvingForcedActions);
        Enter(GamePhase.EndPhase);
    }

    /// <summary><c>rr:villain-phase</c>: the villain phase's steps are scheduled.</summary>
    internal void EnterVillainPhase() => Enter(GamePhase.VillainPhase);

    private void Enter(GamePhase phase)
    {
        underway = phase;
        Stage = PlayerPhaseStage.TakingTurn;
    }

    // Fail-fast guard. No sequence of accepted answers reaches a transition from
    // the wrong position, so removing it changes no observable game; it turns a
    // future ordering fault into an exception rather than a plausible board.
    private void Require(GamePhase phase, PlayerPhaseStage stage)
    {
        if (underway != phase || Stage != stage)
            throw new InvalidOperationException(
                $"the game is at {underway}/{Stage}, not {phase}/{stage}");
    }

    private (int, int, string, AbilityType, int) KeyOf(PendingAbility ability)
    {
        var card = world.Cards[ability.Card];
        return (ability.Card, card.Incarnation, card.FaceId, ability.Type, ability.Ordinal);
    }
}
