using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>The question and commitment words of a card choice, derived from checked ability instructions.</summary>
internal static class AbilityEffectDescription
{
    internal static string? Question(
        World world, string sourceFace, AbilityEffect.ChooseCard choice)
    {
        string? selection = Selection(choice);
        return selection is null
            ? null
            : $"{world.Facts.Title(sourceFace)}: {selection}";
    }

    private static string? Selection(AbilityEffect.ChooseCard choice) =>
        AbilitySearchDescription.Selection(choice) ?? AbilityPlayerChoiceDescription.Selection(choice) ?? (Action(choice.Effect) is { } action
            ? $"choose {Article(Noun(choice.From))} to {action}"
            : null);

    internal static string? Choice(AbilityEffect effect, string title) =>
        AbilitySearchDescription.Commitment(effect, title)
        ?? (Moved(effect) is { } move ? AbilityMoveDescription.Instruction(move, title) : null)
        ?? (Action(effect) is { } action ? $"{Imperative(action)} {title}" : null);

    private static string? Action(AbilityEffect effect) => effect switch
    {
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Discard } => "discard",
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Exhaust } => "exhaust",
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.Ready } => "ready",
        AbilityEffect.CardAction { Instruction: AbilityCardInstruction.MoveActiveCounter } => "move the active counter to",
        AbilityEffect.MoveCard { Cards: AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen } } move =>
            AbilityMoveDescription.Purpose(move),
        AbilityEffect.Fixed { Instruction: AbilityFixedInstruction.CancelWhenRevealed } =>
            "cancel the revealed treachery's When Revealed effects",
        AbilityEffect.GiveStatus status => StatusAction(status.Status),
        AbilityEffect.ReplaceStatus status => $"Replace with {status.Status}",
        AbilityEffect.RemoveStatuses => "Remove status cards",
        AbilityCounterEffect.MoveCounters move =>
            $"move {move.Count} {move.Counter} counter{(move.Count == 1 ? "" : "s")} to",
        AbilityEffect.AttackDamage => "attack",
        AbilityEffect.Damage { Maximum: not null } => "choose damage recipients after selecting",
        AbilityEffect.Damage => "deal damage to",
        AbilityEffect.RemoveThreat => "remove threat from",
        AbilityEffect.MoveThreat { From: AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen },
            To: AbilityCardSelection.Bound { Binding: AbilityCardBinding.This },
            Amount: AbilityNumber.Constant amount, All: false } =>
            $"move {amount.Value} threat onto this card from",
        AbilityEffect.Power power => Action(power.Effect),
        AbilityEffect.Sequence sequence when sequence.Effects.Length == 1 =>
            Action(sequence.Effects[0]),
        _ => null,
    };

    // Only a move of the chosen card itself is named by that card.
    private static AbilityEffect.MoveCard? Moved(AbilityEffect effect) => effect switch
    {
        AbilityEffect.MoveCard { Cards: AbilityCardSelection.Bound { Binding: AbilityCardBinding.Chosen } } move => move,
        AbilityEffect.Sequence { Effects.Length: 1 } sequence => Moved(sequence.Effects[0]),
        _ => null,
    };

    private static string StatusAction(string status) => status switch
    {
        "stunned" => "stun",
        "confused" => "confuse",
        "tough" => "give tough to",
        _ => $"give {status} to",
    };

    private static string Noun(AbilityCardSelection selection) => selection switch
    {
        AbilityCardSelection.Query { Kind: AbilityCardQuery.InvocationTop } => "public Invocation top",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.OtherVillainSideSchemes } => "each other villain's side scheme",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.ActiveVillainSideScheme } => "active villain's side scheme",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.VillainInThisGameArea } => "villain in this game area",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.ObligationsInThisGameArea } => "obligation in this game area",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.MinionsInThisGameArea } => "minion in this game area",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.UncountedDiscarded } => "card discarded this way, not yet resolved",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.VillainOfAttachedScheme } => "villain corresponding to the attached scheme",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.VillainsWithLeastSchemeThreat } =>
            "villain whose side scheme has the least threat",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.VillainsWithMostSchemeThreat } =>
            "villain whose side scheme has the most threat",
        AbilityCardSelection.Filtered select => AbilityCardFilterPhrases.Singular(select.Filter),
        AbilityCardSelection.StatusCardsOn statuses => $"status card on {Noun(new AbilityCardSelection.Bound(statuses.Host))}",
        AbilityCardSelection.Discardable discardable => Noun(discardable.Cards),
        AbilityCardSelection.WithTrait trait => $"{(trait.Exclude ? "non-" : "")}{trait.Trait} {Noun(trait.Cards)}",
        AbilityCardSelection.WithStatus status => $"{status.Status} {Noun(status.Cards)}",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.CharactersYouControlExceptCost } =>
            "character you control other than the character exhausted for this cost",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.OtherEnvironments } => "other environment",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.Enemies
            or AbilityCardQuery.AttackableEnemies
            or AbilityCardQuery.AttackableMinions
            or AbilityCardQuery.VillainAndMinionsEngagedWithYou or AbilityCardQuery.MinionsEngagedWithYou
            or AbilityCardQuery.EnemiesEngagedWithChosenPlayer } => "enemy",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.Schemes
            or AbilityCardQuery.ThwartableSchemes
            or AbilityCardQuery.SideSchemes } => "scheme",
        AbilityCardSelection.Query { Kind: AbilityCardQuery.Characters
            or AbilityCardQuery.CharactersYouControl
            or AbilityCardQuery.HeroesAndAllies } => "character",
        _ => "card",
    };

    private static string Article(string noun) =>
        noun.Length > 0 && "aeiou".Contains(char.ToLowerInvariant(noun[0]))
            ? $"an {noun}"
            : $"a {noun}";

    private static string Imperative(string action) =>
        char.ToUpperInvariant(action[0]) + action[1..];
}
