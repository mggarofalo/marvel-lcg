namespace Marvel.Rules.Play;

/// <summary>Where the player phase is between one turn's options and the end phase.</summary>
/// <remarks>
/// Meaningful only while <see cref="GamePhase.PlayerTurn"/> is the phase; every
/// other phase holds <see cref="TakingTurn"/>. One value replaces two independent
/// flags so that ending a turn and settling the phase's Forced Actions cannot
/// both be in progress.
/// </remarks>
internal enum PlayerPhaseStage
{
    /// <summary>The active player is choosing among their turn options — <c>rr:player-turn</c>.</summary>
    TakingTurn,

    /// <summary>
    /// The active player's turn-ending timing point and its nested work are resolving
    /// before the next player begins.
    /// </summary>
    EndingTurn,

    /// <summary>
    /// Every player has taken a turn and the legal Forced Actions still owed
    /// before the phase ends are resolving — <c>rr:action.2</c>.
    /// </summary>
    ResolvingForcedActions,
}
