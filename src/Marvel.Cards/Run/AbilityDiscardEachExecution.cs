using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using static Marvel.Cards.Run.AbilityCardStateExecution;

namespace Marvel.Cards.Run;

/// <summary>Discards every selected card in play.</summary>
internal static class AbilityDiscardEachExecution
{
    // rr:discard.3: "If multiple cards are discarded ... from play by a singular effect,
    // place those cards in the appropriate discard pile in any order." Engine choice:
    // the selection's order. Equivalent mutants: every selection that reaches here names
    // attachments in play that may leave it, so the in-play and removal guards, which
    // match the plural discard's admission, exclude nothing today.
    internal static bool Run(AbilityCardSelection selection, AbilityCardStateContext context)
    {
        foreach (var target in Every(selection, context).ToArray())
        {
            // rr:identity.3: "Identity cards cannot be discarded from play", nor can a main
            // scheme; such a card stays and is in no receipt.
            if (!DeckTypes.IsInPlay(target.Area.Type) || !Rules.Play.Discard.CanDiscardFromPlay(context.World, target)
                || !CanRemove(selection, target, context)) continue;
            Rules.Play.Discard.CardFromEffect(context.World, context.World.Facts, context.Source, target,
                context.Trigger, context.Events);
            context.Result.Discarded.Add(target);
        }
        return true;
    }
}
