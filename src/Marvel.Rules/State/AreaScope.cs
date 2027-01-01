namespace Marvel.Rules.State;

/// <summary>Whose a declared area is.</summary>
public enum AreaScope
{
    /// <summary>One area for the game, in the villain's play area; a card made there is the scenario's.</summary>
    /// <remarks>
    /// <c>pack:mc16:the-collection</c>: "shared by all players". Which play
    /// area holds a shared area is the engine's choice; no rule places one.
    /// </remarks>
    Shared,

    /// <summary>One area in the play area of the seat whose identity brings it.</summary>
    /// <remarks><c>pack:mc08:the-invocation-deck</c>: "next to your identity card".</remarks>
    Identity,
}
