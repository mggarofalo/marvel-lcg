using System.Collections.Immutable;
using Marvel.Rules.State;
using Marvel.Rules.Play;

namespace Marvel.Cards.Dsl;

/// <summary>A checked, inert instruction in an ability program.</summary>
public abstract record AbilityEffect
{
    // Engine choice: peer instruction families are owned by this assembly.
    private protected AbilityEffect() { }

    /// <summary>Resolve the Special of the exact Invocation captured before payment.</summary>
    public sealed record ResolveInvocation : AbilityEffect;

    /// <summary>Place this Invocation in its own discard pile and refresh its public top.</summary>
    public sealed record DiscardInvocation : AbilityEffect;

    /// <summary>Return the captured physical Invocation after its Special completes.</summary>
    public sealed record ReturnInvocation : AbilityEffect;

    /// <summary>Select up to a bounded number of physical out-of-play cards to add to your hand.</summary>
    public sealed record ChooseCardsToHand(AbilityCardSelection From, int Maximum) : AbilityEffect;

    /// <summary>Select one bounded distinct group before giving each character a status; a <paramref name="Count"/> chooses exactly that many as are available.</summary>
    public sealed record ChooseStatusRecipients(AbilityCardSelection From, string Status, int Maximum, AbilityNumber? Count = null) : AbilityEffect;

    /// <summary>Return this host's stored cards to their owners, optionally removing the host.</summary>
    public sealed record ReleaseBeneath(bool RemoveHost, bool Rescue = false) : AbilityEffect
    {
        /// <summary>Shuffle the stored physical Invocations into their bound deck.</summary>
        public bool InvocationDeck { get; init; }
    }

    /// <summary>Attach selected encounter attachments to a specified host.</summary>
    /// <summary>Cards are attached to the one card named (rr:attach-to.3.1), or with none named each where its own row's attachTo says.</summary>
    public sealed record Attach(AbilityCardSelection Cards, AbilityCardSelection? To) : AbilityEffect;

    /// <summary>Store selected cards out of play beneath a host, optionally choosing a random subset.</summary>
    public sealed record StoreBeneath(AbilityCardSelection Cards, AbilityCardSelection Host, bool FaceUp, int? RandomCount) : AbilityEffect;

    /// <summary>Resolve child effects in authored order; as one listed option, <paramref name="EverySentenceTargeted"/> requires each its own valid target.</summary>
    public sealed record Sequence(ImmutableArray<AbilityEffect> Effects, bool EverySentenceTargeted = false) : AbilityEffect;
    /// <summary>Resolve independent simultaneous effects in the permitted player order.</summary>
    public sealed record Simultaneous(ImmutableArray<AbilityEffect> Effects) : AbilityEffect;
    /// <summary>Resolve the branch selected by a live condition.</summary>
    public sealed record Conditional(AbilityCondition Test, AbilityEffect? Then, AbilityEffect? Else) : AbilityEffect;
    /// <summary>Resolve the continuation only after full success, or after no application.</summary>
    public sealed record Dependent(AbilityEffect Effect, AbilityEffect Continuation, bool OnFull) : AbilityEffect;
    /// <summary>Resolve an effect separately for each active player.</summary>
    public sealed record EachPlayer(AbilityEffect Effect) : AbilityEffect
    {
        /// <summary>Resolve only for the credited defeating player when specified.</summary>
        public bool DefeaterOnly { get; init; }
        /// <summary>Resolve in printed player order rather than a first-player-chosen order.</summary>
        public bool InPlayerOrder { get; init; }
    }
    /// <summary>Repeat an effect according to a numeric expression.</summary>
    public sealed record ForEach(AbilityNumber Count, AbilityEffect Effect) : AbilityEffect;
    /// <summary>Resolve a follow-up for each matching result of the preceding effect.</summary>
    public sealed record EachTime(AbilityEffect Effect, AbilityCondition When, AbilityEffect Then) : AbilityEffect
    {
        /// <summary>Finish the discard before traversing its ordered physical receipt.</summary>
        public bool AfterDiscard { get; init; }
    }
    /// <summary>A player chooses among authored effect options.</summary>
    public sealed record Choose(ImmutableArray<AbilityEffect> Options, ImmutableArray<string> Descriptions) : AbilityEffect;
    /// <summary>A player selects a card before resolving the effect with that binding.</summary>
    public sealed record ChooseCard(AbilityCardSelection From, AbilityEffect Effect) : AbilityEffect
    {
        /// <summary>The first player answers while the original player's resolution bindings remain intact.</summary>
        public bool FirstPlayerChooses { get; init; }

