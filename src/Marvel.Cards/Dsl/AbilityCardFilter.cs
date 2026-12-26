using System.Collections.Immutable;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>
/// The general card selector: a closed filter over the cards in play.
/// </summary>
/// <remarks>
/// rr:in-play-and-out-of-play.4: "Card abilities only interact with, and can only target, cards that
/// are in play." Every criterion is a public characteristic of an in-play card, so evaluating the
/// filter reads nothing hidden. An empty criterion places no constraint. The filter has no arithmetic,
/// no joins and no predicates of its own; the only relation it reads between two game elements is
/// <see cref="Except"/>, which leaves one bound card out.
/// </remarks>
/// <param name="Kinds">The effective card kinds kept; empty keeps every kind.</param>
public sealed record AbilityCardFilter(ImmutableArray<CardKind> Kinds)
{
    /// <summary>Keep only cards the resolving player controls (rr:ownership-and-control.8).</summary>
    public bool ControlledByYou { get; init; }

    /// <summary>Keep only cards the resolving player owns (rr:ownership-and-control).</summary>
    public bool OwnedByYou { get; init; }

    /// <summary>Keep only cards that have this current trait (rr:traits.1).</summary>
    public string? Trait { get; init; }

    /// <summary>Keep only cards that lack this current trait (rr:traits.1).</summary>
    public string? NotTrait { get; init; }

    /// <summary>Keep only cards with this current title.</summary>
    public string? Title { get; init; }

    /// <summary>Leave out the card this binding names, when it names one (“another”).</summary>
    public AbilityCardBinding? Except { get; init; }

    /// <summary>Whether a card's control decides membership.</summary>
    public bool ReadsControl => ControlledByYou;

    /// <summary>Whether a card's current traits decide membership.</summary>
    public bool ReadsTraits => Trait is not null || NotTrait is not null;

    /// <summary>Whether membership depends on which player resolves the ability.</summary>
    public bool ReadsResolver => ControlledByYou || OwnedByYou;
}
