using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Rules.Play;

/// <summary>Explains the active attack keyword using the same query as damage resolution.</summary>
internal static class AttackOverkillDescription
{
    internal static string Context(World world, ICardFacts facts, Card enemy) =>
        HasOverkill(world, enemy)
            ? "Overkill: excess damage from a defeated ally hits its controller's identity. "
            : string.Empty;

    internal static string Defender(World world, ICardFacts facts, Card enemy, Card ally)
    {
        if (!HasOverkill(world, enemy)) return string.Empty;
        // rr:overkill.1 sends excess to "the identity of that ally's controller".
        Card identity = world.Seats[ally.Area.PlayArea.Player].IdentityCard;
        return $"Overkill: if {EffectiveCards.Title(ally, facts)} is defeated, excess damage hits "
            + $"{EffectiveCards.Title(identity, facts)}. ";
    }

    // rr:overkill.1 defines the keyword on "this attack": the enemy's own keyword, or one its attack gained.
    private static bool HasOverkill(World world, Card enemy) => AttackKeywords.Has(world, enemy, enemy, Keywords.Overkill,
        granted: world.Attack is { } attack && attack.Enemy == enemy.ObjectId ? attack.Granted : null);
}
