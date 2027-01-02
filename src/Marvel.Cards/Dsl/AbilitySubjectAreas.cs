using System.Collections.Immutable;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using In = Marvel.Cards.Dsl.AbilitySubjectArea;

namespace Marvel.Cards.Dsl;

/// <summary>Where the cards each effect record acts on may be.</summary>
/// <remarks>
/// rr:in-play-and-out-of-play.4: "Card abilities only interact with, and can only target, cards
/// that are in play (unless the ability text specifically refers to an out-of-play area)." A
/// record whose instruction is itself that reference (a move, a reveal, putting a card into play,
/// a choice among cards) takes its cards from <see cref="In.AnyArea"/>; every other record acts
/// only on cards <see cref="In.Play"/>. Every record has an arm in <see cref="Of"/>, a record
/// that takes no card says so, and <c>AbilitySubjectAreasTests</c> holds each record to an arm
/// that names every selection it carries.
/// </remarks>
internal static class AbilitySubjectAreas
{
    /// <summary>One card selection of a record, and where its cards may be.</summary>
    internal readonly record struct Subject(AbilityCardSelection? Cards, In Area);

#pragma warning disable CS8524 // No lowering makes an unnamed instruction.
    /// <summary>Every card selection the record carries, with where its cards may be.</summary>
    internal static ImmutableArray<Subject> Of(AbilityEffect node) => node switch
    {
        AbilityEffect.CardAction action => [new(action.Selection, action.Instruction switch
        {
            // rr:discard: a discard names a card in play, in a hand or on top of a deck.
            AbilityCardInstruction.Discard => In.AnyArea,
            // rr:reveal: a card is revealed from the deck or area the ability names.
            AbilityCardInstruction.Reveal => In.AnyArea,
            AbilityCardInstruction.Exhaust => In.Play,
            AbilityCardInstruction.Ready => In.Play,
            AbilityCardInstruction.DiscardEach => In.Play,
            AbilityCardInstruction.GiveAdditionalBoost => In.Play,
            AbilityCardInstruction.SoakDamage => In.Play,
            AbilityCardInstruction.ReplaceThreatWithDamage => In.Play,
            AbilityCardInstruction.ResolveSpecials => In.Play,
            AbilityCardInstruction.PreventThreatRemoval => In.Play,
            AbilityCardInstruction.PreventThwarting => In.Play,
            AbilityCardInstruction.PreventReady => In.Play,
            AbilityCardInstruction.DeclareDefender => In.Play,
            AbilityCardInstruction.MoveActiveCounter => In.Play,
        })],

        // rr:move: a move names the card and where it is; the card it goes onto is in play.
        AbilityEffect.MoveCard move => [new(move.Cards, In.AnyArea), new(move.Host, In.Play)],
        // rr:play-put-into-play: a card is put into play from an out-of-play area.
        AbilityEffect.PutIntoPlay entry => [new(entry.Card, In.AnyArea)],
        // rr:attach-to: the attachment comes from where the ability names; its host is in play.
        AbilityEffect.Attach attach => [new(attach.Cards, In.AnyArea), new(attach.To, In.Play)],
        AbilityEffect.StoreBeneath store => [new(store.Cards, In.AnyArea), new(store.Host, In.Play)],
        // The cards a setup instruction names are set aside or in a deck.
        AbilityEffect.InitializeAuxiliaryDeck deck => [new(deck.Cards, In.AnyArea)],
        // rr:choose-game-element: the choice names its own candidates; what is then done with
        // the chosen card is the body's record to answer.
        AbilityEffect.ChooseCard choice => [new(choice.From, In.AnyArea)],
        AbilityCostEffect.ChooseCards choice => [new(choice.From, In.AnyArea)],
        // A campaign reward is consumed from play.
        AbilityCostEffect.ConsumeCampaignCard consume => [new(consume.Card, In.Play)],
        AbilityCostEffect.RemoveChosenCounters counters => [new(counters.Card, In.Play)],
        AbilityEffect.ChooseCardsToHand retrieval => [new(retrieval.From, In.AnyArea)],
        // rr:deal-deal-an-encounter-card: the card is dealt from where the ability names.
        AbilityEffect.DealEncounterCard deal => [new(deal.Card, In.AnyArea)],

        // rr:flip names a card in play; a card outside play has no side that shows.
        AbilityEffect.Flip flip => [new(flip.Cards, In.Play)],
        AbilityEffect.Heal heal => [new(heal.Card, In.Play)],
        AbilityEffect.SetHitPoints assignment => [new(assignment.Card, In.Play)],
        AbilityEffect.Damage damage => [new(damage.Cards, In.Play)],
        AbilityEffect.AttackDamage damage => [new(damage.Cards, In.Play)],
        AbilityEffect.MoveDamage move => [new(move.From, In.Play), new(move.To, In.Play)],
        AbilityEffect.IndirectDamage damage => [new(damage.Among, In.Play)],
        // rr:status-cards: a status card is placed on its character. The engine holds it there,
        // outside the areas in play, so the status card a replacement names is never among them.
        AbilityEffect.ReplaceStatus status => [new(status.Card, In.AnyArea)],
        AbilityEffect.GiveStatus status => [new(status.Cards, In.Play)],
        AbilityEffect.RemoveStatuses removal => [new(removal.Cards, In.Play)],
        AbilityEffect.ChooseStatusRecipients recipients => [new(recipients.From, In.Play)],
        AbilityRecipientEffect.ChooseHealRecipients recipients => [new(recipients.From, In.Play)],
        AbilityEffect.PlaceThreat threat => [new(threat.Schemes, In.Play)],
        AbilityEffect.RemoveThreat threat => [new(threat.Schemes, In.Play), new(threat.OverridesCannotFrom, In.Play)],
        AbilityEffect.MoveThreat move => [new(move.From, In.Play), new(move.To, In.Play)],
        AbilityCounterEffect.PlaceCounters counters => [new(counters.Card, In.Play)],
        AbilityCounterEffect.RemoveCounters counters => [new(counters.Card, In.Play)],
        AbilityCounterEffect.MoveCounters move => [new(move.From, In.Play), new(move.To, In.Play)],
        AbilityEffect.GrantTrait grant => [new(grant.Cards, In.Play)],
        AbilityEffect.GrantField grant => [new(grant.Cards, In.Play)],
        AbilityEffect.PreventDamageWhile prevention => [new(prevention.Target, In.Play)],
        AbilityEffect.DelayedDiscard delayed => [new(delayed.Card, In.Play)],
        AbilityEffect.ExhaustAnyNumber exhaustion => [new(exhaustion.From, In.Play)],
        AbilityEffect.Power power => [new(power.Target, In.Play)],
        AbilityEffect.ThwartGroup group => [new(group.Schemes, In.Play)],
        AbilityEffect.ActivateEnemies activation => [new(activation.Enemies, In.Play), new(activation.Against, In.Play)],
        AbilityGameAreaEffect.CreateGameArea area => [new(area.Scheme, In.Play)],

        // These carry no card selection: they hold other effects, name players or decks by
        // their own words, or act on the source and the occurrence that triggered them.
        AbilityEffect.Sequence or AbilityEffect.Simultaneous or AbilityEffect.Conditional or AbilityEffect.Dependent
            or AbilityEffect.EachPlayer or AbilityEffect.ForEach or AbilityEffect.EachTime or AbilityEffect.Choose
            or AbilityEffect.AfterActivation or AbilityEffect.Spend or AbilityCostEffect.SpendChosen
            or AbilityCostEffect.InvocationTop or AbilityCostEffect.DiscardUntilMinionEngaged
            or AbilityCostEffect.DealEncounterToYou or AbilityEffect.Search
            or AbilityEffect.Fixed or AbilityEffect.DelayedStun
            or AbilityEffect.ResolveInvocation or AbilityEffect.DiscardInvocation or AbilityEffect.ReturnInvocation
            or AbilityActivityEffect.Grant or AbilityActivityEffect.Ignore or AbilityEffect.ReleaseBeneath
            or AbilityEffect.ChangeForm or AbilityEffect.AllowPlayBeneath or AbilityEffect.AllowPlayFromDiscard
            or AbilityEffect.Draw or AbilityEffect.DrawToHandSize or AbilityEffect.PreventThreat
            or AbilityEffect.PreventDamage or AbilityEffect.PreventDamageFrom or AbilityEffect.ModifyPlayedEvent
            or AbilityEffect.GainSurge or AbilityEffect.Generate or AbilityEffect.DoubleResourceFor
            or AbilityEffect.Shuffle or AbilityEffect.DefineBaseValue or AbilityEffect.DefineProfile
            or AbilityEffect.GrantTraitCharacters or AbilityEffect.GrantControlledCharacters
            or AbilityEffect.DealEncounterCards or AbilityEffect.EngageTopAsMinion or AbilityEffect.DiscardTop
            or AbilityEffect.DiscardUntil or AbilityEffect.RecruitDiscarded or AbilityEffect.ChooseTopForHand
            or AbilityEffect.InspectEncounterTop or AbilityEffect.InspectDiscardOrderEncounterTop
            or AbilityEffect.ChooseDiscardToShuffle or AbilityEffect.DiscardResourceIcons
            or AbilityEffect.DiscardHandCards or AbilityEffect.DiscardHandWithResource
            or AbilityEffect.DiscardHandOfKind or AbilityEffect.RecoverDiscardedByResource
            or AbilityEnemyDamageEffect or AbilityCardPlayEffect or AbilityRoundEffect or AbilityPricingEffect => [],

        _ => throw new RulesNotImplementedException(
            $"effect record '{node.GetType().Name}' does not say where its cards may be"),
    };
#pragma warning restore CS8524

