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
/// An empty criterion places no constraint. The filter has no arithmetic
/// and no joins, and its one test of a value compares a printed value of the card with a written
/// integer (<see cref="Value"/>); the only relations it reads between two game elements are
/// <see cref="Except"/>, which leaves one bound card out, <see cref="EngagedWith"/>, which keeps
/// minions engaged with one bound player, <see cref="AttachedTo"/>, which keeps the cards attached
/// to one referenced card, <see cref="CorrespondingTo"/>, which keeps the card a scenario pairs
/// with one referenced card, and the closed list of <see cref="Relations"/>, each a membership
/// test against cards named before the candidate is read.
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

    /// <summary>The declared area read, when <see cref="Areas"/> is <see cref="AbilitySearchArea.Declared"/> alone; otherwise null.</summary>
    public AbilityDeclaredArea? DeclaredArea { get; init; }

    /// <summary>Among minions, keep only one its nemesis set designates as the nemesis minion.</summary>
    /// <remarks>
    /// rr:nemesis-encounter-set.3: "An identity’s “nemesis minion” is the minion belonging to that
    /// identity’s nemesis set", and where a set has several, .3.1 has printed text designate it.
    /// </remarks>
    public bool NemesisMinion { get; init; }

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

    /// <summary>Keep only cards whose face grants a form of this type while it shows.</summary>
    /// <remarks>
    /// rr:form-change-form.6: "Cards with the '[type] form' keyword grant an identity unique
    /// forms"; an identity's own face gives hero or alter-ego form (rr:identity). The type is card
    /// data in lower case, as <see cref="AbilityFormName.Type"/> is. A facedown card shows no
    /// face and grants nothing, so only faceup cards are kept unless <see cref="FaceUp"/> asks
    /// for the facedown ones: "a facedown energy form upgrade" (21001a).
    /// </remarks>
    public string? Form { get; init; }

    /// <summary>Keep only cards lying faceup, or only cards lying facedown; null keeps both.</summary>
    /// <remarks>
    /// rr:flip speaks of "the face that was faceup" and the face that "is now facedown"; which
    /// way a card in play lies is open to every player. That a facedown card is still read by
    /// its face for the filter's other criteria is ours.
    /// </remarks>
    public bool? FaceUp { get; init; }

    /// <summary>Keep only cards printed in this card set, as the card dataset names it.</summary>
    /// <remarks>
    /// rr:identity-specific-card.2 and rr:encounter-set name the sets: an identity's accompanying
    /// cards "share a set icon with that identity", and "An encounter set is a grouping of
    /// encounter cards." The identifier is the dataset's, so a new set needs no new word.
    /// </remarks>
    public string? Set { get; init; }

    /// <summary>Keep only cards printed in one of these classifications; empty keeps every class.</summary>
    /// <remarks>
    /// rr:classifications: "A card's classification is the group that a card belongs to as
    /// determined by its specific attributes." The names are the card dataset's printed ones.
    /// </remarks>
    public ImmutableArray<string> Classes { get; init; } = [];

    /// <summary>Keep only cards that print a resource of this type; null keeps every card.</summary>
    /// <remarks>
    /// rr:resource.1: a card's resources are the icons it prints. rr:wild-resource.3: outside a
    /// cost being paid a wild icon is not another type (ruling 437680ffd6d92fb8: "For a wild
    /// resource to be treated a different type of resource, it must be "spent.""), so a card that
    /// prints only a wild icon is kept by <c>wild</c> alone. The letter is the engine's
    /// (<c>Marvel.Rules.Play.Resources</c>).
    /// </remarks>
    public char? Resource { get; init; }

    /// <summary>The printed value the cards kept must reach; null places no constraint.</summary>
    public AbilityCardValueCriterion? Value { get; init; }

    /// <summary>Keep only cards in this play area (rr:play-area.3).</summary>
    public AbilityCardPlayArea? PlayArea { get; init; }

    /// <summary>Keep only cards attached to the one card this reference names; it keeps none when the reference names no card.</summary>
    /// <remarks>
    /// rr:attach-to: an attached card is "placed beneath and slightly overlapped by" the game
    /// element it is attached to, and rr:attach-to.1 keeps it in play while that element stays.
    /// The reference is singular: a card binding, or <c>theVillain</c> or <c>theMainScheme</c>.
    /// </remarks>
    public AbilityCardSelection? AttachedTo { get; init; }

    /// <summary>Keep only the card that corresponds to the one card this reference names; it keeps none when the reference names no card.</summary>
    /// <remarks>
    /// pack:mc03:additional-setup: "Place each side scheme directly above its corresponding villain,
    /// as identified in the side scheme’s text box". A villain corresponds to one side scheme and
    /// that side scheme to it. The reference is singular, as <see cref="AttachedTo"/>'s is.
    /// </remarks>
    public AbilityCardSelection? CorrespondingTo { get; init; }

    /// <summary>Leave out the card this binding or name names, when it names one (“another”), or the cards a receipt still names.</summary>
    public AbilityCardSelection? Except { get; init; }

    /// <summary>The relations every kept card meets, each against the cards its reference names; empty asks none.</summary>
    public ImmutableArray<AbilityCardRelation> Relations { get; init; } = [];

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
    /// player the set-aside cards a scenario names and a set-aside nemesis set, is ours: no rule says either.
    /// </remarks>
    public static bool IsHidden(AbilitySearchArea area) => area is AbilitySearchArea.YourDeck or AbilitySearchArea.EncounterDeck;

    /// <summary>Whether the filter keeps every character the resolving player controls and nothing else: their identity in either form and their allies.</summary>
    public bool SelectsCharactersYouControl => OnlyKindsYouControl
        && Kinds.Length == 3 && Kinds.Contains(CardKind.Hero) && Kinds.Contains(CardKind.AlterEgo) && Kinds.Contains(CardKind.Ally);

    /// <summary>Whether the filter keeps every ally the resolving player controls and nothing else.</summary>
    public bool SelectsAlliesYouControl => OnlyKindsYouControl && Kinds is [CardKind.Ally];

    /// <summary>Whether the filter keeps every identity in play, in either form, and nothing else: a choice among them is a choice of player.</summary>
    public bool SelectsIdentities => OnlyKinds && Kinds.Length == 2 && Kinds.Contains(CardKind.Hero) && Kinds.Contains(CardKind.AlterEgo);

    /// <summary>Whether the filter keeps every scheme in play, main and side, and nothing else (rr:scheme-card-type).</summary>
    public bool SelectsSchemes => OnlyKinds && Kinds.Length == 2 && Kinds.Contains(CardKind.MainScheme) && Kinds.Contains(CardKind.EncounterSideScheme);

    /// <summary>Whether the filter keeps every identity in hero form and nothing else (rr:form-change-form.5).</summary>
    public bool SelectsHeroes => OnlyKinds && Kinds is [CardKind.Hero];

    /// <summary>Whether the filter keeps every upgrade the resolving player controls that is attached to their hero, and nothing else.</summary>
    public bool SelectsUpgradesOnYourHero => Kinds is [CardKind.Upgrade] && ControlledByYou
        && AttachedTo is AbilityCardSelection.Bound { Binding: AbilityCardBinding.IdentityInForm, Form: { Type: Forms.Hero, Title: null } }
        && (this with { ControlledByYou = false, AttachedTo = null }).OnlyKinds;

    /// <summary>Whether the filter keeps the cards in play with one title that the resolving player controls, and nothing else.</summary>
    public bool SelectsTitleYouControl => Title is not null && ControlledByYou && !OutOfPlay
        && (this with { Title = null, ControlledByYou = false }).KeepsEveryCard;

    private bool OnlyKindsYouControl => ControlledByYou && (this with { ControlledByYou = false }).OnlyKinds;

    // Whether the kinds are the filter's only criterion, over the cards in play.
    private bool OnlyKinds => !OutOfPlay && !NemesisMinion && !ControlledByYou && !OwnedByYou && EngagedWith is null && !ReadsTraits && Title is null && Form is null && FaceUp is null && Set is null
        && Classes.IsEmpty && Resource is null && Value is null && PlayArea is null && Except is null && Relations.IsDefaultOrEmpty && AttachedTo is null && CorrespondingTo is null;

    /// <summary>Whether every card in the areas read is kept: no criterion but <see cref="Areas"/> is set.</summary>
    public bool KeepsEveryCard => Kinds.IsDefaultOrEmpty && !NemesisMinion && !ControlledByYou && !OwnedByYou && EngagedWith is null
        && Trait is null && NotTrait is null && Title is null && Form is null && FaceUp is null && Set is null && Classes.IsDefaultOrEmpty && Resource is null && Value is null
        && PlayArea is null && Except is null && Relations.IsDefaultOrEmpty && AttachedTo is null && CorrespondingTo is null;

    /// <summary>Whether the card another card is attached to decides membership.</summary>
    public bool ReadsAttachment => AttachedTo is not null;

    /// <summary>Whether the card a scenario pairs with another decides membership.</summary>
    public bool ReadsCorrespondence => CorrespondingTo is not null;

    /// <summary>Whether a relation to referenced cards decides membership: attached to one, corresponding to one, or one of <see cref="Relations"/>.</summary>
    public bool ReadsRelation => ReadsAttachment || ReadsCorrespondence || !Relations.IsDefaultOrEmpty;

    /// <summary>Whether a card's control decides membership.</summary>
    public bool ReadsControl => ControlledByYou;

    /// <summary>Whether a minion's engagement decides membership.</summary>
    public bool ReadsEngagement => EngagedWith is not null;

    /// <summary>Whether the play area a card is in decides membership.</summary>
    public bool ReadsPlayArea => PlayArea is not null;

    /// <summary>Whether a card's current traits decide membership.</summary>
    public bool ReadsTraits => Trait is not null || NotTrait is not null;

    /// <summary>Whether membership depends on which player resolves the ability.</summary>
    public bool ReadsResolver => ControlledByYou || OwnedByYou || EngagedWith == AbilityPlayer.You
        || PlayArea == AbilityCardPlayArea.You
        || NamesResolver(AttachedTo) || NamesResolver(CorrespondingTo)
        || Areas.Any(area => area is AbilitySearchArea.YourHand or AbilitySearchArea.YourDeck or AbilitySearchArea.YourDiscardPile
            or AbilitySearchArea.YourNemesisSetAside);

    private static bool NamesResolver(AbilityCardSelection? reference) => reference is AbilityCardSelection.Bound
    {
        Binding: AbilityCardBinding.IdentityInForm or AbilityCardBinding.You,
    };

    /// <summary>Whether membership depends on the player the latest choice named.</summary>
    public bool ReadsChosenPlayer => EngagedWith == AbilityPlayer.ChosenPlayer;
}
