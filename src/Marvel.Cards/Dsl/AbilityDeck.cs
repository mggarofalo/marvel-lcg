using Marvel.Rules.Play;

namespace Marvel.Cards.Dsl;

/// <summary>A deck a card ability names, read where an action takes its top card.</summary>
/// <remarks>
/// <c>rr:deck</c>: "There are four main types of decks that appear in a game ...
/// Certain identities or scenarios may add other decks to the game." Each deck
/// keeps its own empty-deck rule, which the action that takes its top card applies.
/// </remarks>
public abstract record AbilityDeck
{
    private AbilityDeck() { }

    /// <summary>The encounter deck of the active villain.</summary>
    public sealed record Encounter : AbilityDeck;

    /// <summary>The resolving player's deck.</summary>
    public sealed record Yours : AbilityDeck;

    /// <summary>A scenario's auxiliary deck.</summary>
    public sealed record Auxiliary(AuxiliaryDeckKind Kind) : AbilityDeck;

    /// <summary>A deck the setup dataset declares by name.</summary>
    public sealed record Declared(AbilityDeclaredArea Area) : AbilityDeck;

    /// <summary>The encounter deck that belongs to one villain.</summary>
    public sealed record VillainDeckOf(AbilityCardSelection Villain) : AbilityDeck;
}