        /// <summary>The name the answer has inside <see cref="Effect"/>, beside <c>chosen</c>; null when the row gives none.</summary>
        public string? Name { get; init; }
    }
    /// <summary>Resolve an effect after the current enemy activation.</summary>
    public sealed record AfterActivation(AbilityEffect Effect) : AbilityEffect;
    /// <summary>An instruction whose only parameter is a card relation.</summary>
    public sealed record CardAction(AbilityCardInstruction Instruction, AbilityCardSelection Selection) : AbilityEffect;
    /// <summary>Heal damage from the selected card.</summary>
    public sealed record Heal(AbilityCardSelection Card, AbilityNumber Amount) : AbilityEffect;

    /// <summary>Assign a positive remaining value to the selected hit-point dial.</summary>
    public sealed record SetHitPoints(AbilityCardSelection Card, AbilityNumber Remaining) : AbilityEffect;
    /// <summary>Deal ordinary damage, optionally using the attack event verb.</summary>
    public sealed record Damage(AbilityCardSelection Cards, AbilityNumber Amount, bool AttackVerb) : AbilityEffect
    {
        /// <summary>Bypasses Tough only for this instruction's damage instances.</summary>
        public bool IgnoresTough { get; init; }
        /// <summary>Select up to this many distinct recipients before ordinary damage.</summary>
        public int? Maximum { get; init; }
        /// <summary>Taken, not dealt (rr:cost.12; ruling e4fb5b0b155bb23f): applies only where all of it can be taken.</summary>
        public bool Taken { get; init; }
    }
    /// <summary>Deal attack damage with its attack-specific rule handling.</summary>
    public sealed record AttackDamage(AbilityCardSelection Cards, AbilityNumber Amount) : AbilityEffect
    {
        /// <summary>Whether every recipient receives damage before any recipient is defeated.</summary>
        public bool SimultaneousPlacement { get; init; }
        /// <summary>Whether the power's allocation gives each recipient its share of a divided total.</summary>
        public bool Distributed { get; init; }
    }
    /// <summary>Move damage between cards, optionally as attack damage.</summary>
    public sealed record MoveDamage(AbilityCardSelection From, AbilityCardSelection To, AbilityNumber Amount, bool Attack) : AbilityEffect;
    /// <summary>Assign indirect damage among eligible characters.</summary>
    public sealed record IndirectDamage(AbilityCardSelection Among, AbilityNumber Amount) : AbilityEffect;
    /// <summary>Give a supported status to every selected card.</summary>
    public sealed record ReplaceStatus(AbilityCardSelection Card, string Status) : AbilityEffect;

    /// <summary>Gives a status to selected characters.</summary>
    public sealed record GiveStatus(AbilityCardSelection Cards, string Status) : AbilityEffect;

