using System.Collections.Immutable;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>
/// The general card selector: a closed filter over the cards in play, or over named areas outside play.
/// </summary>
/// <remarks>
/// rr:in-play-and-out-of-play.4: "Card abilities only interact with, and can only target, cards that
/// are in play (unless the ability text specifically refers to an out-of-play area)." Without
/// <see cref="Areas"/> every criterion is a public characteristic of an in-play card, so evaluating
/// the filter reads nothing hidden. With open areas it still reads nothing hidden; once one of
/// them is hidden (<see cref="IsHidden"/>), only the action that takes the cards reads it.
/// An empty criterion places no constraint. The filter has no arithmetic,
/// no joins and no predicates of its own; the only relations it reads between two game elements are
/// <see cref="Except"/>, which leaves one bound card out, and <see cref="EngagedWith"/>, which keeps
/// minions engaged with one bound player.
/// </remarks>
/// <param name="Kinds">
/// The card kinds kept; empty keeps every kind. <see cref="CardKind.EncounterVillain"/> keeps every
/// card that functions as a villain, and <see cref="CardKind.EncounterSideScheme"/> every side scheme.
/// </param>
public sealed record AbilityCardFilter(ImmutableArray<CardKind> Kinds)
{
    /// <summary>The out-of-play areas read instead of play, in the order read; empty reads the cards in play.</summary>
    /// <remarks>
    /// rr:in-play-and-out-of-play.8 and .9 name the hand, deck and discard pile of a player and
    /// the encounter deck and discard pile as out of play; rr:set-aside-set-aside names set-aside cards.
    /// </remarks>
    public ImmutableArray<AbilitySearchArea> Areas { get; init; } = [];

    /// <summary>Keep only cards the resolving player controls (rr:ownership-and-control.8).</summary>
    public bool ControlledByYou { get; init; }

    /// <summary>Keep only cards the resolving player owns (rr:ownership-and-control).</summary>
    public bool OwnedByYou { get; init; }

    /// <summary>Keep only minions engaged with this player (rr:engage): <see cref="AbilityPlayer.You"/> or <see cref="AbilityPlayer.ChosenPlayer"/>.</summary>
    public AbilityPlayer? EngagedWith { get; init; }

    /// <summary>Keep only cards that have this current trait (rr:traits.1).</summary>
    public string? Trait { get; init; }

    /// <summary>Keep only cards that lack this current trait (rr:traits.1).</summary>
    public string? NotTrait { get; init; }

    /// <summary>Keep only cards with this current title.</summary>
    public string? Title { get; init; }

    /// <summary>Leave out the card this binding names, when it names one (“another”).</summary>
    public AbilityCardBinding? Except { get; init; }

    /// <summary>Whether the filter reads areas outside play instead of the cards in play.</summary>
    public bool OutOfPlay => !Areas.IsEmpty;

    /// <summary>Whether one of the areas read is one no player may look through.</summary>
    public bool ReadsHiddenArea => Areas.Any(IsHidden);

    /// <summary>Whether no player may look through an area unless an ability instructs them to.</summary>
    /// <remarks>
    /// rr:search: a player searching "is permitted to look at each of the cards in the searched
    /// area", and rr:look-looked-at speaks of cards "otherwise hidden from the players"; a deck is
    /// such an area. rr:discard-pile.2: "Each discard pile is open information, and may be looked
    /// at by any player at any time." That the resolving player sees their own hand, and every
    /// player the set-aside cards a scenario names, is ours: no rule says either.
    /// </remarks>
    public static bool IsHidden(AbilitySearchArea area) => area is AbilitySearchArea.YourDeck or AbilitySearchArea.EncounterDeck;

    /// <summary>Whether every card in the areas read is kept: no criterion but <see cref="Areas"/> is set.</summary>
    public bool KeepsEveryCard => Kinds.IsDefaultOrEmpty && !ControlledByYou && !OwnedByYou && EngagedWith is null
        && Trait is null && NotTrait is null && Title is null && Except is null;

    /// <summary>Whether a card's control decides membership.</summary>
    public bool ReadsControl => ControlledByYou;

    /// <summary>Whether a minion's engagement decides membership.</summary>
    public bool ReadsEngagement => EngagedWith is not null;

    /// <summary>Whether a card's current traits decide membership.</summary>
    public bool ReadsTraits => Trait is not null || NotTrait is not null;

    /// <summary>Whether membership depends on which player resolves the ability.</summary>
    public bool ReadsResolver => ControlledByYou || OwnedByYou || EngagedWith == AbilityPlayer.You
        || Areas.Any(area => area is AbilitySearchArea.YourHand or AbilitySearchArea.YourDeck or AbilitySearchArea.YourDiscardPile);

    /// <summary>Whether membership depends on the player the latest choice named.</summary>
    public bool ReadsChosenPlayer => EngagedWith == AbilityPlayer.ChosenPlayer;
}
