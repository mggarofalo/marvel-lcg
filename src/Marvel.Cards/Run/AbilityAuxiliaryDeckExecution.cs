using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;

namespace Marvel.Cards.Run;

internal static class AbilityAuxiliaryDeckExecution
{
    internal static AbilityDeckAndRevealResult Run(AbilityEffect.InitializeAuxiliaryDeck initialize, AbilityDeckAndRevealContext context)
    {
        var evaluation = new AbilitySelectorEvaluation(context.Expressions.Bindings);
        var selected = evaluation.Result(evaluation.Every(initialize.Cards));
        foreach (var observation in selected.Information) context.World.RecordInformation(observation);
        AuxiliaryDeck.Initialize(context.World, initialize.Deck, selected.Value, context.Trigger, context.Events);
        return new(true, true, null, ImmutableDictionary<string, long>.Empty);
    }
}
