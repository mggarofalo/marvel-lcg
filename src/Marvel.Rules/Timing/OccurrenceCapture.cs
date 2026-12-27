namespace Marvel.Rules.Timing;

/// <summary>Freezes public participant facts when a combat or threat occurrence begins.</summary>
public static class OccurrenceCapture
{
    internal static Occurrence Attack(
        int id,
        IReadOnlyList<string> conditions,
        State.World world,
        State.ICardFacts facts,
        int actor,
        int target,
        int player = -1)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);

        return new Occurrence(
            id,
            conditions,
            Player: player,
            Actor: actor,
            Target: target,
            ActorFacts: Attacking(world.Cards[actor], facts),
            TargetFacts: target >= 0 ? Attacking(world.Cards[target], facts) : null)
        {
            DamageFromAttack = conditions.Contains(Play.Steps.DamageWouldBeDealt, StringComparer.Ordinal),
            VillainWhenBegun = OccurrenceRoleCapture.VillainOfAttack(world, actor),
        };
    }

    // rr:attack-enemy-activation and rr:attack-player-ability-type: the attacker and the attacked
    // character are in play when an attack begins, so one found outside play has left it since.
    private static OccurrenceCard Attacking(State.Card card, State.ICardFacts facts) =>
        OccurrenceCard.Capture(card, facts) with { Departed = !State.DeckTypes.IsInPlay(card.Area.Type) };

    /// <summary>Create a thwart occurrence with explicit actor and scheme roles.</summary>
    /// <remarks>
    /// A thwart is not an attack, but cards still distinguish the character
    /// doing it from the scheme it acts on. <see cref="Occurrence.Subject"/> retains the
    /// scheme for existing "this scheme" triggers; actor and target add the
    /// two roles without changing that established meaning.
    /// </remarks>
    public static Occurrence Thwart(
        int id,
        IReadOnlyList<string> conditions,
        State.World world,
        State.ICardFacts facts,
        int actor,
        int scheme,
        int player)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);

        return new Occurrence(
            id,
            conditions,
            Subject: scheme,
            Player: player,
            Actor: actor,
            Target: scheme,
            ActorFacts: OccurrenceCard.Capture(world.Cards[actor], facts),
            TargetFacts: scheme >= 0 ? OccurrenceCard.Capture(world.Cards[scheme], facts) : null);
    }

    /// <summary>Capture an imminent threat assignment and its participant facts.</summary>
    public static Occurrence Threat(
        int id, IReadOnlyList<string> conditions, State.World world,
        State.ICardFacts facts, State.ThreatPlacement placement, int? subject = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(placement);

        OccurrenceCard? source = placement.Source >= 0
            ? OccurrenceCard.Capture(world.Cards[placement.Source], facts)
            : null;
        OccurrenceCard? target = placement.Scheme >= 0
            ? OccurrenceCard.Capture(world.Cards[placement.Scheme], facts)
            : null;

        return new Occurrence(
            id,
            conditions,
            Subject: subject ?? placement.Scheme,
            Player: placement.Player,
            Actor: placement.Source,
            Target: placement.Scheme,
            ActorFacts: source,
            TargetFacts: target,
            Threat: placement);
    }
}
