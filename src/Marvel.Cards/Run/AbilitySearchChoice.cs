using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using static Marvel.Cards.Run.AbilityStructuralQueries;

namespace Marvel.Cards.Run;

/// <summary>Resolves a <c>search</c>: what it finds, the choice among several, and the card its <c>then</c> names.</summary>
/// <remarks>
/// <para>
/// rr:search: "When a player is instructed to search for a card, that player is permitted to look
/// at each of the cards in the searched area." The searched areas are read here and nowhere
/// earlier: admission knows only that one of them holds a card
/// (<see cref="AbilityCardFilterAreas.HoldsACard"/>), so what a deck holds never decides an offer.
/// </para>
/// <para>
/// The pending question holds the search's address in the program and no card. The prompt and the
/// answer each read the areas again, from a world the suspension left unchanged, so a replayed
/// answer meets the same candidates and one outside them is refused.
/// </para>
/// </remarks>
internal static class AbilitySearchChoice
{
    /// <summary>Begins the search: nothing found ends it, one card is taken, several are the player's choice.</summary>
    /// <remarks>
    /// rr:search: a search that finds one card "adds that card" without a choice; rr:search.1: "If
    /// a player finds multiple cards that satisfy the criteria of a search, the player chooses
    /// among those options." A search that finds nothing resolves no <c>then</c>
    /// (ruling:3bdad6b3608ce352 lets it begin without a card to find). The candidates are not
    /// narrowed by what <c>then</c> could do with them: <c>then</c> resolves as much as it can
    /// (ruling:99bd5c5d639281e8).
    /// </remarks>
    internal static AbilityStructuralTransition Start(AbilityStructuralContext context, AbilityEffect.Search search)
    {
        var found = AbilityTakenCardsExecution.Search(search, context.Expressions);
        return found.Count switch
        {
            0 => new Complete(context.Frames),
            1 => Take(search, found[0]),
            _ => AbilityStructuralFlowExecution.AskFor(context, search),
        };
    }

    /// <summary>Takes the answered card when the search still finds it.</summary>
    /// <remarks>
    /// Equivalent mutant: every answer is first held to the prompt <see cref="Describe"/> builds
    /// from this same read, so the refusal here is not reached; it stays so that no caller can
    /// take a card the search did not find.
    /// </remarks>
    internal static AbilityStructuralTransition Answer(
        AbilityStructuralContext context, AbilityEffect.Search search, Decision answer) =>
        AbilityTakenCardsExecution.Found(search, context.Expressions)
            .FirstOrDefault(card => card.ObjectId == answer.Affordance) is { } taken
            ? Take(search, taken)
            : new Unsupported($"'{context.SourceFace}' did not find card {answer.Affordance} to take");

    /// <summary>The question among the cards found, shown to the searching player alone.</summary>
    /// <remarks>
    /// rr:choose-game-element.1: the resolving player chooses; an encounter card that names no
    /// player asks the first player (rr:first-player.2). The candidates may be cards of a hidden
    /// deck, so the prompt says it exposes them.
    /// </remarks>
    internal static AbilityStructuralPrompt Describe(AbilityStructuralContext context, AbilityEffect.Search search)
    {
        var world = context.Expressions.World;
        var offered = AbilityTakenCardsExecution.Found(search, context.Expressions).Select(card =>
        {
            string title = EffectiveCards.Title(card, world.Facts);
            string commitment = AbilityPublicInstructionDescription.From(context, search.Then, title)
                ?? AbilityEffectDescription.Choice(search.Then, title) ?? title;
            return new Affordance(card.ObjectId, AbilityStructuralExecution.ChooseVerb, card.ObjectId, card.Owner,
                EffectiveCards.FaceId(card), Description: context.Expressions.FinalStep ? $"Final step. {commitment}" : commitment)
            {
                SelectionSourceId = context.Expressions.Source.ObjectId,
                DisplayLabel = title,
                CommitLabel = commitment,
            };
        }).ToList();
        if (offered.Count == 0)
            throw new RulesNotImplementedException($"'{context.SourceFace}' asks among the cards a search found and finds none");
        string? summary = AbilityEffectPhrase.Sentence(search);
        return new AbilityStructuralPrompt(new Prompt(
            context.PromptOwner, Question.Element, TimingPriority.Untimed, Steps.CardRevealed,
            $"{context.SourceFace}: choose a card", Cancellable: false, offered)
        {
            ContextCardIds = [context.Expressions.Source.ObjectId],
            DisplayQuestion = $"{world.Facts.Title(context.SourceFace)}: {AbilityFramePhrases.SearchQuestion(search)}",
            Description = context.Expressions.FinalStep ? $"Final step. {summary}".TrimEnd() : summary,
            Effect = AbilityEffectFacts.Printed(search.Then),
            ExposesConcealedCandidates = search.For.ReadsHiddenArea,
            PublicKind = PublicDecisionKind.CardSearch,
        }, AbilityAdmissionResult.Admitted);
    }

    // The found card is chosen while then resolves; the binding before the search is back after it.
    private static RunChoice Take(AbilityEffect.Search search, Card found) =>
        new(search.Then, new ChoiceFrame(null, found.ObjectId), found, BindsPlayerSelection: true, AbilityAdmissionResult.Admitted)
        { RestoreOuterBinding = true };
}
