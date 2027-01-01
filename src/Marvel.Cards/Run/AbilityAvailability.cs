using System.Globalization;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

// Stable identities and read-only availability for printed limits and maxima.
// Recording a use remains an execution responsibility.
internal static class AbilityAvailability
{
    internal static bool Available(
        World world, Card card, CompiledCardAbility ability, int abilityIndex,
        Occurrence? occurrence = null)
    {
        if (PrintedText.IsBlanked(world, card)) return false;
        if (ability.Limit is { } limit
            && world.Effects.Active().Count(effect => effect.Card == card.ObjectId
                && string.Equals(effect.Kind, Spent(card, ability, abilityIndex), StringComparison.Ordinal)) >= limit)
        {
            return false;
        }

        if (ability.Maximum is not { } maximum) return true;
        if (maximum.Period == MaximumPeriod.Instance && occurrence is null)
        {
            throw new RulesNotImplementedException(
                $"'{card.FaceId}' has a per-instance maximum outside an occurrence window");
        }

        string key = MaximumSpent(world, card, maximum.Period, occurrence);
        var during = MaximumActivity(world, maximum.Period, occurrence);
        return world.Effects.Active().Count(effect => effect.Activity == during
            && string.Equals(effect.Kind, key, StringComparison.Ordinal)) < maximum.Uses;
    }

    internal static int IndexOf(AbilityProgram program, Card card, CompiledCardAbility ability)
    {
        var written = AbilityProgramQueries.On(program, card);
        int index = written.ToList().FindIndex(candidate => ReferenceEquals(candidate, ability));
        if (index >= 0) return index;
        throw new RulesNotImplementedException(
            $"card '{card.FaceId}' used an ability that is not on its current face");
    }

    internal static string MaximumSpent(
        World world, Card card, MaximumPeriod period, Occurrence? occurrence)
    {
        string instance = period switch
        {
            MaximumPeriod.Instance => ":" + (occurrence?.Id
                ?? throw new RulesNotImplementedException(
                    $"'{card.FaceId}' has a per-instance maximum without an occurrence"))
                .ToString(CultureInfo.InvariantCulture),
            _ => string.Empty,
        };
        return $"maximum:{period}:{world.Facts.Title(card.FaceId)}{instance}";
    }

    /// <summary>The attack or activation a per-attack or per-activation maximum counts within, else null.</summary>
    /// <remarks>The record of each use lasts for that activity, so the next one starts from none.</remarks>
    internal static Activity? MaximumActivity(World world, MaximumPeriod period, Occurrence? occurrence) => period switch
    {
        MaximumPeriod.Attack => Activities.AttackScope(world)
            ?? throw new RulesNotImplementedException("a per-attack maximum requires an active attack"),
        MaximumPeriod.Activation => Activities.ActivationScope(world, occurrence)
            ?? throw new RulesNotImplementedException("a per-activation maximum requires an active activation"),
        _ => null,
    };

    /// <summary>The identity one use of a printed limit is recorded under.</summary>
    /// <remarks>
    /// rr:limit: "Each copy of an ability with such a limit may be used X times per the
    /// specified period, per instance of that ability." The key is ours. It holds the card's
    /// incarnation, so a card that leaves play and returns counts afresh, and the face, so an
    /// identity that flips away and back keeps what it has used (ruling:e015aa6cd98e8ef2, for
    /// RR 1.7-1.8: "an identity card never 'leaves play'; when it flips, any limits applied to
    /// its abilities remain in effect"; the undated ruling:45d4c6a8aa3ea5f2, from before RR 1.5,
    /// answered the other way). Rows of the face that share a written name share the key, and
    /// any other row is keyed by its position on the face.
    /// </remarks>
    internal static string Spent(Card card, CompiledCardAbility ability, int abilityIndex) =>
        "spent:"
        + card.Incarnation.ToString(CultureInfo.InvariantCulture)
        + ":" + ability.Card + ":"
        + (ability.LimitGroup is { } group ? "group:" + group : abilityIndex.ToString(CultureInfo.InvariantCulture));
}