    /// <summary>Remove every selected status kind from selected in-play characters.</summary>
    public sealed record RemoveStatuses(AbilityCardSelection Cards, ImmutableArray<string> Statuses) : AbilityEffect;
    /// <summary>Change the selected player's form.</summary>
    public sealed record ChangeForm(AbilityPlayer Player, AbilityFormDestination Destination) : AbilityEffect;
    /// <summary>Flip every selected card: turn it over, or with <paramref name="FaceUp"/> turn it faceup or facedown where it lies (<c>rr:flip</c>).</summary>
    public sealed record Flip(AbilityCardSelection Cards, bool? FaceUp) : AbilityEffect;
    /// <summary>Permit matching cards beneath the source to be played as if in hand.</summary>
    public sealed record AllowPlayBeneath(CardKind Kind, string Trait) : AbilityEffect;
    /// <summary>Permit this ally to be played from its owner's discard during their turn.</summary>
    public sealed record AllowPlayFromDiscard : AbilityEffect;
    /// <summary>Draw a fixed number of cards for the selected players.</summary>
    public sealed record Draw(AbilityPlayerSelection Players, int Count) : AbilityEffect;
    /// <summary>Draw to the player's modified or printed hand size.</summary>
    public sealed record DrawToHandSize(AbilityPlayer Player, bool Printed) : AbilityEffect;
    /// <summary>Place threat on selected schemes.</summary>
    public sealed record PlaceThreat(AbilityCardSelection Schemes, AbilityNumber Amount) : AbilityEffect;
    /// <summary>Remove threat, with only the explicitly authored exception.</summary>
    public sealed record RemoveThreat(AbilityCardSelection Schemes, AbilityNumber Amount,
        AbilityCardSelection? OverridesCannotFrom) : AbilityEffect
    {
        /// <summary>Remove the quantity assigned to each power target.</summary>
        public bool Assigned { get; init; }
        /// <summary>Printed ceiling applied after event modifiers.</summary>
        public int? Maximum { get; init; }
    }
    /// <summary>Move threat between exact selected schemes.</summary>
    public sealed record MoveThreat(AbilityCardSelection From, AbilityCardSelection To, AbilityNumber Amount) : AbilityEffect
    {
        /// <summary>Moves all threat present on the selected source when scheduled.</summary>
        public bool All { get; init; }
    }
    /// <summary>Prevent an amount of the imminent threat.</summary>
    public sealed record PreventThreat(AbilityNumber Amount) : AbilityEffect;
    /// <summary>Prevent damage to the interrupted occurrence's recipient, paid for by <paramref name="Payment"/> when present.</summary>
    public sealed record PreventDamage(AbilityNumber Amount, AbilityCounterPayment? Payment = null) : AbilityEffect;
    /// <summary>Increase every damage or removal instance of the paid event.</summary>
    public sealed record ModifyPlayedEvent(string Kind, int Amount) : AbilityEffect;
    /// <summary>Gain this many instances of Surge.</summary>
    public sealed record GainSurge(long Instances) : AbilityEffect;
    /// <summary>An operation whose authored argument is a fixed marker.</summary>
    public sealed record Fixed(AbilityFixedInstruction Instruction) : AbilityEffect;
    /// <summary>Generate a fixed sequence of resource symbols.</summary>
    public sealed record Generate(string Resources) : AbilityEffect;
    /// <summary>A constant resource multiplier for a printed classification.</summary>
    public sealed record DoubleResourceFor(string Classification) : AbilityEffect;
    /// <summary>Shuffle an engine-supported search area.</summary>
    public sealed record Shuffle(AbilitySearchArea Area) : AbilityEffect;
    /// <summary>Spend one resource of each named type and a number of any type (rr:cost.3), before the arrow or as an option of a choice.</summary>
    /// <remarks>Before the arrow alone a price may take printed resources only (rr:printed.1), or resources each declared a different type.</remarks>
    public sealed record Spend(string Resources, int Generic, bool PrintedOnly = false, bool DistinctTypes = false) : AbilityEffect;
    /// <summary>Grant a live trait: continuously, or for the period <paramref name="Lasts"/> names.</summary>
    public sealed record GrantTrait(AbilityCardSelection Cards, string Trait, bool EachCard, AbilityGrantPeriod? Lasts) : AbilityEffect;
    /// <summary>Grant a supported modifier: continuously, or for the period <paramref name="Lasts"/> names.</summary>
    public sealed record GrantField(AbilityCardSelection Cards, string Field, AbilityNumber Amount, bool EachCard, AbilityGrantPeriod? Lasts) : AbilityEffect
    {
        /// <summary>The class of the cards' activities that gains this keyword; null when the cards themselves are granted the field.</summary>
        public Marvel.Rules.Timing.ActivityClass? Class { get; init; }
    }
    /// <summary>Define the source's own basic-power base before modifiers.</summary>
    public sealed record DefineBaseValue(string Field, AbilityNumber Value) : AbilityEffect;
    /// <summary>Grant lasting combat modifiers to the live set of characters with a trait.</summary>
    public sealed record GrantTraitCharacters(string Trait, ImmutableArray<string> Fields, long Amount, string Until) : AbilityEffect;
    /// <summary>Grant lasting modifiers to characters controlled by one player.</summary>
    public sealed record GrantControlledCharacters(AbilityPlayer Player, ImmutableArray<string> Fields, AbilityNumber Amount, string Until) : AbilityEffect;
    /// <summary>Prohibit damage to the source from matching damage sources.</summary>
    public sealed record PreventDamageFrom(CardKind SourceKind, string SourceTrait) : AbilityEffect;
    /// <summary>Prohibit damage to the source while a condition holds.</summary>
    public sealed record PreventDamageWhile(AbilityCondition Condition) : AbilityEffect
    {
        /// <summary>An explicitly named protected card; null protects the source itself.</summary>
        public AbilityCardSelection? Target { get; init; }
    }
    /// <summary>Discard the selected card when the named occurrence happens.</summary>
    public sealed record DelayedDiscard(AbilityCardSelection Card, string Condition) : AbilityEffect;
    /// <summary>Stun the character damaged by the bounded attack or activation.</summary>
    public sealed record DelayedStun(Marvel.Rules.Timing.ActivityKind? During, bool HeroOnly = false) : AbilityEffect;
    /// <summary>Deal facedown encounter cards to selected players.</summary>
    public sealed record DealEncounterCards(AbilityPlayerSelection Players, int Count) : AbilityEffect;
    /// <summary>Assign top physical player-deck cards the declared minion identity.</summary>
    public sealed record EngageTopAsMinion(AbilityPlayerSelection Players, int Count, string Profile) : AbilityEffect;
    /// <summary>A declarative temporary identity supplied by a constant card definition.</summary>
    public sealed record DefineProfile(EffectiveCardProfile Profile) : AbilityEffect;
    /// <summary>Deal one selected encounter card to a named player.</summary>
    public sealed record DealEncounterCard(AbilityCardSelection Card, AbilityPlayer Player) : AbilityEffect;
    /// <summary>Discard cards from a supported deck or the named players' decks.</summary>
    public sealed record DiscardTop(AbilitySearchArea From, AbilityPlayerSelection? Players, AbilityNumber Count) : AbilityEffect;
    /// <summary>Discard from the top of a deck until a card meeting <paramref name="For"/> is discarded, then do <paramref name="Result"/> with it.</summary>
    /// <remarks>
    /// rr:encounter-deck.2: "discard cards from the encounter deck until the discard condition is
    /// met or the encounter deck is empty." The criteria are the general selector's, read of each
    /// card once it lies in a discard pile, where it is open information (rr:discard-pile.2).
    /// </remarks>
    public sealed record DiscardUntil(AbilityCardFilter For, AbilityDiscardUntilResult Result) : AbilityEffect
    {
        /// <summary>The player explicitly instructed to reveal the match, or the resolving player.</summary>
        public AbilityPlayer Player { get; init; } = AbilityPlayer.You;
        /// <summary>The deck whose current contents bound the discard.</summary>
        public AbilitySearchArea From { get; init; } = AbilitySearchArea.EncounterDeck;
        /// <summary>A status card the same sentence gives the revealed match.</summary>
        public string? RevealStatus { get; init; }
    }
    /// <summary>Move the selected card, or with <paramref name="Each"/> every one, to <paramref name="To"/>; a deck names its <paramref name="Position"/> (<c>rr:move</c>).</summary>
    public sealed record MoveCard(AbilityCardSelection Cards, AbilityMoveDestination To, AbilityDeckPosition? Position, bool Each) : AbilityEffect
    {
        /// <summary>The card a move beneath or onto another card goes to; null for every other destination.</summary>
        public AbilityCardSelection? Host { get; init; }