    /// <summary>Whether a selection, as written, can only select cards outside play.</summary>
    /// <param name="cards">The selection.</param>
    /// <param name="chosenOutsidePlay">Whether <c>chosen</c> names a card that was chosen or found outside play and has not yet been acted on.</param>
    /// <remarks>
    /// A selection that names its areas says so itself. One bound while the ability resolves, or
    /// answered by a named query, is known only on the board, and admission judges it there.
    /// </remarks>
    internal static bool OutsidePlay(AbilityCardSelection? cards, bool chosenOutsidePlay) => cards switch
    {
        null => false,
        AbilityCardSelection.Filtered select => select.Filter.OutOfPlay,
        AbilityCardSelection.InPlayerArea area => !DeckTypes.IsInPlay(area.Area),
        AbilityCardSelection.TopOf or AbilityCardSelection.AtRandom or AbilityCardSelection.DefeatedAllyInYourDiscardPile => true,
        // A discarded card lies outside play; an exhausted card is read only while it stays in play.
        AbilityCardSelection.Receipt receipt => receipt.Of == AbilityReceipt.Discarded,
        AbilityCardSelection.Bound bound => bound.Binding == AbilityCardBinding.Chosen && chosenOutsidePlay,
        AbilityCardSelection.FirstAvailable fallback =>
            !fallback.Options.IsEmpty && fallback.Options.All(option => OutsidePlay(option, chosenOutsidePlay)),
        AbilityCardSelection.Union union => union.Members.All(member => OutsidePlay(member, chosenOutsidePlay)),
        AbilityCardSelection.WithTrait filtered => OutsidePlay(filtered.Cards, chosenOutsidePlay),
        AbilityCardSelection.WithStatus filtered => OutsidePlay(filtered.Cards, chosenOutsidePlay),
        AbilityCardSelection.Last last => OutsidePlay(last.Cards, chosenOutsidePlay),
        AbilityCardSelection.InObjectIdOrder ordered => OutsidePlay(ordered.Cards, chosenOutsidePlay),
        AbilityCardSelection.Discardable filtered => OutsidePlay(filtered.Cards, chosenOutsidePlay),
        AbilityCardSelection.Ranked ranked => OutsidePlay(ranked.Cards, chosenOutsidePlay),
        // A name is bound by a choice from a select of cards in play (AbilityStructuralLowering).
        AbilityCardSelection.Query or AbilityCardSelection.StatusCardsOn or AbilityCardSelection.Titled
            or AbilityCardSelection.EnemiesWithTrait or AbilityCardSelection.WithMatchingPlayerArea
            or AbilityCardSelection.DefeatedWithProfile or AbilityCardSelection.Named => false,
        _ => throw new RulesNotImplementedException(
            $"card selection '{cards.GetType().Name}' does not say whether it names an area outside play"),
    };
}
