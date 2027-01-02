using System.Collections.Immutable;
using static Marvel.Cards.Run.AbilityAdmission;
using static Marvel.Cards.Run.AbilityChoiceAnalysis;
using static Marvel.Cards.Run.AbilityPowerProjection;
using static Marvel.Cards.Run.AbilityPowerTrace;
using static Marvel.Cards.Run.AbilityInitiationPrimitives;
using static Marvel.Cards.Run.AbilityProjection;
using static Marvel.Cards.Run.AbilityRepeatedEffectAnalysis;
using static Marvel.Cards.Run.AbilityResolutionAdmission;
using static Marvel.Cards.Run.AbilityInitiation;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

internal static class AbilityInitiationPrimitives
{
    internal static T EffectOf<T>(AbilityEffect effect, AbilityAdmissionScope _) where T : AbilityEffect =>
        (T)effect;

    internal static AbilityEffect.Conditional ConditionalOf(
        AbilityEffect effect, AbilityAdmissionScope _) =>
        (AbilityEffect.Conditional)effect;

    internal static AbilityEffect.ForEach ForEachOf(
        AbilityEffect effect, AbilityAdmissionScope _) =>
        (AbilityEffect.ForEach)effect;

    internal static AbilityEffect.DiscardTop EachTimePreceding(
        AbilityEffect effect, AbilityAdmissionScope scope)
    {
        if (((AbilityEffect.EachTime)effect).Effect is not AbilityEffect.DiscardTop
            { From: AbilitySearchArea.EncounterDeck, Players: null } preceding)
        {
            throw new RulesNotImplementedException(
                $"'{scope.Source.FaceId}' uses each-time around an unsupported preceding effect");
        }
        return preceding;
    }

    internal static AbilityEffect.EachTime EachTimeOf(
        AbilityEffect effect, AbilityAdmissionScope _) =>
        (AbilityEffect.EachTime)effect;

    internal static AbilityEffect.ChangeForm FormChangeOf(
        AbilityEffect effect, AbilityAdmissionScope _) =>
        (AbilityEffect.ChangeForm)effect;

    internal static AbilityEffect.ActivateEnemies ActivationOf(
        AbilityEffect effect, AbilityAdmissionScope _) =>
        (AbilityEffect.ActivateEnemies)effect;

    internal static AbilityCardSelection DamageSelectionOf(
        AbilityEffect effect, AbilityAdmissionScope _) => effect switch
        {
            AbilityEffect.Damage damage => damage.Cards,
            AbilityEffect.AttackDamage damage => damage.Cards,
            AbilityEffect.IndirectDamage damage => damage.Among,
            _ => throw new InvalidOperationException("Expected a compiled damage instruction"),
        };

    internal static AbilityNumber DamageAmountOf(
        AbilityEffect effect, AbilityAdmissionScope _) => effect switch
        {
            AbilityEffect.Damage damage => damage.Amount,
            AbilityEffect.AttackDamage damage => damage.Amount,
            AbilityEffect.IndirectDamage damage => damage.Amount,
            _ => throw new InvalidOperationException("Expected a compiled damage instruction"),
        };

    internal static AbilityCardSelection GrantSelectionOf(
        AbilityEffect effect, AbilityAdmissionScope _) => effect switch
        {
            AbilityEffect.GrantField grant => grant.Cards,
            AbilityEffect.GrantTrait grant => grant.Cards,
            _ => throw new InvalidOperationException("Expected a compiled grant instruction"),
        };

    internal static AbilityCardSelection ThreatSelectionOf(
        AbilityEffect effect, AbilityAdmissionScope _) => effect switch
        {
            AbilityEffect.PlaceThreat threat => threat.Schemes,
            AbilityEffect.RemoveThreat threat => threat.Schemes,
            _ => throw new InvalidOperationException("Expected a compiled threat instruction"),
        };

    /// <summary>The selected cards threat can be placed on: schemes in play (<c>rr:threat</c>).</summary>
    internal static IReadOnlyList<Card> ThreatHolders(AbilityEffect effect, AbilityAdmissionScope scope) =>
        [.. Every(ThreatSelectionOf(effect, scope), scope).Where(Threat.HoldsThreat)];

    internal static AbilityExpressionEvaluation Expressions(AbilityAdmissionScope scope) =>
        scope.Context.Evaluator(
            areas => AbilityRuntimeQueries.SingularAreaQueryIsStable(areas, scope.Context));

    internal static long Amount(AbilityNumber number, AbilityAdmissionScope scope) =>
        Expressions(scope).Amount(number);

    internal static bool Test(AbilityCondition condition, AbilityAdmissionScope scope) =>
        Expressions(scope).Test(condition);

    internal static int Seat(AbilityPlayer player, AbilityAdmissionScope scope) =>
        Expressions(scope).Seat(player);

