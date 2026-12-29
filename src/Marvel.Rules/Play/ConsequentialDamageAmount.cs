using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>How much consequential damage an ally takes for one attack or thwart.</summary>
/// <remarks>
/// rr:consequential-damage.1: "Consequential damage is dealt to an ally after resolving
/// abilities that are triggered by the ally attacking or thwarting." The amount has three
/// parts: the icons printed under the field used, what modifies the ally's amount for every
/// attack or every thwart, and what a constant adds for a class of its attacks or thwarts
/// (<see cref="ActivityClass"/>), judged against this one. An offer's preview and the step
/// that deals the damage both read it here.
/// </remarks>
public static class ConsequentialDamageAmount
{
    /// <summary>The state field holding what is added after an ally attacks.</summary>
    public const string AfterAttack = "attack_consequential_damage";

    /// <summary>The state field holding what is added after an ally thwarts.</summary>
    public const string AfterThwart = "thwart_consequential_damage";

    /// <summary>The field a class of activities of this kind may add to.</summary>
    public static string Field(ActivityKind kind) => kind == ActivityKind.Attack ? AfterAttack : AfterThwart;

    /// <summary>Whether <paramref name="field"/> is the one a class of activities of this kind may add to.</summary>
    public static bool Reads(ActivityKind kind, string field) => string.Equals(field, Field(kind), StringComparison.Ordinal);

    /// <summary>The amount for what <paramref name="made"/> describes, on the board as it stands.</summary>
    public static long Of(World world, ICardFacts facts, ConsequentialDamageFacts made)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(made.Ally);
        // The icons are those under the field used: rr:assault.2, an ally thwarting a scheme
        // with assault "takes the consequential damage listed under its ATK instead of its THW".
        // What an ability adds follows what the ally did, not the field it used:
        // ruling:e4ca350534760edd, of an ally that takes more "after it attacks" thwarting such a
        // scheme, "the +1 consequential damage only applies when the ally attacks, not thwarts".
        var kind = made.Attacked ? ActivityKind.Attack : ActivityKind.Thwart;
        string field = Field(kind);
        return facts.ConsequentialDamage(made.Ally.FaceId, made.ByAttack ? "ATK" : "THW")
            + StateFields.Modified(world, made.Ally, field, facts, world.Players)
            + world.Effects.Active()
                .Where(effect => effect.Kind == AttackKeywords.ScopedPrefix + field
                    && effect.Class is { } every && every.Kind == kind
                    && effect.AppliesTo(world, made.Ally)
                    // A basic power is made with the character itself; a labelled ability's card is not recorded here.
                    && every.Admits(world, made.Basic ? made.Ally : null, made.Basic, made.Target))
                .Sum(effect => effect.Amount);
    }
}
