namespace Marvel.Rules.State;

/// <summary>A declared area as one game has it: the declaration and whose play area holds it.</summary>
/// <param name="Declaration">The declaration.</param>
/// <param name="Seat">The seat whose identity brings an identity-scoped area, or -1 for a shared one.</param>
public sealed record BroughtArea(AreaDeclaration Declaration, int Seat = World.Scenario)
{
    /// <summary>The play area the place sits in.</summary>
    public PlayArea PlayArea => Seat < 0 ? PlayArea.Villains : PlayArea.Of(Seat);
}