    internal static IReadOnlyList<Card> Every(
        AbilityCardSelection selection, AbilityAdmissionScope scope) =>
        scope.Context.Selectors().Every(selection);

    internal static Card? Find(
        AbilityCardSelection selection, AbilityAdmissionScope scope) =>
        scope.Context.Selectors(
            areas => AbilityRuntimeQueries.SingularAreaQueryIsStable(areas, scope.Context))
            .Find(selection);

    internal static bool CanRemoveByEffect(
        AbilityCardSelection selection, AbilityAdmissionScope scope, Card card) =>
        scope.Context.Selectors().CanRemove(selection, card);

    internal static int Resolver(AbilityAdmissionScope scope) =>
        AbilityCardQueries.Resolver(scope.Context.Query);

    internal static bool IsPlayerCard(AbilityAdmissionScope scope) =>
        AbilityCardQueries.IsPlayerCard(scope.World.Facts, scope.Source);

    /// <summary>The selected cards damage can affect.</summary>
    /// <remarks>
    /// rr:damage: "Damage reduces a character's hit points", and rr:hit-points gives
    /// hit points to each character; rr:target.3 then leaves an in-play card that is
    /// no character, such as a scheme, no valid target for damage.
    /// </remarks>
    internal static IReadOnlyList<Card> DamageTargets(
        AbilityCardSelection selection, AbilityAdmissionScope scope) =>
        [.. Every(selection, scope).Where(card => HasHitPoints(card, scope)
            && AbilityProgramQueries.CanTakeDamage(scope.World, scope.Context.Program, card, scope.Source))];

    private static bool HasHitPoints(Card card, AbilityAdmissionScope scope) =>
        !DeckTypes.IsInPlay(card.Area.Type) || EffectiveCards.HasProfile(card)
        || CardKinds.IsCharacter(EffectiveCards.Kind(card, scope.World.Facts));

    internal static List<Card> Assignable(
        AbilityCardSelection selection, AbilityAdmissionScope scope) =>
        [.. DamageTargets(selection, scope).Where(card =>
            DamagePlacement.Health(scope.World, scope.World.Facts, card) - card.Damage > 0)];

    internal static bool MayChangeAnyArea(
        AbilityEffect effect, IReadOnlySet<DeckType> areas, AbilityAdmissionScope scope) =>
        AbilityRuntimeQueries.MayChangeAnyArea(effect, areas, scope.Context);

    internal static ulong PlayerSeat(int player) => 1UL << player;
    internal static bool SeatMayChange(ulong seats, int player) =>
        (seats & PlayerSeat(player)) != 0;

    internal static bool BindingCanChange(AbilityEffect? effect) =>
        AbilityBindingAnalysis.BindingCanChange(effect);

    internal static bool BindingCanChange(AbilityPlayerSelection players) =>
        AbilityBindingAnalysis.BindingCanChange(players);

    internal static bool BindingCanChange(AbilityCondition condition) =>
        AbilityBindingAnalysis.BindingCanChange(condition);

    internal static bool BindingCanChange(AbilityNumber number) =>
        AbilityBindingAnalysis.BindingCanChange(number);

    internal static bool BindingCanChange(AbilityCardSelection selection) =>
        AbilityBindingAnalysis.BindingCanChange(selection);

    internal static bool AmountMayChange(AbilityNumber number, AbilityAdmissionScope cast) =>
        AbilityBindingAnalysis.AmountMayChange(number, cast.Reachability);

    internal static bool ContainsPowerAmount(AbilityNumber number) =>
        AbilityBindingAnalysis.ContainsPowerAmount(number);

    internal static bool ContainsPowerAmount(AbilityCondition condition) =>
        AbilityBindingAnalysis.ContainsPowerAmount(condition);

    internal static int ReplaceableDefenseDefender(AbilityAdmissionScope scope) =>
        checked((int)scope.Context.Expressions.Results.GetValueOrDefault(
            "defenseAbilityDefender", -1));

    internal static int ControllerOf(World world, Card card) =>
        AbilityCardQueries.ControllerOf(world, card);

    internal static IEnumerable<int> Seats(
        AbilityPlayerSelection players, AbilityAdmissionScope scope) => players switch
        {
            AbilityPlayerSelection.OnePlayer one => [Seat(one.Player, scope)],
            AbilityPlayerSelection.AllPlayers => EachPlayerEffects.Players(scope.World, scope.Source),
            _ => throw new InvalidOperationException("Unknown compiled player selection"),
        };

    internal static bool AlreadyInForm(
        AbilityEffect.ChangeForm change, AbilityAdmissionScope scope) =>
        AbilityAdmissionFacts.FormDestination(
            scope.World, Seat(change.Player, scope), change.Destination) is null;

