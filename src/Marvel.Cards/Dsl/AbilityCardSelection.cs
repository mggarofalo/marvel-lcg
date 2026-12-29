using System.Collections.Immutable;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

/// <summary>A checked relation selecting cards without executing authored code.</summary>
public abstract record AbilityCardSelection
{
    private AbilityCardSelection() { }

    /// <summary>A card bound by the current resolution.</summary>
    public sealed record Bound(AbilityCardBinding Binding) : AbilityCardSelection
    {
        /// <summary>The form an <see cref="AbilityCardBinding.IdentityInForm"/> reference requires; null on every other binding.</summary>
        public AbilityFormName? Form { get; init; }

        /// <summary>The resolving player's identity, naming no card unless that player is in <paramref name="form"/>.</summary>
        public static Bound IdentityIn(AbilityFormName form) => new(AbilityCardBinding.IdentityInForm) { Form = form };
    }
    /// <summary>The card a choice of this ability named <paramref name="Name"/>, or the targets of a power it named so.</summary>
    /// <remarks>
    /// rr:choose-game-element: a player chooses a game element, and the rest of the ability acts on
    /// it. rr:target: that element "becomes the target of that function or ability for the duration
    /// of that function's or ability's resolution". The name is the row's own, written by
    /// <c>as</c> on the choice or the power and read only inside its effect, so two choices of one
    /// ability are told apart and a power's targets are read like any other choice. The form is ours.
    /// </remarks>
    public sealed record Named(string Name) : AbilityCardSelection
    {
        /// <summary>Whether what bound the name can bind several cards: a power aimed at a selection (rr:target).</summary>
        public bool Several { get; init; }
    }
    /// <summary>The cards of a receipt that are still the cards this ability acted on.</summary>
    /// <remarks>
    /// Printed text reads them as "each card discarded this way". A discarded card lies outside
    /// play and is followed there until it enters play; an exhausted card was in play and is read
    /// only while it stays (rr:leaves-play.1: a card that leaves play and returns is "a new copy of
    /// the card"). The reserved words <c>discarded</c> and <c>exhausted</c> are ours.
    /// </remarks>
    public sealed record Receipt(AbilityReceipt Of) : AbilityCardSelection;
    /// <summary>A named engine query.</summary>
    public sealed record Query(AbilityCardQuery Kind) : AbilityCardSelection;
    /// <summary>Every card in play that meets a closed filter, in physical order.</summary>
    public sealed record Filtered(AbilityCardFilter Filter) : AbilityCardSelection;
    /// <summary>Physical status cards on the one character a reference names.</summary>
    public sealed record StatusCardsOn(Bound Host) : AbilityCardSelection
    {
        /// <summary>The status kinds selected; empty selects every status card.</summary>
        public System.Collections.Immutable.ImmutableArray<string> Statuses { get; init; } = [];
    }
    /// <summary>A printed-title reference.</summary>
    public sealed record Titled(string Title) : AbilityCardSelection;
    /// <summary>Enemies carrying a named trait.</summary>
    public sealed record EnemiesWithTrait(string Trait) : AbilityCardSelection;
    /// <summary>Selected cards carrying a named trait.</summary>
    public sealed record WithTrait(AbilityCardSelection Cards, string Trait) : AbilityCardSelection
    {
        /// <summary>Select cards lacking the named trait.</summary>
        public bool Exclude { get; init; }
    }
    /// <summary>Selected cards currently afflicted by a named status.</summary>
    public sealed record WithStatus(AbilityCardSelection Cards, string Status) : AbilityCardSelection;
    /// <summary>The first nonempty ordered selection.</summary>
    public sealed record FirstAvailable(ImmutableArray<AbilityCardSelection> Options) : AbilityCardSelection;
    /// <summary>Every card that one of several selections selects.</summary>
    /// <remarks>
    /// Printed text joins game elements with "and": "the villain and each minion engaged with you".
    /// No rule names the form, so it is ours, and so is its order: the members as written, each in
    /// its own order, a card that several members select keeping its first place.
    /// </remarks>
    public sealed record Union(ImmutableArray<AbilityCardSelection> Members) : AbilityCardSelection;
    /// <summary>The last card in an explicitly ordered selection.</summary>
    public sealed record Last(AbilityCardSelection Cards) : AbilityCardSelection;
    /// <summary>Cards in one player's explicitly named public area.</summary>
    public sealed record InPlayerArea(DeckType Area, AbilityPlayer Player) : AbilityCardSelection;
    /// <summary>Identities whose player's public area contains matching cards.</summary>
    public sealed record WithMatchingPlayerArea(AbilityCardSelection Cards, DeckType Area,
        CardKind? Kind, string? Trait) : AbilityCardSelection;
    /// <summary>Cards defeated with an assignment in this occurrence, still the same copy.</summary>
    public sealed record DefeatedWithProfile(string Profile, bool? FaceUp) : AbilityCardSelection;
    /// <summary>The exact defeated controlled ally, still that incarnation in your discard.</summary>
    public sealed record DefeatedAllyInYourDiscardPile : AbilityCardSelection;
    /// <summary>Selected cards in ascending stable object-id order.</summary>
    public sealed record InObjectIdOrder(AbilityCardSelection Cards) : AbilityCardSelection;
    /// <summary>Cards without another attached copy of the source.</summary>
    public sealed record WithoutAnotherCopyAttached(AbilityCardSelection Cards) : AbilityCardSelection;
    /// <summary>Selected cards removable by the effect.</summary>
    public sealed record Discardable(AbilityCardSelection Cards) : AbilityCardSelection;
    /// <summary>All selected cards tied at the requested rank extreme.</summary>
    public sealed record Ranked(AbilityCardSelection Cards, AbilityCardRank By, bool Maximum) : AbilityCardSelection
    {
        /// <summary>Rank each card by the value on the card that corresponds to it, not on the card itself.</summary>
        /// <remarks>
        /// pack:mc03:new-rules reads threat this way: "the villain whose side scheme has the most
        /// threat". The pairs are those <see cref="AbilityCardFilter.CorrespondingTo"/> reads.
        /// </remarks>
        public bool OnCorresponding { get; init; }
    }
    /// <summary>The top card of one deck, which only the action that takes it reads.</summary>
    /// <remarks>Selecting it publishes nothing: it is not a search, and the card stays hidden until the action moves it.</remarks>
    public sealed record TopOf(AbilityDeck Deck) : AbilityCardSelection;
    /// <summary>A number of cards drawn at random from each named player's hand, which only the action that takes them reads.</summary>
    /// <remarks>The draw is made from the seeded game stream when the action resolves, never when an ability is checked.</remarks>
    public sealed record AtRandom(AbilityPlayerSelection Players, AbilityNumber Count) : AbilityCardSelection;
}
