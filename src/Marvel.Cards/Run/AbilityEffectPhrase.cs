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
/// The phrase is the floor of a description. The shape-specific describers
/// that <see cref="AbilityAffordanceDescription"/> asks first word the
/// shipped cards precisely, some from the board, and a macro's caption names
/// what it wrote; a phrase is used only where none of them answers.
/// </para>
/// </remarks>
internal static class AbilityEffectPhrase
{
    /// <summary>The words for one record: a clause, lower-case and without a full stop, or null when it has none.</summary>
    internal delegate string? PhraseRule(AbilityEffect node);

    /// <summary>The effect's phrase as a sentence, or null when it has none.</summary>
    internal static string? Sentence(AbilityEffect effect) =>
        For(effect)(effect) is { Length: > 0 } clause ? char.ToUpperInvariant(clause[0]) + clause[1..] + "." : null;

    /// <summary>The rule of this effect's record.</summary>
    /// <remarks>
    /// The one switch over effect records for wording. Its only fallback
    /// raises, and <c>AbilityEffectPhraseTests</c> holds every record to an
    /// arm of its own.
    /// </remarks>
    internal static PhraseRule For(AbilityEffect node) => node switch
    {
        AbilityEffect.Sequence => Unphrased,
        AbilityEffect.Simultaneous => Unphrased,
        AbilityEffect.Conditional => Unphrased,
        AbilityEffect.Dependent => Unphrased,
        AbilityEffect.EachPlayer => Unphrased,
        AbilityEffect.ForEach => Unphrased,
        AbilityEffect.EachTime => Unphrased,
        AbilityEffect.Choose => Unphrased,
        AbilityEffect.ChooseCard => Unphrased,
        AbilityEffect.AfterActivation => Unphrased,
        AbilityEffect.DelayedDiscard => Unphrased,
        AbilityEffect.DelayedStun => Unphrased,
        AbilityEffect.Power => Unphrased,
        AbilityEffect.ThwartGroup => Unphrased,
        AbilityEffect.ActivateEnemies => Unphrased,
        AbilityEffect.Heal => Unphrased,
        AbilityEffect.SetHitPoints => Unphrased,
        AbilityEffect.Damage => Unphrased,
        AbilityEffect.AttackDamage => Unphrased,
        AbilityEffect.IndirectDamage => Unphrased,
        AbilityEffect.MoveDamage => Unphrased,
        AbilityEffect.PlaceThreat => Unphrased,
        AbilityEffect.RemoveThreat => Unphrased,
        AbilityEffect.MoveThreat => Unphrased,
        AbilityEffect.PreventThreat => Unphrased,
        AbilityEffect.PreventDamage => Unphrased,
        AbilityEffect.PreventDamageFrom => Unphrased,
        AbilityEffect.PreventDamageWhile => Unphrased,
        AbilityCounterEffect.PlaceCounters => Unphrased,
        AbilityCounterEffect.RemoveCounters => Unphrased,
        AbilityCounterEffect.MoveCounters => Unphrased,
        AbilityEnemyDamageEffect.HealOnEnemyDamage => Unphrased,
        AbilityEnemyDamageEffect.IncreaseExcessDamage => Unphrased,
        AbilityEffect.DealEncounterCard => Unphrased,
        AbilityGameAreaEffect.CreateGameArea => Unphrased,
        AbilityEffect.ResolveInvocation => Unphrased,
        AbilityEffect.DiscardInvocation => Unphrased,
        AbilityEffect.ReturnInvocation => Unphrased,
        AbilityEffect.AttackAnotherEnemy => Unphrased,
        AbilityEffect.BoostBasicUse => Unphrased,
        AbilityEffect.ModifyPlayedEvent => Unphrased,
        AbilityEffect.ChangeForm => Unphrased,
        AbilityEffect.ReplaceStatus => Unphrased,
        AbilityEffect.RemoveStatuses => Unphrased,
        AbilityEffect.GiveStatus => Unphrased,
        AbilityEffect.Draw => Unphrased,
        AbilityEffect.DrawToHandSize => Unphrased,
        AbilityEffect.GainSurge => Unphrased,
        AbilityCardPlayEffect.PlayFromHand => Unphrased,
        AbilityRoundEffect.MarkThisRound => Unphrased,
        AbilityEffect.Generate => Unphrased,
        AbilityEffect.DoubleResourceFor => Unphrased,
        AbilityPricingEffect.ReduceSelfCostPerControlledTrait => Unphrased,
        AbilityPricingEffect.ReduceSelfCostPerEngagedMinion => Unphrased,
        AbilityPricingEffect.ReduceUpgradeCostOnThis => Unphrased,
        AbilityPricingEffect.ReduceFirstAllyCost => Unphrased,
        AbilityPricingEffect.IncreaseNextEventCost => Unphrased,
        AbilityPricingEffect.ReduceNextCardCost => Unphrased,
        AbilityEffect.AllowPlayBeneath => Unphrased,
        AbilityEffect.AllowPlayFromDiscard => Unphrased,
        AbilityEffect.AttachCards => Unphrased,
        AbilityEffect.ReleaseBeneath => Unphrased,
        AbilityEffect.StoreBeneath => Unphrased,
        AbilityEffect.ChooseStatusRecipients => Unphrased,
        AbilityRecipientEffect.ChooseHealRecipients => Unphrased,
        AbilityEffect.ChooseCardsToHand => Unphrased,
        AbilityEffect.ExhaustAnyNumber => Unphrased,
        AbilityEffect.InitializeAuxiliaryDeck => Unphrased,
        AbilityEffect.Shuffle => Unphrased,
        AbilityEffect.GrantTrait => Unphrased,
        AbilityEffect.GrantField => Unphrased,
        AbilityEffect.DefineBaseValue => Unphrased,
        AbilityEffect.DefineProfile => Unphrased,
        AbilityEffect.GrantTraitCharacters => Unphrased,
        AbilityEffect.GrantControlledCharacters => Unphrased,
        AbilityEffect.DealEncounterCards => Unphrased,
        AbilityEffect.EngageTopAsMinion => Unphrased,
        AbilityEffect.DiscardTop => Unphrased,
        AbilityEffect.DiscardUntil => Unphrased,
        AbilityEffect.MoveCard => Unphrased,
        AbilityEffect.Search => Unphrased,
        AbilityEffect.RecruitDiscarded => Unphrased,
        AbilityEffect.PutIntoPlay => Unphrased,
        AbilityEffect.ChooseTopForHand => Unphrased,
        AbilityEffect.InspectEncounterTop => Unphrased,
        AbilityEffect.InspectDiscardOrderEncounterTop => Unphrased,
        AbilityEffect.ChooseDiscardToShuffle => Unphrased,
        AbilityEffect.DiscardResourceIcons => Unphrased,
        AbilityEffect.DiscardHandCards => Unphrased,
        AbilityEffect.DiscardHandWithResource => Unphrased,
        AbilityEffect.DiscardHandOfKind => Unphrased,
        AbilityEffect.RecoverDiscardedByResource => Unphrased,
        AbilityEffect.PayOrEffect => Unphrased,
        AbilityEffect.CardAction => Unphrased,
        AbilityEffect.Fixed => Unphrased,
        _ => throw new RulesNotImplementedException(
            $"effect record '{node.GetType().Name}' has no phrase"),
    };

    /// <summary>The record has no phrase of its own yet.</summary>
    private static string? Unphrased(AbilityEffect node) => null;
}