    internal static bool CanChangeForm(
        AbilityEffect.ChangeForm change, AbilityAdmissionScope scope) =>
        AbilityAdmissionFacts.CanChangeForm(
            scope.World, Seat(change.Player, scope), change.Destination);

    internal static bool CanAdvanceMainScheme(AbilityAdmissionScope scope) =>
        AbilityAdmissionFacts.CanAdvanceMainScheme(scope.World);

    internal static AbilityCounterEffect.RemoveCounters CounterRemovalOf(
        AbilityEffect effect, AbilityAdmissionScope _) =>
        (AbilityCounterEffect.RemoveCounters)effect;

    internal static string? CounterKeyForRemoval(
        Card card, string type, long count) =>
        AbilityCostSelection.CounterKeyForRemoval(card, type, count);

    internal static bool CanDrawToPrintedHandSize(
        AbilityEffect effect, AbilityAdmissionScope scope) =>
        AbilityAdmissionFacts.CanDrawToPrintedHandSize(
            scope.World, scope.Source,
            Seat(((AbilityEffect.DrawToHandSize)effect).Player, scope));

    internal static bool CanEngageTopAsMinion(
        AbilityEffect effect, AbilityAdmissionScope scope) =>
        effect is AbilityEffect.EngageTopAsMinion drones
        && AbilityAdmissionFacts.CanEngageTopAsMinion(
            scope.World, Seats(drones.Players, scope), drones.Count);

    internal static IReadOnlyList<Card> QueryCards(
        AbilityCardQuery query, AbilityAdmissionScope scope) =>
        AbilityCardQueries.Cards(query, scope.Context.Query);

    internal static HashSet<DeckType> SearchAreaTypes(
        AbilityEffect effect, AbilityAdmissionScope _) =>
        ((AbilityEffect.Search)effect).For.Areas
            .Select(AbilitySelectorEvaluation.AreaType).ToHashSet();

    internal static Area Area(AbilitySearchArea area, AbilityAdmissionScope scope) =>
        area switch
        {
            AbilitySearchArea.EncounterDeck => scope.World.AreaOf(DeckType.EncounterDeck),
            AbilitySearchArea.EncounterDiscardPile => scope.World.AreaOf(DeckType.EncounterDiscardPile),
            AbilitySearchArea.ScenarioSetAside => scope.World.AreaOf(DeckType.AsideDeck),
            AbilitySearchArea.YourDeck => scope.World.Seats[scope.Player].Deck,
        AbilitySearchArea.YourHand => scope.World.Seats[scope.Player].Hand,
        AbilitySearchArea.YourDiscardPile => scope.World.AreaOf(DeckType.DiscardPile, PlayArea.Of(scope.Player), cardOwner: scope.Player),
            _ => throw new InvalidOperationException("Unknown compiled search area"),
        };

    internal static bool CostMayChangeAnyArea(
        ImmutableArray<AbilityEffect> cost, IReadOnlySet<DeckType> areas, AbilityAdmissionScope scope) =>
        AbilityRuntimeQueries.CostMayChangeAnyArea(cost, areas, scope.Context);

    internal static IReadOnlyList<Card> ActivationCandidates(
        AbilityEffect.ActivateEnemies activation, AbilityAdmissionScope scope) =>
        [.. Every(activation.Enemies, scope).Where(enemy => !activation.Dynamic
            || scope.Context.Expressions.Results.GetValueOrDefault(
                $"dynamicActivation:{enemy.ObjectId}") == 0)];

    internal static IEnumerable<AbilityEffect> ReachableMutationBranches(
        AbilityEffect effect, AbilityAdmissionScope scope) =>
        AbilityRuntimeQueries.ReachableMutationBranches(effect, scope.Context);

    internal static bool ContainsForEachTarget(AbilityEffect node) =>
        node is AbilityEffect.DelayedStun
        // A take of a deck top or random cards has no target, except one from a deck a card names.
        || (AbilityTakenCards.TakenByAnyAction(node) is not { } taken || AbilityTakenCardsAdmission.NamesCard(taken))
            && node.OperationName() is "moveCard" or "exhaust" or "ready" or "reveal"
            or "soakDamage" or "giveStatus" or "attach" or "grantUntil"
            or "discard" or "heal" or "placeCounters" or "search"
            or "indirectDamage" or "dealDamage" or "moveDamage"
            or "dealAttackDamage" or "moveAttackDamage" or "placeThreat"
            or "removeThreat" or "replaceThreatWithDamage" or "enemyAttacks"
            or "enemySchemes" or "enemyActivates" or "putIntoPlay" or "thwartSchemes"
            or "distributeThreat" or "legalPractice"
        || ContinuationChildren(node).Any(ContainsForEachTarget);
}
