using Marvel.Cards.Dsl;
using Marvel.Rules.Play;

namespace Marvel.Cards.Run;

/// <summary>How one compiled effect record words itself for an offer's description.</summary>
/// <remarks>
/// Every concrete <see cref="AbilityEffect"/> record has exactly one arm in
/// <see cref="For"/>, and no lookup falls back to an answer: a record without
/// an arm raises, and <c>AbilityEffectPhraseTests</c> fails for it. A frame's
/// phrase is composed from its children's, so a program built from kernel
/// words is described without wording of its own.
/// <para>
/// This is its own switch rather than a member of
/// <see cref="AbilityEffectAdmission"/>: admission decides what the engine
/// allows, and a phrase decides nothing, so the two change for different
/// reasons. A phrase reads the record alone, never the board, so it cannot
/// say anything about a hidden card that the printed instruction does not.
/// </para>
/// <para>
/// The phrase is an offer's description. Only a fact the record cannot know
/// is added around it, by the named context wrappers of
/// <see cref="AbilityAffordanceDescription"/>: the board, a pending
/// assignment or the triggering occurrence.
/// </para>
/// </remarks>
internal static class AbilityEffectPhrase
{
    /// <summary>The words for one record: a clause, lower-case and without a full stop.</summary>
    internal delegate string PhraseRule(AbilityEffect node);

    /// <summary>The effect's phrase as a sentence, or null when it says nothing.</summary>
    /// <remarks>
    /// An amount of damage or threat removal is the printed one, so a sentence
    /// holding one says the result can still change; the wording is ours.
    /// </remarks>
    internal static string? Sentence(AbilityEffect effect) => Label(effect) is { } label
        ? label + "." + (Changeable(effect) ? " " + CanChange : "") : null;

    /// <summary>The note a sentence with a printed damage or threat-removal amount ends with.</summary>
    internal const string CanChange = "Modifiers, prevention and later effects can change the result.";

    private static bool Changeable(AbilityEffect effect) =>
        effect is AbilityEffect.Damage or AbilityEffect.AttackDamage or AbilityEffect.IndirectDamage or AbilityEffect.RemoveThreat
        || AbilityEffectStructure.AllEffectChildren(effect).Any(Changeable);

    /// <summary>The effect's phrase as a control's label: a capitalised clause without a full stop.</summary>
    internal static string? Label(AbilityEffect effect) =>
        Clause(effect) is { Length: > 0 } clause ? char.ToUpperInvariant(clause[0]) + clause[1..] : null;

    /// <summary>The effect's phrase as a clause, for a frame to join with others.</summary>
    internal static string Clause(AbilityEffect effect) => For(effect)(effect);

