using Marvel.Cards.Dsl;
using Marvel.Rules.Play;

namespace Marvel.Cards.Run;

/// <summary>Rejects unsupported completion semantics before a predecessor changes state.</summary>
internal static class AbilityCompletionSupport
{
    internal static void Validate(AbilityEffect effect, string source)
    {
        if (effect is AbilityEffect.ActivateEnemies { Dynamic: false }) return;
        if (effect.OperationName() is "seq" or "and" or "if" or "then" or "otherwise"
            or "forEach" or "choose" or "chooseCard")
        {
            foreach (var child in AbilityEffectStructure.AllEffectChildren(effect)) Validate(child, source);
            return;
        }
        // Which arm a putIntoPlay takes is known only once its card is found: the ally arm
        // reports its own outcome, and AbilityEffectResolution raises for every other type.
        if (effect is AbilityEffect.PutIntoPlay) return;
        if (AbilityTakenCards.Takes(effect) || AbilityCompletion.Searches(effect))
            throw new RulesNotImplementedException(
                $"'{source}' has no completed-result semantics for '{effect.OperationName()}' of a deck top, random cards or cards outside play");
        if (effect.OperationName() is "resolveInvocation" or "cancelOccurrence" or "replaceReady" or "cancelBoostAbility" or "cancelBoostIcons"
            or "increaseBoostCount" or "decreaseBoostCount" or "countDiscardedInstead" or "draw" or "heal" or "setHitPoints" or "removeThreat" or "dealDamage" or "placeThreat"
            or "moveCard" or "moveThreat" or "exhaust" or "ready" or "moveActiveCounter" or "discard" or "changeForm" or "flip" or "declareDefender" or "giveStatus" or "replaceStatus" or "removeStatuses"
            or "placeCounters" or "removeCounters" or "moveCounters") return;
        throw new RulesNotImplementedException(
            $"'{source}' has no completed-result semantics for '{effect.OperationName()}'");
    }
}