        /// <summary>The declared area a move to <see cref="AbilityMoveDestination.Declared"/> goes to; null for every other destination.</summary>
        public AbilityDeclaredArea? DeclaredArea { get; init; }
    }
    /// <summary>Search the areas <paramref name="For"/> names, or a deck's <paramref name="Top"/> cards, for one card meeting it, then resolve <paramref name="Then"/> with that card as <c>chosen</c> (<c>rr:search</c>).</summary>
    public sealed record Search(AbilityCardFilter For, int? Top, AbilityEffect Then) : AbilityEffect;
    /// <summary>Put a matching physical discarded minion into play engaged with the resolver.</summary>
    public sealed record RecruitDiscarded(string? Face) : AbilityEffect
    {
        /// <summary>Select the first discarded minion with this printed trait.</summary>
        public string? Trait { get; init; }
    }
    /// <summary>Put a selected card into play where the rules put its type, for one player.</summary>
    /// <remarks>
    /// <c>rr:play-put-into-play</c> names the act. The place follows the card's type:
    /// <c>rr:minion</c> engages a minion with the player, and an ally enters that player's play
    /// area under their control. <paramref name="Player"/> is the player the ability names; with
    /// none named it is the resolving player, and the first player when no player resolves the
    /// ability (<c>rr:first-player.2</c>). <paramref name="IntoGameArea"/> is the one place an
    /// ability states instead: a villain added to the resolving player's own game area
    /// (<c>pack:mc11:areas</c>). That the record carries no other place is ours.
    /// </remarks>
    public sealed record PutIntoPlay(AbilityCardSelection Card, AbilityPlayer? Player, bool IntoGameArea) : AbilityEffect;
    /// <summary>Choose one of the top cards for hand; the others are discarded or, with <paramref name="RestToBottom"/>, ordered onto the deck bottom.</summary>
    public sealed record ChooseTopForHand(int Count, bool RestToBottom = false) : AbilityEffect;
    /// <summary>Privately inspect encounter deck tops and retain the number of treacheries.</summary>
    public sealed record InspectEncounterTop(int Count, string Result) : AbilityEffect;
    /// <summary>Privately look at a bounded encounter group, discard one, and order survivors.</summary>
    public sealed record InspectDiscardOrderEncounterTop(int Count) : AbilityEffect;
    /// <summary>Exhaust any number of the selected ready cards, recording how many were exhausted.</summary>
    public sealed record ExhaustAnyNumber(AbilityCardSelection From) : AbilityEffect;
    /// <summary>Choose differently titled discarded cards to shuffle into the deck.</summary>
    public sealed record ChooseDiscardToShuffle(int Maximum) : AbilityEffect
    {
        /// <summary>Minimum number of selected cards.</summary>
        public int Minimum { get; init; } = 1;
        /// <summary>Whether selected cards must have different printed titles.</summary>
        public bool DifferentTitles { get; init; } = true;
        /// <summary>A printed resource every selected card must generate, or null for any card.</summary>
        public char? Resource { get; init; }
        /// <summary>The printed card set every selected card belongs to, or null for any set.</summary>
        public string? Set { get; init; }
    }
    /// <summary>Discard a minimal hand-card group providing the requested printed icons, as far as possible.</summary>
    public sealed record DiscardResourceIcons(AbilityNumber Count) : AbilityEffect
    {
        /// <summary>Eligible printed resource types; empty means any type.</summary>
        public string Resources { get; init; } = "";
    }
    /// <summary>Choose a counted set of cards from your hand to discard.</summary>
    public sealed record DiscardHandCards(AbilityNumber Count) : AbilityEffect;
    /// <summary>Discard hand cards that generate a specified resource.</summary>
    public sealed record DiscardHandWithResource(char Resource) : AbilityEffect;
    /// <summary>Discard every hand card of a printed card kind.</summary>
    public sealed record DiscardHandOfKind(CardKind Kind) : AbilityEffect;
    /// <summary>Recover cards discarded this way with a printed resource.</summary>
    public sealed record RecoverDiscardedByResource(char Resource) : AbilityEffect;

