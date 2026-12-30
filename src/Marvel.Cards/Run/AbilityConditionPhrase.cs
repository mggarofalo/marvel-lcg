using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>How an effect's phrase states a condition, as the clause after "if".</summary>
/// <remarks>
/// A condition is stated, never evaluated: the phrase says what must hold, so
/// it reads the same whatever the board. The wording is ours.
/// </remarks>
internal static class AbilityConditionPhrase
{
    internal static string Of(AbilityCondition condition) => condition switch
    {
        AbilityCondition.All all => string.Join(" and ", all.Operands.Select(Of)),
        AbilityCondition.Any any => string.Join(" or ", any.Operands.Select(Of)),
        AbilityCondition.Negated negated => $"it is not the case that {Of(negated.Operand)}",
        AbilityCondition.Flag flag => Fact(flag.Kind),
        _ when AbilityPaidResourceQuery.Type(condition) is { } paid => $"{Article(AbilityValuePhrase.Resource(paid))} resource was spent",
        AbilityCondition.CausedThreat caused => $"the threat was placed by {Cause(caused.Cause)}",
        AbilityCondition.Exists exists => $"there is {AbilitySelectionPhrase.Candidate(exists.Cards)}",
        AbilityCondition.CanThwart thwart => $"you can thwart {AbilitySelectionPhrase.Candidate(thwart.Schemes)}",
        AbilityCondition.LegalPractice practice => $"{AbilitySelectionPhrase.Of(practice.Schemes)} can be thwarted",
        AbilityCondition.AutomaticThwart thwart => $"{AbilitySelectionPhrase.Of(thwart.Scheme)} is thwarted automatically",
        AbilityCondition.MarkedThisRound mark => $"{mark.Mark} has happened this round",
        AbilityCondition.NamedInPlay named => $"a card named {named.Name} is in play",
        AbilityCondition.AtLeast least =>
            $"{AbilityValuePhrase.Amount(least.Value)} is at least {AbilityValuePhrase.Amount(least.Count)}",
        AbilityCondition.InForm form =>
            $"{AbilityValuePhrase.Player(form.Player)} {(form.Player == AbilityPlayer.You ? "are" : "is")} in {AbilityFormNames.Phrase(form.Form)}",
        AbilityCondition.ActivationIs activation => $"the enemy is {(activation.Attack ? "attacking" : "scheming")}",
        AbilityCondition.CardText text => $"{AbilitySelectionPhrase.Of(text.Card)} has the {Text(text.Property)} {text.Text}",
        AbilityCondition.IsKind kind => $"{AbilitySelectionPhrase.Of(kind.Card)} is {Article(AbilitySelectionPhrase.Kind(kind.Kind))}",
        AbilityCondition.IsInPlay card => $"{AbilitySelectionPhrase.Of(card.Card)} is in play",
        AbilityCondition.WasDefeatedByDamage card => $"{AbilitySelectionPhrase.Of(card.Card)} was defeated by damage",
        AbilityCondition.WasDefeated card => $"{AbilitySelectionPhrase.Of(card.Card)} was defeated",
        AbilityCondition.DefendedBy card => $"{AbilitySelectionPhrase.Of(card.Card)} defended",
        AbilityCondition.IsYourIdentity card => $"{AbilitySelectionPhrase.Of(card.Card)} is your identity",
        AbilityCondition.IsEnemyAttacker card => $"{AbilitySelectionPhrase.Of(card.Card)} is the attacking enemy",
        _ => throw new InvalidOperationException($"condition '{condition.GetType().Name}' has no phrase"),
    };

    internal static string Article(string noun) => ("aeiou".Contains(char.ToLowerInvariant(noun[0])) ? "an " : "a ") + noun;

    private static string Fact(AbilityConditionFact fact) => fact switch
    {
        AbilityConditionFact.FinalStep => "this is the last Special",
        AbilityConditionFact.InAttackChain => "this happens during an enemy attack",
        AbilityConditionFact.CanMakeTheCall => "an ally can be played from a discard pile",
        AbilityConditionFact.AttackDamaged => "the attack damaged its target",
        AbilityConditionFact.AttackDamagedYou => "the attack damaged your identity",
        AbilityConditionFact.InExpertMode => "the game is in expert mode",
        AbilityConditionFact.DefeatedByYou => "you defeated it",
        AbilityConditionFact.HeroDefended => "your identity defended the attack",
        AbilityConditionFact.HeroBasicDefended => "your identity made a basic defense against the attack",
        AbilityConditionFact.UndefendedAttack => "the attack is undefended",
        AbilityConditionFact.DefeatedByConsequentialDamage => "it was defeated by consequential damage",
        AbilityConditionFact.DamageFromAttack => "the damage is from an attack",
        AbilityConditionFact.RevealedFromEncounterDeck => "it was revealed from the encounter deck",
        AbilityConditionFact.IsFirstPlayer => "you are the first player",
        _ => throw new InvalidOperationException($"fact '{fact}' has no phrase"),
    };

    private static string Cause(ThreatCause cause) => cause switch
    {
        ThreatCause.VillainPhase => "the villain phase",
        ThreatCause.EnemyScheme => "an enemy scheme",
        ThreatCause.Incite => "incite",
        ThreatCause.CardAbility => "a card ability",
        _ => throw new InvalidOperationException($"threat cause '{cause}' has no phrase"),
    };

    private static string Text(AbilityCardTextProperty property) => property switch
    {
        AbilityCardTextProperty.Status => "status",
        AbilityCardTextProperty.Trait => "trait",
        AbilityCardTextProperty.Set => "encounter set",
        AbilityCardTextProperty.Title => "title",
        AbilityCardTextProperty.Class => "classification",
        _ => throw new InvalidOperationException($"text property '{property}' has no phrase"),
    };
}
