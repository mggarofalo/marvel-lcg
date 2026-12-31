using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using static Marvel.Cards.Dsl.AbilityCostLowering;
using Marvel.Cards.Run;

namespace Marvel.Cards.Dsl;

/// <summary>Lowers labeled powers and validates their declared recipient contracts.</summary>
/// <remarks>
/// <para>
/// A power's <c>target</c> is one card, written as a binding, or a selection. A selection gives
/// the power several targets, and <c>as</c> names them for the power's effect (rr:target). How
/// many it takes follows the printed sentence:
/// </para>
/// <list type="bullet">
/// <item>an attack with <c>count</c>: "simultaneously choose as many as are available, to a
/// maximum of the specified number" (rr:choose-game-element.3), no card twice (.3.1);</item>
/// <item>a thwart with nothing more: every scheme the selection keeps that the thwart can be made
/// against (rr:target.4);</item>
/// <item>either, when its one instruction states a <c>total</c>: the cards the player gives a
/// share of that total. No rule names dividing outside rr:indirect-damage, so this form is ours.</item>
/// </list>
/// <para>
/// The effect of a power with several targets is held to the shapes the runtime resolves: one
/// damage instruction over the name for an attack, any effect for a thwart of each scheme, one
/// removal over the name for a divided thwart.
/// </para>
/// </remarks>
internal static class AbilityPowerLowering
{
    internal static AbilityEffect PowerEffect(
        AbilityValue value, AbilityLocation location, AbilityPowerKind kind)
    {
        var fields = PowerFields(value, location, kind);
        bool automatic = Marker(fields, "automaticTarget", location);
        bool initiated = Marker(fields, "initiated", location);
        string? name = fields.TryGetValue("as", out var named) ? AbilityNameScopes.Name(named, location.Child("as")) : null;
        var declared = fields.ContainsKey("target") ? Selected(fields, "target", location) : null;
        bool several = declared is not null && AbilitySelectionSorts.Several(declared);
        bool group = location.InSchemeGroup && kind == AbilityPowerKind.Thwart;
        var written = Required(fields, "effect", location);
        RefuseNaming(declared, name, several, group, location);
        RefuseChosen(several, written, location);
        var lowered = LowerEffect(written, Inner(location, kind, name, several || group));
        var (grants, body) = AbilityActivityGrantLowering.Lift(lowered, kind, location.Child("effect"));
        AbilityPowerChoiceLowering.Validate(body, kind, several, location.Child("effect"));
        if (several)
            return kind == AbilityPowerKind.Attack
                ? SeveralEnemies(fields, declared!, body, name!, initiated, location) with { Grants = grants }
                : EachScheme(declared!, body, name!, new(automatic, initiated, grants), location);
        RefuseTotal(fields, body, location);
        var target = PowerTarget(fields, (body, written), kind, automatic, location);
        return new AbilityEffect.Power(kind, target, body, automatic, initiated) { Grants = grants, Name = name };
    }

    private static IReadOnlyDictionary<string, AbilityValue> PowerFields(
        AbilityValue value, AbilityLocation location, AbilityPowerKind kind) => kind switch
        {
            AbilityPowerKind.Defense => Fields(value, location, "effect"),
            AbilityPowerKind.Thwart => Fields(value, location, "target", "effect", "automaticTarget", "initiated", "as"),
            _ => Fields(value, location, "target", "effect", "count", "initiated", "as"),
        };

    // Where the power's effect is lowered: in its attack or thwart, with its name known as one of several cards or of one.
    private static AbilityLocation Inner(AbilityLocation location, AbilityPowerKind kind, string? name, bool several) =>
        location.Child("effect") with
        {
            InAttack = kind == AbilityPowerKind.Attack, InThwart = kind == AbilityPowerKind.Thwart, InSchemeGroup = false,
            SeveralNames = name is null ? location.SeveralNames
                : several ? location.SeveralNames.Add(name) : location.SeveralNames.Remove(name),
        };

    private static void RefuseChosen(bool several, AbilityValue written, AbilityLocation location)
    {
        if (several && AbilityNameScopes.ReadsChosen(written))
            throw location.Child("effect").Error("a power aimed at a selection has several targets; read its name, not 'chosen'");
    }

    private static void RefuseNaming(
        AbilityCardSelection? declared, string? name, bool several, bool group, AbilityLocation location)
    {
        if (declared is AbilityCardSelection.Named { Several: true })
            throw location.Child("target").Error("a power is aimed at one card or at a selection, not at another power's several targets");
        if (several && name is null)
            throw location.Child("target").Error("a power aimed at a selection names its targets with 'as'");
        // One target is `chosen` until a choice inside the power's effect answers; where the two
        // must be told apart, the choice that picked the target gives the name. The refusal is ours.
        if (name is not null && !several && !group)
            throw location.Child("as").Error("a power aimed at one card reads it as 'chosen'; 'as' names the targets of a power aimed at a selection");
    }

    /// <summary>The <c>total</c> a dividing instruction states, or null when it states an amount.</summary>
    /// <remarks>
    /// The instruction is lowered holding its total as its amount and marked as divided; the power
    /// it is the effect of takes the total as its own and leaves the instruction 1 for each point.
    /// </remarks>
    internal static long? DividedTotal(
        IReadOnlyDictionary<string, AbilityValue> fields, bool attackOrThwart, AbilityLocation location)
    {
        if (!fields.ContainsKey("total")) return null;
        if (!attackOrThwart)
            throw location.Child("total").Error("a total is divided among the named targets of an attack or a thwart");
        if (fields.ContainsKey("amount"))
            throw location.Child("total").Error("an instruction states an amount for each card or a total to divide, not both");
        return PositiveInteger(Required(fields, "total", location), location.Child("total"));
    }

