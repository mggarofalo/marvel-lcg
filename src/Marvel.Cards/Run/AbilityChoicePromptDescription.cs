using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using static Marvel.Cards.Run.AbilityStructuralQueries;

namespace Marvel.Cards.Run;

/// <summary>Visibility-safe meaning and candidates for an admitted generic choice.</summary>
internal static class AbilityChoicePromptDescription
{
    internal static AbilityStructuralPrompt DescribeChoice(
        AbilityStructuralContext context, AbilityEffect choice,
        AbilityContinuationFacts continuation)
    {
        if (choice is AbilityEffect.Search search) return AbilitySearchChoice.Describe(context, search);
        bool cards = choice is AbilityEffect.ChooseCard;
        IEnumerable<Affordance> affordances = choice switch
        {
            AbilityEffect.ChooseCard selecting => CardChoices(context, selecting, continuation),
            AbilityEffect.Choose options => OptionChoices(context, options, continuation),
            _ => throw new InvalidOperationException($"'{context.SourceFace}' does not contain a generic choice"),
        };
        var offered = affordances.ToList();
        if (offered.Count == 0)
        {
            throw new RulesNotImplementedException(
                $"'{context.SourceFace}' requires a choice and has no legal option");
        }
        var prompt = new Prompt(
            context.FirstPlayerChooses(choice)
                ? context.Expressions.World.FirstPlayer : context.PromptOwner,
            cards ? Question.Element : Question.Option,
            TimingPriority.Untimed, Steps.CardRevealed,
            $"{context.SourceFace}: choose {(cards ? "a card" : "an option")}",
            Cancellable: false, offered) {
            ContextCardIds = [context.Expressions.Source.ObjectId],
            DisplayQuestion = choice is AbilityEffect.ChooseCard cardChoice ? AbilityDamageTransferDescription.Question(context, cardChoice) ?? AbilityEffectDescription.Question(
                context.Expressions.World, context.SourceFace, cardChoice)
                : $"{context.Expressions.World.Facts.Title(context.SourceFace)}: choose an option",
            Description = DescribePrompt(context, choice),
            Effect = choice is AbilityEffect.ChooseCard chosen ? AbilityEffectFacts.Printed(chosen.Effect) : null,
            PublicKind = PublicDecisionKind.Choice,
        };
        return new AbilityStructuralPrompt(prompt, AbilityAdmissionResult.Admitted);
    }

    private static string? DescribePrompt(AbilityStructuralContext context, AbilityEffect choice)
    {
        string? summary = choice is AbilityEffect.ChooseCard card
            ? AbilityDamageTransferDescription.Summary(context, card)
                ?? AbilitySourceThreatDescription.Summary(context, card) ?? AbilityEffectPhrase.Sentence(card)
            : null;
        if (TieBreak(choice) is { } tie) summary = summary is null ? tie : $"{tie} {summary}";
        return context.Expressions.FinalStep ? $"Final step. {summary}".TrimEnd() : summary;
    }

    // rr:first-player.1: the first player decides when an effect leaves the choice
    // between several equally ranked cards to no other player.
    private static string? TieBreak(AbilityEffect choice) =>
        choice is AbilityEffect.ChooseCard { FirstPlayerChooses: true, From: AbilityCardSelection.Ranked ranked }
            ? $"As first player, break the tie for the {(ranked.Maximum ? "highest" : "lowest")} {RankNoun(ranked.By)}."
            : null;

    private static string RankNoun(AbilityCardRank rank) => rank switch
    {
        AbilityCardRank.Cost => "cost",
        AbilityCardRank.Attack => "ATK",
        AbilityCardRank.PrintedHealth => "printed hit points",
        AbilityCardRank.RemainingHealth => "remaining hit points",
        AbilityCardRank.Threat => "threat",
        _ => throw new RulesNotImplementedException($"a tie-break prompt has no noun for {rank}"),
    };

