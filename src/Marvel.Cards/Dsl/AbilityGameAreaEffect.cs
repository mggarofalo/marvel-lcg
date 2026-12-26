namespace Marvel.Cards.Dsl;

/// <summary>Effects that change which game area a player's play area is in.</summary>
public abstract record AbilityGameAreaEffect : AbilityEffect
{
    private AbilityGameAreaEffect() { }

    /// <summary>Create the player's own game area and place the scheme in it (<c>pack:mc11:areas</c>).</summary>
    public sealed record CreateGameArea(AbilityPlayer Player, AbilityCardSelection Scheme) : AbilityGameAreaEffect;
}
