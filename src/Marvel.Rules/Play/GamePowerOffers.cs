using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using static Marvel.Rules.Play.Game;

namespace Marvel.Rules.Play;

/// <summary>Engine-authored basic-power offers and known consequences.</summary>
internal static class GamePowerOffers
{
    /// <summary>Offers a basic power if it has a target or a status to clear.</summary>
    /// <remarks>
    /// Anchored to the character using it, which is the identity for a hero's
    /// own power and the ally for <c>rr:player-turn.4</c>. Two allies attacking
    /// are two options, because <c>rr:ally.2</c> permits "any number".
    /// </remarks>
    internal static void Offer(this Game game,
        List<Affordance> options, Card character, string verb, IReadOnlyList<Card> targets)
    {
        if (verb == BasicPowers.AttackVerb && !BasicAttackCosts.CanPay(game.world, character)) return;
        string cancellingStatus = string.Equals(
            verb, BasicPowers.AttackVerb, StringComparison.Ordinal)
                ? Statuses.Stunned
                : Statuses.Confused;
        bool cancelledByStatus = Statuses.Afflicted(
            game.world, game.facts, character, cancellingStatus);
        bool targetlessStatusAttempt = targets.Count == 0 && cancelledByStatus;
        if (targets.Count == 0 && !targetlessStatusAttempt)
        {
            return;
        }

        long power = StateFields.Modified(
            game.world, character,
            string.Equals(verb, BasicPowers.AttackVerb, StringComparison.Ordinal)
                ? "attack"
                : "thwart",
            game.facts, game.world.Players);
        bool ranged = AttackKeywords.Has(game.world, character, character, Keywords.Ranged, basic: true);
        var (division, condition) = Division(game, character, verb, targets.Count, cancelledByStatus);
        options.Add(game.Anchored(verb, character, game.world.Seats[game.Active]) with
        {
            CostDescription = AdditionalAttackCost(game, character, verb),
            Description = PowerDescription(game, character, verb, power, ranged,
                Cancelling(cancelledByStatus, cancellingStatus), targets) + division,
            // Exactly one target: `rr:attack-player-ability-type.1` and
            // `rr:thwart.1` are each one enemy or one scheme. An ability that
            // hits several is a different thing (`.5`) and is not a basic power.
            Targets = new TargetRequest(
                [.. targets.Select(target => target.ObjectId)],
                Min: targetlessStatusAttempt ? 0 : 1,
                Max: targetlessStatusAttempt ? 0 : 1)
            {
                Details = targets.ToDictionary(target => target.ObjectId,
                    target => PowerTargetDetail(game, character, target, verb, power,
                        cancelledByStatus, cancellingStatus) + condition),
            },
        });
    }

    // Engine copy: the declared target is chosen first and the final amount is divided next,
    // so a target's preview describes the case where every point is assigned to it.
    private static (string Note, string Condition) Division(Game game, Card character, string verb,
        int targets, bool cancelled)
    {
        if (cancelled || !BasicPowerDivision.FollowsDeclaration(game.world, game.facts, character, verb, targets))
            return (string.Empty, string.Empty);
        return (verb == BasicPowers.AttackVerb
            ? " · Then divide the damage among enemies you can attack"
            : " · Then divide the threat removal among schemes you can thwart", " if all of it is assigned here");
    }

    private static string? AdditionalAttackCost(Game game, Card character, string verb) =>
        verb != BasicPowers.AttackVerb ? null
        : BasicAttackCosts.Resources(game.world, character) is > 0 and var resources
            ? $"Spend {resources} resource(s) of any type in addition to exhausting the attacker."
        : BasicAttackCosts.Count(game.world, character) is > 0 and var count
            ? $"Discard {count} card(s) from your hand in addition to exhausting the attacker."
            : null;

    private static string? Cancelling(bool cancelled, string status) => cancelled ? status : null;

    private static string PowerDescription(Game game, Card character, string verb,
        long power, bool ranged, string? cancelling, IReadOnlyList<Card> targets) =>
        $"{game.facts.Title(character.FaceId)} · {verb} for {power}"
        + $" · Exhaust {game.facts.Title(character.FaceId)}"
        + ConsequentialDescription(game, character, verb, cancelling is not null, targets)
        + (ranged && verb == BasicPowers.AttackVerb ? " · Ranged" : string.Empty)
        + (cancelling is not null ? $" · {cancelling} cancels this attempt and is discarded" : string.Empty);

    private static string PowerTargetDetail(Game game, Card character, Card target,
        string verb, long power, bool cancelled, string status)
    {
        if (!cancelled) return game.BasicPowerTargetDetail(character, target, verb, power);
        string effect = verb == BasicPowers.AttackVerb
            ? "damage will be dealt" : "threat will be removed";
        return $"{status} cancels this attempt; no {effect}";
    }

    internal static string BasicPowerTargetDetail(this Game game,
        Card character, Card target, string verb, long power)
    {
        if (string.Equals(verb, BasicPowers.ThwartVerb, StringComparison.Ordinal))
        {
            long current = target.Tokens.GetValueOrDefault("k_threat");
            long result = Math.Max(0, current - power);
            long threshold = game.facts.PrintedValue(target.FaceId, "TargetThreat", game.world.Players);
            return threshold > 0
                ? $"{current}/{threshold} → {result}/{threshold} threat"
                : $"{current} → {result} threat";
        }

        return Damage.PreviewBasicAttack(game.world, game.facts, character, target, power);
    }

    // rr:consequential-damage.1: "Consequential damage is dealt to an ally after resolving abilities"
    // that are triggered by the ally attacking or thwarting.
    // Later windows can change the final amount, so the offered current value is conditional.
    private static string ConsequentialDescription(Game game, Card character, string verb, bool cancelled,
        IReadOnlyList<Card> targets)
    {
        if (cancelled || EffectiveCards.Kind(character, game.facts) != CardKind.Ally) return string.Empty;
        bool attack = verb == BasicPowers.AttackVerb;
        long added = StateFields.Modified(game.world, character,
            attack ? "attack_consequential_damage" : "thwart_consequential_damage", game.facts, game.world.Players);
        long damage = game.facts.ConsequentialDamage(character.FaceId, attack ? "ATK" : "THW") + added;
        // rr:assault.2: an ally thwarting a scheme with assault "takes the consequential damage
        // listed under its ATK instead of its THW". Which scheme is chosen after this is read,
        // so the amount for such a scheme is said beside the other when the two differ.
        long assaulted = game.facts.ConsequentialDamage(character.FaceId, "ATK") + added;
        var assault = attack ? [] : targets.Where(target => BasicPowerStatus.Assaulted(game.world, game.facts, target)).ToList();
        const string After = "consequential damage to this ally after resolving (before later effects)";
        if (assault.Count == 0 || assaulted == damage) return $" · {damage} {After}";
        return assault.Count == targets.Count ? $" · {assaulted} {After}"
            : $" · {damage} {After}, {assaulted} against a scheme with assault";
    }
}
