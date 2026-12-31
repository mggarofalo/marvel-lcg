using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Prompts;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Engine-owned card choices for a compiled arrow cost.</summary>
internal static class AbilityCostSelection
{
    // rr:initiating-abilities keeps choosing and paying separate. Resource
    // selections travel in Decision.Resources; this describes the cards a
    // cost asks the payer to choose.
    internal static TargetRequest? Ask(World world, Card source, int player, ImmutableArray<AbilityEffect> cost) =>
        cost.Select(part => Ask(world, source, player, part)).SingleOrDefault(request => request is not null);

    private static TargetRequest? Ask(World world, Card source, int player, AbilityEffect part)
    {
        if (part is AbilityCostEffect.InvocationTop)
            return new TargetRequest(AbilityInvocationPayment.Top(world, player) is { } top ? [top.ObjectId] : [], 1, 1);
        if (part is not AbilityCostEffect.ChooseCards choice) return null;
        var cards = Candidates(world, source, player, choice);
        // A cost that only chooses chooses one card, which the load holds it to.
        var range = choice.Effect is null ? (Min: 1, Max: 1) : Range(choice.Count, cards.Count);
        return new TargetRequest([.. cards.Select(card => card.ObjectId)], range.Min, range.Max);
    }

    /// <summary>The cards a choice made while paying is made among, in the order the board holds them.</summary>
    /// <remarks>
    /// rr:choose-game-element: the choice names its candidates, here a <c>select</c>. The card
    /// being played or used is not one of the cards its own cost chooses among, which is ours.
    /// rr:exhausted.2: "An exhausted card cannot be exhausted again", so a card chosen to be
    /// exhausted is ready.
    /// </remarks>
    internal static IReadOnlyList<Card> Candidates(World world, Card source, int player, AbilityCostEffect.ChooseCards choice) =>
        [.. Among(world, source, player, choice).Where(card => !choice.Exhausts || card.Ready)];

    /// <summary>The cards the choice's <c>select</c> holds, whether or not each can pay the choice's part.</summary>
    internal static IReadOnlyList<Card> Among(World world, Card source, int player, AbilityCostEffect.ChooseCards choice)
    {
        var query = new AbilityQueryContext(world, source,
            new Marvel.Rules.Timing.Occurrence(0, [Steps.TurnAction], Subject: source.ObjectId, Player: player),
            player, source.Incarnation, null, null, null, []);
        return [.. AbilityCardFilters.Live(choice.Filter, query).Where(card => card != source)];
    }

    /// <summary>The choice of a cost, or null for a cost that asks for no card.</summary>
    internal static AbilityCostEffect.ChooseCards? Choice(ImmutableArray<AbilityEffect> cost) =>
        cost.OfType<AbilityCostEffect.ChooseCards>().SingleOrDefault();

    /// <summary>Whether the one card the cost chooses is <c>chosen</c> for the effect.</summary>
    internal static bool BindsChosen(ImmutableArray<AbilityEffect> cost) =>
        cost is [AbilityCostEffect.ChooseCards { ChoosesScheme: true }] || Choice(cost) is { ChoosesFromDiscard: true };

    /// <summary>The cards in the payer's hand other than the one being played or used.</summary>
    internal static IReadOnlyList<Card> HandCandidates(World world, Card source, int player) =>
        [.. world.Seats[player].Hand.Cards.Where(card => card != source)];

    /// <summary>The hand cards the cost's discard choice is made among; the whole hand when the cost has none.</summary>
    internal static IReadOnlyList<Card> HandCandidates(World world, Card source, int player, ImmutableArray<AbilityEffect> cost) =>
        Choice(cost) is { Discards: true } discard ? Candidates(world, source, player, discard) : HandCandidates(world, source, player);

    /// <summary>The upgrades attached to the payer's hero, while the payer is in hero form.</summary>
    internal static IReadOnlyList<Card> UpgradesOnYourHero(World world, int player) =>
        [.. world.Cards.Where(card =>
            card.Area.Type == DeckType.UpgradesArea
            && card.Area.Host == world.Seats[player].IdentityCard.ObjectId
            && CardControl.ControllerOf(world, card) == player
            && EffectiveCards.Kind(card, world.Facts) == CardKind.Upgrade
            && Forms.In(world, world.Seats[player], world.Facts, Forms.Hero))];

    internal static (int Min, int Max) Range(AbilityCostRange range, int available) => range switch
    {
        AbilityCostRange.Exact exact => (exact.Count, exact.Count),
        AbilityCostRange.UpTo upTo => (1, Math.Min(upTo.Count, available)),
        AbilityCostRange.Any => (1, available),
        _ => throw new InvalidOperationException("Unknown compiled cost range"),
    };
    /// <summary>Resolves the physical counter removed by a cost.</summary>
    /// <remarks>
    /// If more than one typed pool is present, the rule permits the player to
    /// choose either one. The current action protocol has no counter-choice
    /// affordance, so resolution raises before changing state rather than
    /// choosing an outcome on the player's behalf.
    /// </remarks>
    internal static string? CounterKeyForRemoval(Card card, string type, long count) =>
        CounterKeyForRemoval(card.InstanceState, type, count, card.FaceId);

    internal static string? CounterKeyForRemoval(
        CardInstanceState state, string type, long count, string faceId)
    {
        if (!string.Equals(type, "allPurpose", StringComparison.Ordinal))
        {
            string typed = "c_" + type;
            return state.Tokens.GetValueOrDefault(typed) >= count ? typed : null;
        }

        string[] pools = [.. state.Tokens
            .Where(pair => pair.Value > 0
                && pair.Key.StartsWith("c_", StringComparison.Ordinal))
            .Select(pair => pair.Key)
            .Order(StringComparer.Ordinal)];
        return pools.Length switch
        {
            0 => null,
            1 when state.Tokens[pools[0]] >= count => pools[0],
            1 => null,
            _ => throw new RulesNotImplementedException(
                $"'{faceId}' must choose which all-purpose counter to remove"),
        };
    }

}