    /// <summary>The rule of this effect's record.</summary>
    /// <remarks>
    /// The one switch over effect records for wording. Its only fallback
    /// raises, and <c>AbilityEffectPhraseTests</c> holds every record to an
    /// arm of its own.
    /// </remarks>
    internal static PhraseRule For(AbilityEffect node) => node switch
    {
        AbilityEffect.Sequence => Rule<AbilityEffect.Sequence>(AbilityFramePhrases.Sequence),
        AbilityEffect.Simultaneous => Rule<AbilityEffect.Simultaneous>(AbilityFramePhrases.Simultaneous),
        AbilityEffect.Conditional => Rule<AbilityEffect.Conditional>(AbilityFramePhrases.Conditional),
        AbilityEffect.Dependent => Rule<AbilityEffect.Dependent>(AbilityFramePhrases.Dependent),
        AbilityEffect.EachPlayer => Rule<AbilityEffect.EachPlayer>(AbilityFramePhrases.EachPlayer),
        AbilityEffect.ForEach => Rule<AbilityEffect.ForEach>(AbilityFramePhrases.ForEach),
        AbilityEffect.EachTime => Rule<AbilityEffect.EachTime>(AbilityFramePhrases.EachTime),
        AbilityEffect.Choose => Rule<AbilityEffect.Choose>(AbilityFramePhrases.Choose),
        AbilityEffect.ChooseCard => Rule<AbilityEffect.ChooseCard>(AbilityFramePhrases.ChooseCard),
        AbilityCostEffect.ChooseCards => Rule<AbilityCostEffect.ChooseCards>(AbilityFramePhrases.ChooseCards),
        AbilityCostEffect.SpendChosen => Rule<AbilityCostEffect.SpendChosen>(AbilityCostPhrases.SpendChosen),
        AbilityCostEffect.RemoveChosenCounters => Rule<AbilityCostEffect.RemoveChosenCounters>(AbilityTokenPhrases.RemoveChosenCounters),
        AbilityCostEffect.InvocationTop => Rule<AbilityCostEffect.InvocationTop>(AbilityCostPhrases.InvocationTop),
        AbilityCostEffect.DiscardUntilMinionEngaged => Rule<AbilityCostEffect.DiscardUntilMinionEngaged>(AbilityCostPhrases.DiscardUntilMinionEngaged),
        AbilityCostEffect.DealEncounterToYou => Rule<AbilityCostEffect.DealEncounterToYou>(AbilityCostPhrases.DealEncounterToYou),
        AbilityCostEffect.ConsumeCampaignCard => Rule<AbilityCostEffect.ConsumeCampaignCard>(AbilityCostPhrases.ConsumeCampaignCard),
        AbilityEffect.AfterActivation => Rule<AbilityEffect.AfterActivation>(AbilityFramePhrases.AfterActivation),
        AbilityEffect.DelayedDiscard => Rule<AbilityEffect.DelayedDiscard>(AbilityCardPhrases.DelayedDiscard),
        AbilityEffect.DelayedStun => Rule<AbilityEffect.DelayedStun>(AbilityTokenPhrases.DelayedStun),
        AbilityEffect.Power => Rule<AbilityEffect.Power>(AbilityFramePhrases.Power),
        AbilityEffect.ThwartGroup => Rule<AbilityEffect.ThwartGroup>(AbilityFramePhrases.ThwartGroup),
        AbilityEffect.ActivateEnemies => Rule<AbilityEffect.ActivateEnemies>(AbilityModifierPhrases.ActivateEnemies),
        AbilityEffect.Heal => Rule<AbilityEffect.Heal>(AbilityTokenPhrases.Heal),
        AbilityEffect.SetHitPoints => Rule<AbilityEffect.SetHitPoints>(AbilityTokenPhrases.SetHitPoints),
        AbilityEffect.Damage => Rule<AbilityEffect.Damage>(AbilityTokenPhrases.Damage),
        AbilityEffect.AttackDamage => Rule<AbilityEffect.AttackDamage>(AbilityTokenPhrases.AttackDamage),
        AbilityEffect.IndirectDamage => Rule<AbilityEffect.IndirectDamage>(AbilityTokenPhrases.IndirectDamage),
        AbilityEffect.MoveDamage => Rule<AbilityEffect.MoveDamage>(AbilityTokenPhrases.MoveDamage),
        AbilityEffect.PlaceThreat => Rule<AbilityEffect.PlaceThreat>(AbilityTokenPhrases.PlaceThreat),
        AbilityEffect.RemoveThreat => Rule<AbilityEffect.RemoveThreat>(AbilityTokenPhrases.RemoveThreat),
        AbilityEffect.MoveThreat => Rule<AbilityEffect.MoveThreat>(AbilityTokenPhrases.MoveThreat),
        AbilityEffect.PreventThreat => Rule<AbilityEffect.PreventThreat>(AbilityTokenPhrases.PreventThreat),
        AbilityEffect.PreventDamage => Rule<AbilityEffect.PreventDamage>(AbilityTokenPhrases.PreventDamage),
        AbilityEffect.PreventDamageFrom => Rule<AbilityEffect.PreventDamageFrom>(AbilityTokenPhrases.PreventDamageFrom),
        AbilityEffect.PreventDamageWhile => Rule<AbilityEffect.PreventDamageWhile>(AbilityTokenPhrases.PreventDamageWhile),
        AbilityCounterEffect.PlaceCounters => Rule<AbilityCounterEffect.PlaceCounters>(AbilityTokenPhrases.PlaceCounters),
        AbilityCounterEffect.RemoveCounters => Rule<AbilityCounterEffect.RemoveCounters>(AbilityTokenPhrases.RemoveCounters),
        AbilityCounterEffect.MoveCounters => Rule<AbilityCounterEffect.MoveCounters>(AbilityTokenPhrases.MoveCounters),
        AbilityEnemyDamageEffect.HealOnEnemyDamage => Rule<AbilityEnemyDamageEffect.HealOnEnemyDamage>(AbilityTokenPhrases.HealOnEnemyDamage),
        AbilityEnemyDamageEffect.IncreaseExcessDamage => Rule<AbilityEnemyDamageEffect.IncreaseExcessDamage>(AbilityTokenPhrases.IncreaseExcessDamage),
        AbilityEffect.DealEncounterCard => Rule<AbilityEffect.DealEncounterCard>(AbilityCardPhrases.DealEncounterCard),
        AbilityGameAreaEffect.CreateGameArea => Rule<AbilityGameAreaEffect.CreateGameArea>(AbilityCardPhrases.CreateGameArea),
        AbilityEffect.ResolveInvocation => Rule<AbilityEffect.ResolveInvocation>(AbilityModifierPhrases.ResolveInvocation),
        AbilityEffect.DiscardInvocation => Rule<AbilityEffect.DiscardInvocation>(AbilityModifierPhrases.DiscardInvocation),
        AbilityEffect.ReturnInvocation => Rule<AbilityEffect.ReturnInvocation>(AbilityModifierPhrases.ReturnInvocation),
        AbilityActivityEffect.Grant => Rule<AbilityActivityEffect.Grant>(AbilityActivityGrants.Phrase),
        AbilityActivityEffect.Ignore => Rule<AbilityActivityEffect.Ignore>(AbilityIgnores.Phrase),
        AbilityEffect.ModifyPlayedEvent => Rule<AbilityEffect.ModifyPlayedEvent>(AbilityModifierPhrases.ModifyPlayedEvent),
        AbilityEffect.ChangeForm => Rule<AbilityEffect.ChangeForm>(AbilityModifierPhrases.ChangeForm),
        AbilityEffect.Flip => Rule<AbilityEffect.Flip>(AbilityFlips.Phrase),
        AbilityEffect.ReplaceStatus => Rule<AbilityEffect.ReplaceStatus>(AbilityTokenPhrases.ReplaceStatus),
        AbilityEffect.RemoveStatuses => Rule<AbilityEffect.RemoveStatuses>(AbilityTokenPhrases.RemoveStatuses),
        AbilityEffect.GiveStatus => Rule<AbilityEffect.GiveStatus>(AbilityTokenPhrases.GiveStatus),
        AbilityEffect.Draw => Rule<AbilityEffect.Draw>(AbilityCardPhrases.Draw),
        AbilityEffect.DrawToHandSize => Rule<AbilityEffect.DrawToHandSize>(AbilityCardPhrases.DrawToHandSize),
        AbilityEffect.GainSurge => Rule<AbilityEffect.GainSurge>(AbilityModifierPhrases.GainSurge),
        AbilityCardPlayEffect.PlayFromHand => Rule<AbilityCardPlayEffect.PlayFromHand>(AbilityModifierPhrases.PlayFromHand),
        AbilityRoundEffect.MarkThisRound => Rule<AbilityRoundEffect.MarkThisRound>(AbilityModifierPhrases.MarkThisRound),
        AbilityEffect.Generate => Rule<AbilityEffect.Generate>(AbilityModifierPhrases.Generate),
        AbilityEffect.DoubleResourceFor => Rule<AbilityEffect.DoubleResourceFor>(AbilityModifierPhrases.DoubleResourceFor),
        AbilityPricingEffect.ReduceSelfCostPerControlledTrait => Rule<AbilityPricingEffect.ReduceSelfCostPerControlledTrait>(AbilityModifierPhrases.ReduceSelfCostPerControlledTrait),
        AbilityPricingEffect.ReduceSelfCostPerEngagedMinion => Rule<AbilityPricingEffect.ReduceSelfCostPerEngagedMinion>(AbilityModifierPhrases.ReduceSelfCostPerEngagedMinion),
        AbilityPricingEffect.ReduceUpgradeCostOnThis => Rule<AbilityPricingEffect.ReduceUpgradeCostOnThis>(AbilityModifierPhrases.ReduceUpgradeCostOnThis),
        AbilityPricingEffect.ReduceFirstAllyCost => Rule<AbilityPricingEffect.ReduceFirstAllyCost>(AbilityModifierPhrases.ReduceFirstAllyCost),
        AbilityPricingEffect.IncreaseNextEventCost => Rule<AbilityPricingEffect.IncreaseNextEventCost>(AbilityModifierPhrases.IncreaseNextEventCost),
        AbilityPricingEffect.ReduceNextCardCost => Rule<AbilityPricingEffect.ReduceNextCardCost>(AbilityModifierPhrases.ReduceNextCardCost),
        AbilityEffect.AllowPlayBeneath => Rule<AbilityEffect.AllowPlayBeneath>(AbilityModifierPhrases.AllowPlayBeneath),
        AbilityEffect.AllowPlayFromDiscard => Rule<AbilityEffect.AllowPlayFromDiscard>(AbilityModifierPhrases.AllowPlayFromDiscard),
        AbilityEffect.Attach => Rule<AbilityEffect.Attach>(AbilityCardPhrases.Attach),
        AbilityEffect.ReleaseBeneath => Rule<AbilityEffect.ReleaseBeneath>(AbilityCardPhrases.ReleaseBeneath),
        AbilityEffect.StoreBeneath => Rule<AbilityEffect.StoreBeneath>(AbilityCardPhrases.StoreBeneath),
        AbilityEffect.ChooseStatusRecipients => Rule<AbilityEffect.ChooseStatusRecipients>(AbilityTokenPhrases.ChooseStatusRecipients),
        AbilityRecipientEffect.ChooseHealRecipients => Rule<AbilityRecipientEffect.ChooseHealRecipients>(AbilityTokenPhrases.ChooseHealRecipients),
        AbilityEffect.ChooseCardsToHand => Rule<AbilityEffect.ChooseCardsToHand>(AbilityCardPhrases.ChooseCardsToHand),
        AbilityEffect.ExhaustAnyNumber => Rule<AbilityEffect.ExhaustAnyNumber>(AbilityCardPhrases.ExhaustAnyNumber),
        AbilityEffect.InitializeAuxiliaryDeck => Rule<AbilityEffect.InitializeAuxiliaryDeck>(AbilityCardPhrases.InitializeAuxiliaryDeck),
        AbilityEffect.Shuffle => Rule<AbilityEffect.Shuffle>(AbilityCardPhrases.Shuffle),
        AbilityEffect.GrantTrait => Rule<AbilityEffect.GrantTrait>(AbilityModifierPhrases.GrantTrait),
        AbilityEffect.GrantField => Rule<AbilityEffect.GrantField>(AbilityModifierPhrases.GrantField),
        AbilityEffect.DefineBaseValue => Rule<AbilityEffect.DefineBaseValue>(AbilityModifierPhrases.DefineBaseValue),
        AbilityEffect.DefineProfile => Rule<AbilityEffect.DefineProfile>(AbilityModifierPhrases.DefineProfile),
        AbilityEffect.GrantTraitCharacters => Rule<AbilityEffect.GrantTraitCharacters>(AbilityModifierPhrases.GrantTraitCharacters),
        AbilityEffect.GrantControlledCharacters => Rule<AbilityEffect.GrantControlledCharacters>(AbilityModifierPhrases.GrantControlledCharacters),
        AbilityEffect.DealEncounterCards => Rule<AbilityEffect.DealEncounterCards>(AbilityCardPhrases.DealEncounterCards),
        AbilityEffect.EngageTopAsMinion => Rule<AbilityEffect.EngageTopAsMinion>(AbilityCardPhrases.EngageTopAsMinion),
        AbilityEffect.DiscardTop => Rule<AbilityEffect.DiscardTop>(AbilityCardPhrases.DiscardTop),
        AbilityEffect.DiscardUntil => Rule<AbilityEffect.DiscardUntil>(AbilityCardPhrases.DiscardUntil),
        AbilityEffect.MoveCard => Rule<AbilityEffect.MoveCard>(AbilityCardPhrases.MoveCard),
        AbilityEffect.Search => Rule<AbilityEffect.Search>(AbilityFramePhrases.Search),
        AbilityEffect.RecruitDiscarded => Rule<AbilityEffect.RecruitDiscarded>(AbilityCardPhrases.RecruitDiscarded),
        AbilityEffect.PutIntoPlay => Rule<AbilityEffect.PutIntoPlay>(AbilityCardPhrases.PutIntoPlay),
        AbilityEffect.ChooseTopForHand => Rule<AbilityEffect.ChooseTopForHand>(AbilityCardPhrases.ChooseTopForHand),
        AbilityEffect.InspectEncounterTop => Rule<AbilityEffect.InspectEncounterTop>(AbilityCardPhrases.InspectEncounterTop),
        AbilityEffect.InspectDiscardOrderEncounterTop => Rule<AbilityEffect.InspectDiscardOrderEncounterTop>(AbilityCardPhrases.InspectDiscardOrderEncounterTop),
        AbilityEffect.ChooseDiscardToShuffle => Rule<AbilityEffect.ChooseDiscardToShuffle>(AbilityCardPhrases.ChooseDiscardToShuffle),
        AbilityEffect.DiscardResourceIcons => Rule<AbilityEffect.DiscardResourceIcons>(AbilityCardPhrases.DiscardResourceIcons),
        AbilityEffect.DiscardHandCards => Rule<AbilityEffect.DiscardHandCards>(AbilityCardPhrases.DiscardHandCards),
        AbilityEffect.DiscardHandWithResource => Rule<AbilityEffect.DiscardHandWithResource>(AbilityCardPhrases.DiscardHandWithResource),
        AbilityEffect.DiscardHandOfKind => Rule<AbilityEffect.DiscardHandOfKind>(AbilityCardPhrases.DiscardHandOfKind),
        AbilityEffect.RecoverDiscardedByResource => Rule<AbilityEffect.RecoverDiscardedByResource>(AbilityCardPhrases.RecoverDiscardedByResource),
        AbilityEffect.Spend => Rule<AbilityEffect.Spend>(AbilityFramePhrases.Spend),
        AbilityEffect.CardAction => Rule<AbilityEffect.CardAction>(AbilityCardPhrases.CardAction),
        AbilityEffect.Fixed => Rule<AbilityEffect.Fixed>(AbilityInstructionPhrases.Fixed),
        _ => throw new RulesNotImplementedException(
            $"effect record '{node.GetType().Name}' has no phrase"),
    };

    // An arm is chosen by the record's type alone, so the rule casts.
    private static PhraseRule Rule<TRecord>(Func<TRecord, string> phrase) where TRecord : AbilityEffect =>
        node => phrase((TRecord)node);
}
