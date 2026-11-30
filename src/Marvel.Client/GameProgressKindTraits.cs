namespace Marvel.Client;

/// <summary>What every presentation of one <see cref="GameProgressKind"/> shares.</summary>
/// <param name="Adverse">The state reports a loss or a failure, so its status reads as a warning.</param>
/// <param name="MayBeStale">The displayed table may differ from the authority, or a decision did not reach it.</param>
/// <param name="ReviewableWhileLocked">Locked input still shows a current table whose history may be reviewed.</param>
/// <remarks>Every trait is a presentation choice of this project; none is a game rule.</remarks>
public readonly record struct GameProgressKindTraits(bool Adverse, bool MayBeStale, bool ReviewableWhileLocked)
{
    private static readonly GameProgressKindTraits Current = new(false, false, false);
    private static readonly GameProgressKindTraits Settled = new(false, false, true);
    private static readonly GameProgressKindTraits Lost = new(true, false, true);
    private static readonly GameProgressKindTraits Failed = new(true, true, false);

    /// <summary>The one table of kind traits. A kind it does not name fails rather than defaulting.</summary>
    public static GameProgressKindTraits Of(GameProgressKind kind) => kind switch
    {
        GameProgressKind.AwaitingDecision => Current,
        GameProgressKind.WaitingForOtherPlayer => Settled,
        GameProgressKind.Resolving => Current,
        GameProgressKind.Synchronizing => Current,
        GameProgressKind.DecisionNotSent => Current with { MayBeStale = true },
        GameProgressKind.SynchronizationUnavailable => Failed,
        GameProgressKind.DecisionRejected => Failed,
        GameProgressKind.PlayersWin => Settled,
        GameProgressKind.VillainWins => Lost,
        GameProgressKind.PlayersLose => Lost,
        GameProgressKind.Recovered => Current,
        GameProgressKind.Unconfirmed => Failed,
        GameProgressKind.Unavailable => Failed,
        GameProgressKind.ServiceUnavailable => Failed,
        GameProgressKind.VersionMismatch => Failed,
        GameProgressKind.SessionUnavailable => Failed,
        GameProgressKind.StorageFailure => Failed,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "the progress kind has no traits"),
    };
}
