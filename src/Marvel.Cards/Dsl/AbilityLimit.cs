using System.Collections.Immutable;
using System.Text.Json;

namespace Marvel.Cards.Dsl;

internal static class AbilityLimit
{
    internal static long? ReadCount(JsonElement element)
    {
        bool round = element.TryGetProperty("limitPerRound", out var roundValue);
        bool phase = element.TryGetProperty("limitPerPhase", out var phaseValue);
        if (!round && !phase) return null;
        if (round && phase) throw new AbilityException("an ability must name one limit period");
        var value = phase ? phaseValue : roundValue;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out long count) || count <= 0)
            throw new AbilityException("an ability limit must be a positive integer");
        return count;
    }

    /// <summary>Marks the rows of one face that count one printed limit: those sharing a written name.</summary>
    /// <remarks>
    /// rr:limit: "Each copy of an ability with such a limit may be used X times per the
    /// specified period, per instance of that ability." One printed ability with several
    /// triggering conditions is several rows, and its one limit counts across them. That rows
    /// of a face written with the same name are one printed ability is ours, so a row that
    /// writes no name shares with nothing. Such rows must all carry the same limit: a limit on
    /// some of them would count part of an ability.
    /// </remarks>
    internal static ImmutableArray<CompiledCardAbility> Share(
        IReadOnlyList<CardAbility> written, ImmutableArray<CompiledCardAbility> lowered)
    {
        var shared = lowered.ToBuilder();
        foreach (var rows in Enumerable.Range(0, written.Count).Where(index => written[index].Named)
            .GroupBy(index => (written[index].Card, written[index].Name))
            .Where(rows => rows.Skip(1).Any() && rows.Any(index => written[index].Limit is not null)))
        {
            var first = written[rows.First()];
            if (rows.Any(index => written[index].Limit != first.Limit || written[index].LimitPeriod != first.LimitPeriod))
                throw new AbilityException(
                    $"the abilities named '{rows.Key.Name}' on '{rows.Key.Card}' are one printed ability and need one shared limit");
            foreach (int index in rows) shared[index] = lowered[index] with { LimitGroup = rows.Key.Name };
        }
        return shared.ToImmutable();
    }

    internal static AbilityLimitPeriod Validate(CardAbility ability)
    {
        if (!Enum.IsDefined(ability.LimitPeriod) || ability.Limit is <= 0
            || (ability.Limit is null && ability.LimitPeriod != AbilityLimitPeriod.Round))
            throw new AbilityException("an ability limit needs a positive count and a supported period");
        return ability.LimitPeriod;
    }
}
