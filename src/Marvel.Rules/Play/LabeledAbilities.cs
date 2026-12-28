using System.Collections.Immutable;
using Marvel.Rules.Events;
using Marvel.Rules.State;

namespace Marvel.Rules.Play;

/// <summary>Who performs a labeled ability and whether it begins resolving.</summary>
public static class LabeledAbilities
{
    /// <summary>The identity that performed a function, or -1 for another game element.</summary>
    public static int IdentityPlayer(World world, Card performer)
    {
        // rr:you-your.6: an ally's function is not its controller's identity's
        // function. Object identity also distinguishes a friendly attachment host.
        int player = performer.Owner;
        return player >= 0 && player < world.Players
            && world.Seats[player].IdentityCard == performer ? player : -1;
    }

    /// <summary>The labels whose rules the engine executes.</summary>
    public static ImmutableArray<string> Known { get; } =
        [
            BasicPowers.AttackVerb,
            Attack.DefenseVerb,
            BasicPowers.ThwartVerb,
        ];

    /// <summary>The card considered to perform an ability from <paramref name="source"/>.</summary>
    /// <remarks>
    /// Player events, resources, identities, and ordinary upgrades are
    /// extensions of the resolving identity. <c>rr:support.3</c> excludes a
    /// support in play, and <c>rr:upgrade.4</c> excludes an upgrade attached to
    /// a different friendly character; that host performs the upgrade's
    /// ability. Allies perform their own abilities under <c>rr:ally.5</c>.
    /// <para>
    /// <c>rr:support.3</c> and <c>rr:you-your.18</c>: "Attacks, thwarts, defenses, action
    /// abilities, and triggered abilities that resolve from supports in play under a player's
    /// control are not considered to be performed by that player's identity." The rules say who
    /// does not perform a support's labelled attack or thwart and name nobody who does. Recording
    /// the support itself as its actor is our choice: it keeps the identity's statuses, attack
    /// history and "after you attack" abilities out of it, as the clause requires.
    /// </para>
    /// </remarks>
    public static Card Performer(World world, ICardFacts facts, int player, Card source)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(player);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(player, world.Players);

        var identity = world.Seats[player].IdentityCard;
        var kind = EffectiveCards.Kind(source, facts);
        if (kind == CardKind.Support || kind == CardKind.Ally)
        {
            return source;
        }

        if (kind == CardKind.Upgrade
            && source.Area.Host >= 0
            && source.Area.Host < world.Cards.Count)
        {
            var host = world.Cards[source.Area.Host];
            bool friendlyCharacter = IsFriendlyCharacter(host, facts);
            if (friendlyCharacter && host.ObjectId != identity.ObjectId)
            {
                return host;
            }
        }

        return IsIdentityExtension(kind) || source.Owner == player
            ? identity
            : source;
    }

    private static bool IsFriendlyCharacter(Card card, ICardFacts facts) =>
        card.Area.PlayArea.IsPlayers
        && EffectiveCards.Kind(card, facts) is CardKind.Hero or CardKind.AlterEgo or CardKind.Ally;

    private static bool IsIdentityExtension(CardKind kind) =>
        kind is CardKind.Hero or CardKind.AlterEgo or CardKind.Event
            or CardKind.Resource or CardKind.Upgrade;

    /// <summary>Begins one ability carrying one or more labels.</summary>
    /// <returns>The performer, or <c>null</c> when a status cancels the ability.</returns>
    /// <remarks>
    /// <c>rr:labeled-ability.1</c> places this after costs. Clauses <c>.5</c>
    /// and <c>.6</c> make the labels a set: any matching status cancels the
    /// whole effect, and <c>.6.2</c> removes every matching status rather than
    /// stopping after the first.
    /// </remarks>
    public static Card? Begin(
        World world, ICardFacts facts, int player, Card source,
        IEnumerable<string> labels, List<GameEvent> events)
    {
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(events);

        var normalized = labels.Distinct(StringComparer.Ordinal).ToList();
        if (normalized.Count == 0 || normalized.Any(label => !Known.Contains(label)))
        {
            throw new RulesNotImplementedException(
                $"'{source.FaceId}' has an unknown or empty labeled-ability type");
        }

        var performer = Performer(world, facts, player, source);
        if (normalized.Contains(BasicPowers.ThwartVerb, StringComparer.Ordinal))
            ThwartPermissions.Require(world, performer);
        var cancelling = new List<string>();
        if (normalized.Contains(BasicPowers.AttackVerb, StringComparer.Ordinal))
        {
            cancelling.Add(Statuses.Stunned);
        }
        if (normalized.Contains(BasicPowers.ThwartVerb, StringComparer.Ordinal))
        {
            cancelling.Add(Statuses.Confused);
        }

        bool cancelled = false;
        foreach (string status in cancelling.Distinct(StringComparer.Ordinal))
        {
            if (BasicPowerStatus.Cancelled(world, facts, performer, status, events))
            {
                cancelled = true;
            }
        }

        return cancelled ? null : performer;
    }

    /// <summary>Whether one of an ability's labels is currently canceled by status.</summary>
    public static bool WouldBeCancelled(
        World world, ICardFacts facts, int player, Card source,
        IEnumerable<string> labels)
    {
        ArgumentNullException.ThrowIfNull(labels);

        var normalized = labels.Distinct(StringComparer.Ordinal).ToList();
        if (normalized.Count == 0 || normalized.Any(label => !Known.Contains(label)))
        {
            throw new RulesNotImplementedException(
                $"'{source.FaceId}' has an unknown or empty labeled-ability type");
        }

        var performer = Performer(world, facts, player, source);
        return normalized.Contains(BasicPowers.AttackVerb, StringComparer.Ordinal)
                && Statuses.Afflicted(world, facts, performer, Statuses.Stunned)
            || normalized.Contains(BasicPowers.ThwartVerb, StringComparer.Ordinal)
                && Statuses.Afflicted(world, facts, performer, Statuses.Confused);
    }
}