    private static IEnumerable<Affordance> CardChoices(AbilityStructuralContext context,
        AbilityEffect.ChooseCard chooseCard, AbilityContinuationFacts continuation)
    {
        return LegalCards(context, chooseCard, continuation)
                .Select(card => new Affordance(
                    card.ObjectId, AbilityStructuralExecution.ChooseVerb, card.ObjectId, card.Owner,
                    EffectiveCards.FaceId(card),
                    Description: DescribeCardChoice(context, chooseCard, card))
                {
                    SelectionSourceId = context.Expressions.Source.ObjectId,
                    DisplayLabel = AbilityPlayerChoiceDescription.Commitment(context, chooseCard, card)
                        ?? EffectiveCards.Title(card, context.Expressions.World.Facts),
                    CommitLabel = AbilityDamageTransferDescription.Commitment(context, chooseCard, card)
                        ?? AbilityPlayerChoiceDescription.Commitment(context, chooseCard, card)
                        ?? AbilityPublicInstructionDescription.From(context, chooseCard.Effect,
                            EffectiveCards.Title(card, context.Expressions.World.Facts))
                        ?? AbilityEffectDescription.Choice(chooseCard.Effect,
                        EffectiveCards.Title(card, context.Expressions.World.Facts)),
                });
    }

    private static IEnumerable<Affordance> OptionChoices(AbilityStructuralContext context,
        AbilityEffect.Choose options, AbilityContinuationFacts continuation)
    {
            bool requiresChange = options.Options.Any(IsExplicitDecline);
            var legal = options.Options
                .Select((option, index) => (Option: option, Index: index))
                .Where(candidate => OptionIsLegal(
                    context, candidate.Option, continuation, requiresChange)).ToList();
            // No legal option: an encounter card's spend is offered at the part of its price that can be paid.
            if (legal.Count == 0)
                legal = [.. AbilitySpendOption.Fallback(context, options).Select(part => (Option: (AbilityEffect)part.Price, Index: part.Option))];
            return legal
                .Select(candidate => (candidate.Option, candidate.Index,
                    Meaning: AbilityOptionDescription.From(context, candidate.Option, options)))
                .Select(candidate => new Affordance(
                    candidate.Index, AbilityStructuralExecution.ChooseVerb,
                    context.Expressions.Source.ObjectId, World.Scenario,
                    candidate.Option.OperationName(),
                    Description: string.Join(" ", new[]
                        {
                            options.Descriptions.IsDefaultOrEmpty
                                ? null : options.Descriptions[candidate.Index],
                            candidate.Meaning.Description,
                        }.Where(value => !string.IsNullOrWhiteSpace(value)).Distinct()))
                {
                    DisplayLabel = candidate.Option is AbilityEffect.Spend ? AbilitySpendOption.Label : candidate.Meaning.Label,
                    CommitLabel = candidate.Option is AbilityEffect.Spend ? AbilitySpendOption.Label : candidate.Meaning.Label,
                    Costs = candidate.Option is AbilityEffect.Spend price ? [AbilitySpendOption.Cost(context, price)] : null,
                });
    }

    private static string DescribeCardChoice(
        AbilityStructuralContext context, AbilityEffect.ChooseCard choice, Card card)
    {
        string description = DescribeCard(context, choice, card);
        return context.Expressions.FinalStep ? $"Final step. {description}" : description;
    }

    private static string DescribeCard(
        AbilityStructuralContext context, AbilityEffect.ChooseCard choice, Card card)
    {
        var world = context.Expressions.World;
        string title = EffectiveCards.Title(card, world.Facts);
        if (AbilityDamageTransferDescription.Description(context, choice, card) is { } transfer)
            return $"{title} · {transfer}";
        if (AbilityPlayerChoiceDescription.Description(context, choice, card) is { } draw)
            return $"{title} · {draw}";
        if (EffectiveCards.Kind(card, world.Facts) is CardKind.Hero or CardKind.AlterEgo)
            return $"Select {world.Seats[card.Owner].Name} → {title}";

        if (AbilityChoiceDamageDescription.Description(context, choice, card) is { } damage)
            return damage;

        if (AbilityChoiceThreatDescription.Description(context, choice, card) is { } threat)
            return threat;
        return AbilityPublicInstructionDescription.From(context, choice.Effect, title)
            ?? AbilityEffectDescription.Choice(choice.Effect, title) ?? title;
    }

    internal static bool IsExplicitDecline(AbilityEffect option) =>
        option is AbilityEffect.Sequence { Effects.Length: 0 };


}