    /// <summary>A labeled attack, defense, or thwart containing an effect; <c>Initiated</c> powers began with their ability.</summary>
    public sealed record Power(AbilityPowerKind Kind, AbilityCardSelection? Target, AbilityEffect Effect, bool AutomaticTarget, bool Initiated = false) : AbilityEffect
    {
        /// <summary>Choose this many distinct attack targets, or all available if fewer exist.</summary>
        public AbilityNumber? TargetCount { get; init; }
        /// <summary>Whether <see cref="TargetCount"/> is a total divided among repeated attack targets.</summary>
        public bool Distributed { get; init; }
        /// <summary>The name the power's targets have inside <see cref="Effect"/>; null when the row gives none.</summary>
        public string? Name { get; init; }
        /// <summary>What this attack gains, or this thwart ignores, from its start: each alone or under the test its text states.</summary>
        public ImmutableArray<AbilityEffect> Grants { get; init; } = [];
    }
    /// <summary>A rule-specific way to select schemes and run a thwart power.</summary>
    public sealed record ThwartGroup(AbilityThwartSelection Selection, AbilityCardSelection Schemes, Power Thwart) : AbilityEffect
    {
        /// <summary>The total threat allocated by a distributed thwart.</summary>
        public int DistributionTotal { get; init; }
    }
    /// <summary>Schedule attacks or schemes by the selected enemies.</summary>
    public sealed record ActivateEnemies(AbilityActivationKind Kind, AbilityCardSelection Enemies, AbilityCardSelection? Against,
        bool EngagedHero, bool Dynamic) : AbilityEffect
    {
        /// <summary>Select one enemy, with ties decided by the first player.</summary>
        public bool ChooseOneEnemy { get; init; }
        /// <summary>Modify ATK or SCH only for the activations scheduled by this instruction.</summary>
        public AbilityNumber? Modifier { get; init; }
        /// <summary>Whether this attack may receive new boost cards.</summary>
        public bool DealBoostCards { get; init; } = true;
    }
}
