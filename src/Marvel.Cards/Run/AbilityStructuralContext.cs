using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Rules.Prompts;
using Marvel.Rules.Play;

namespace Marvel.Cards.Run;

// One immutable read of a live resolution. The executor refreshes it after every
// command, so structural decisions never retain a stale view of the board.
internal sealed record AbilityStructuralContext(
    AbilityProgram Program,
    IResourceCardAbilities ResourceAbilities,
    IThreatCardAbilities ThreatAbilities,
    AbilityExpressionContext Expressions,
    AbilityReachabilityContext Reachability,
    string Trigger,
    string SourceFace,
    string AbilityFace,
    int Player,
    int Position,
    bool HasContinuation,
    AbilityType? Tier,
    string? Power,
    Card? AbilityActor,
    bool HasPendingDependency,
    ImmutableArray<AbilityStructuralFrame> Frames)
{
    internal bool IsMandatoryEncounter =>
        !AbilityCardQueries.IsPlayerCard(Expressions.World.Facts, Expressions.Source)
        && Tier is { } tier && AbilityTypes.IsMandatory(tier);

    // rr:first-player.2: "If an encounter card requires a card ability to be
    // resolved, a game function to be performed, or a choice to be made but does
    // not specify which player should act, the first player does so." A
    // resolution bound to no player is that unspecified case. The clause covers
    // encounter cards only; a player card always resolves for a player.
    internal bool BoundToNoPlayer => Player < 0 && (!AbilityCardQueries.IsPlayerCard(
        Expressions.World.Facts, Expressions.Source) ? true : throw new RulesNotImplementedException(
            $"'{SourceFace}' is a player card resolving for no player"));

    /// <summary>The seat that answers a prompt this resolution raises.</summary>
    internal int PromptOwner => BoundToNoPlayer ? Expressions.World.FirstPlayer : Player;

    internal bool FirstPlayerChooses(AbilityEffect choice) =>
        choice is AbilityEffect.ChooseCard { FirstPlayerChooses: true } || BoundToNoPlayer;

    /// <summary>Whether a card choice offers its legal cards without filtering by later text.</summary>
    internal bool ChoosesWithoutContinuation(AbilityEffect.ChooseCard choice) =>
        IsMandatoryEncounter || AbilityAdmission.IsDiscardReceiptChoice(choice.From);

    /// <summary>The occurrence the attack or thwart whose effect is resolving was initiated with, or null outside one.</summary>
    internal Occurrence? PowerOccurrence { get; init; }

    internal AbilityAdmissionContext Admission() => new(
        Program, ResourceAbilities, Expressions, Reachability, Power, HasContinuation) { PowerOccurrence = PowerOccurrence };
}
