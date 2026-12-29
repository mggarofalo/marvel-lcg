namespace Marvel.Rules.Play;

/// <summary>The triggering conditions of damage that is about to be dealt — <c>rr:damage</c> step 1.</summary>
/// <remarks>
/// One instance of damage is one occurrence. It always carries <see cref="Steps.DamageWouldBeDealt"/>,
/// and beside it a condition for each narrower thing the same damage is, so an ability whose
/// printed condition names that thing ("When [ally] would take any amount of consequential
/// damage") answers this damage and no other. The condition names are engine choices.
/// </remarks>
public static class DamageConditions
{
    /// <summary>An ally is about to take consequential damage — <c>rr:consequential-damage.1</c>.</summary>
    public const string ConsequentialDamageWouldBeDealt = "WhenConsequentialDamageWouldBeDealt";

    /// <summary>The conditions of the occurrence in which <paramref name="request"/> would be dealt.</summary>
    internal static IReadOnlyList<string> WouldBeDealt(DamageRequest request, bool excess)
    {
        List<string> conditions = [Steps.DamageWouldBeDealt];
        if (excess) conditions.Add(ExcessDamageTiming.AttackExcessDamageWouldBeDealt);
        if (request.Consequential) conditions.Add(ConsequentialDamageWouldBeDealt);
        return conditions;
    }

}
