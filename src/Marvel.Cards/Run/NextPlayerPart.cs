namespace Marvel.Cards.Run;

/// <summary>A resumed player's part of an each-player effect has finished and another player's follows.</summary>
internal sealed record NextPlayerPart(AbilityContinuationState State, EachPlayerFrame Part)
    : AbilityContinuationTransition;