    private sealed record Markers(bool Automatic, bool Initiated, System.Collections.Immutable.ImmutableArray<AbilityEffect> Grants);

    private static AbilityEffect.Power SeveralEnemies(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityCardSelection declared, AbilityEffect body,
        string name, bool initiated, AbilityLocation location)
    {
        var targets = new AbilityCardSelection.Named(name) { Several = true };
        if (body is not AbilityEffect.AttackDamage { Amount: AbilityNumber.Constant } damage || damage.Cards != targets)
            throw location.Child("effect").Error(
                $"an attack aimed at a selection has one effect: constant damage to the cards named '{name}'");
        if (damage.Distributed)
        {
            if (fields.ContainsKey("count"))
                throw location.Child("count").Error("a divided attack cannot also count its targets");
            // The power holds the total and the allocation; its instruction counts 1 for each point.
            return new(AbilityPowerKind.Attack, declared, damage with { Amount = new AbilityNumber.Constant(1) }, false)
                { TargetCount = damage.Amount, Distributed = true, Name = name };
        }
        if (!fields.ContainsKey("count"))
            throw location.Child("target").Error(
                "an attack aimed at a selection states how many it chooses with 'count', or divides a 'total'");
        var count = Numeric(fields, "count", location);
        if (count is not (AbilityNumber.Constant or AbilityNumber.Measure { Field: AbilityStatistic.Cards, Receipt: not null }))
            throw location.Child("count").Error("a counted attack requires a constant or a receipt's card count");
        return new(AbilityPowerKind.Attack, declared, damage, false, initiated) { TargetCount = count, Name = name };
    }

    // The schemes are chosen or allocated by the group; each is then the thwart's own target.
    private static AbilityEffect.ThwartGroup EachScheme(
        AbilityCardSelection declared, AbilityEffect body, string name, Markers markers, AbilityLocation location)
    {
        // Each scheme of a group is judged by the group's own selection, which reads no ignored set.
        if (markers.Grants.Any(AbilityActivityGrantLowering.Ignores))
            throw location.Error("a thwart of several schemes cannot say what it ignores");
        var one = new AbilityCardSelection.Bound(AbilityCardBinding.Chosen);
        if (body is AbilityEffect.RemoveThreat { Assigned: true, Amount: AbilityNumber.Constant { Value: var total } } removal)
        {
            if (removal.Schemes != new AbilityCardSelection.Named(name) { Several = true }
                || removal.OverridesCannotFrom is not null || removal.Maximum is not null)
                throw location.Child("effect").Error($"a divided thwart removes its total from the schemes named '{name}'");
            var share = new AbilityEffect.Power(AbilityPowerKind.Thwart, one,
                removal with { Amount = new AbilityNumber.Constant(1) }, false) { Name = name };
            return new(AbilityThwartSelection.Distributed, declared, share) { DistributionTotal = checked((int)total) };
        }
        RefuseTotal(body, location);
        return new(AbilityThwartSelection.All, declared,
            new AbilityEffect.Power(AbilityPowerKind.Thwart, one, body, markers.Automatic, markers.Initiated)
                { Grants = markers.Grants, Name = name });
    }

    // Counting targets and dividing a total belong to a power aimed at a selection; a total is
    // divided by the one instruction that is its effect.
    private static void RefuseTotal(
        IReadOnlyDictionary<string, AbilityValue> fields, AbilityEffect body, AbilityLocation location)
    {
        if (fields.ContainsKey("count"))
            throw location.Child("count").Error("only an attack aimed at a selection counts its targets");
        RefuseTotal(body, location);
    }

    private static void RefuseTotal(AbilityEffect body, AbilityLocation location)
    {
        if (Walk(body).Any(node => node is AbilityEffect.AttackDamage { Distributed: true }
                or AbilityEffect.RemoveThreat { Assigned: true }))
            throw location.Child("effect").Error(
                "a total is divided by the one instruction of a power aimed at a selection, over that power's name");
    }

    private static IEnumerable<AbilityEffect> Walk(AbilityEffect effect) => effect is AbilityEffect.Power or AbilityEffect.ThwartGroup
        ? [effect]
        : new[] { effect }.Concat(AbilityEffectStructure.AllEffectChildren(effect).SelectMany(Walk));

    private static AbilityCardSelection? PowerTarget(
        IReadOnlyDictionary<string, AbilityValue> fields, (AbilityEffect Lowered, AbilityValue Written) effect,
        AbilityPowerKind kind, bool automatic, AbilityLocation location)
    {
        var body = effect.Lowered;
        if (kind == AbilityPowerKind.Defense) return null;
        if (kind == AbilityPowerKind.Attack && !fields.ContainsKey("target") && !fields.ContainsKey("count")
            && AbilityPowerChoiceLowering.Targetless(body, effect.Written, location.Child("effect"))) return null;
        if (kind != AbilityPowerKind.Thwart || fields.ContainsKey("target"))
            return Selected(fields, "target", location);
        if (automatic || body is not AbilityEffect.GiveStatus
            { Cards: AbilityCardSelection.Query { Kind: AbilityCardQuery.Villain } })
            throw location.Error("a scheme-less thwart requires one independent villain status effect");
        return null;
    }
}
