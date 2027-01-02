using System.Collections.Immutable;
using System.Globalization;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

/// <summary>Where a resolution keeps what finished enemy activations did, and how a measure reads it.</summary>
/// <remarks>
/// <para>
/// The facts are kept with the resolution's other results, so a suspended resolution keeps them.
/// No key here is a name the <c>result</c> word admits, so a row reads them only through
/// <c>measure</c>. The keys are ours.
/// </para>
/// <para>
/// <c>activated</c> grows with every activation the ability's <c>activate</c> effects make and is
/// never reset, as <c>discarded</c> is not: no rule scopes "this way", and growing is ours (22031
/// reads one "If no attack was made this way" after two attack sentences). The made and requested counts of the latest
/// <c>activate</c> are kept apart from it: they answer whether that one effect resolved in full
/// (rr:activation.7), which <c>then</c> and <c>otherwise</c> read.
/// </para>
/// </remarks>
internal static class AbilityActivationReceipts
{
    /// <summary>Activations the latest <c>activate</c> effect made.</summary>
    internal const string LatestMade = "activate:made";
    /// <summary>Activations the latest <c>activate</c> effect asked for.</summary>
    internal const string LatestRequested = "activate:requested";

    private const string Made = "made";
    private const string Damage = "damage";
    private const string Threat = "threat";
    private const string Undefended = "undefended";
    private const string Defeats = "defeats";

    private static string Key(AbilityActivationReceipt receipt, string fact) =>
        (receipt == AbilityActivationReceipt.Activated ? "activated:" : "activation:") + fact;

    private static string DefeatsOf(CardKind kind) => Defeats + ":" + kind;

    private static string Against(int player) => "against:" + player.ToString(CultureInfo.InvariantCulture);

    /// <summary>The results of a resolution about to wait for one <c>activate</c> effect's activations.</summary>
    internal static ImmutableDictionary<string, long> Begin(ImmutableDictionary<string, long> results, int requested) =>
        results.Remove(LatestMade).SetItem(LatestRequested, requested);

    /// <summary>The results with one activation an <c>activate</c> effect scheduled, now finished.</summary>
    internal static ImmutableDictionary<string, long> Record(
        ImmutableDictionary<string, long> results, EnemyActivation activation)
    {
        // rr:stun-stunned.6 and rr:confuse-confused.6 replace the activation: it was not made
        // (ruling a45c62ec7625827d), so it is no part of the receipt.
        if (!activation.Made) return results;
        results = results.SetItem(LatestMade, results.GetValueOrDefault(LatestMade) + 1);
        foreach (var (fact, amount) in Facts(activation))
        {
            string key = Key(AbilityActivationReceipt.Activated, fact);
            results = results.SetItem(key, results.GetValueOrDefault(key) + amount);
        }
        // rr:attack-enemy-activation.1: the attack, like the scheme, is made against one player.
        string against = Key(AbilityActivationReceipt.Activated, Against(activation.Player));
        return results.SetItem(against, results.GetValueOrDefault(against) + 1);
    }

    /// <summary>The results a later player's part of an each-player effect starts from.</summary>
    /// <remarks>
    /// A part starts from what the ability held when the loop began. Of what the finished part
    /// held, only <c>activated</c> crosses: it is every activation the ability has made "this
    /// way" (rr:activation.7), whoever's part made it, while a card a part discarded or a
    /// number it counted is that player's own. That this receipt alone crosses is ours.
    /// </remarks>
    internal static ImmutableDictionary<string, long> Carry(
        ImmutableDictionary<string, long> start, IEnumerable<KeyValuePair<string, long>> finished)
    {
        string prefix = Key(AbilityActivationReceipt.Activated, string.Empty);
        return start.SetItems(finished.Where(result => result.Key.StartsWith(prefix, StringComparison.Ordinal)));
    }

    /// <summary>Writes the one finished activation a delayed effect waited for.</summary>
    internal static void RecordWaited(IDictionary<string, long> results, EnemyActivation activation)
    {
        string prefix = Key(AbilityActivationReceipt.Activation, string.Empty);
        foreach (string key in results.Keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal)).ToArray())
            results.Remove(key);
        results[Key(AbilityActivationReceipt.Activation, Made)] = activation.Made ? 1 : 0;
        if (!activation.Made) return;
        foreach (var (fact, amount) in Facts(activation))
            if (fact != Made) results[Key(AbilityActivationReceipt.Activation, fact)] = amount;
    }

    /// <summary>The number a measure over finished activations reads.</summary>
    internal static long Amount(AbilityExpressionContext context, AbilityNumber.Activations number)
    {
        // When an enemy's attack ends, the occurrence holds that attack; a delayed effect's
        // waited activation, once written, is the later fact and is read first.
        if (number.Of == AbilityActivationReceipt.Activation
            && !context.Results.ContainsKey(Key(AbilityActivationReceipt.Activation, Made))
            && context.Occurrence.CompletedEnemyAttack is { } attack)
            return Facts(attack).Where(fact => Reads(number, fact.Fact)).Sum(fact => fact.Amount);
        if (number.AgainstYou)
            return context.Results.GetValueOrDefault(Key(number.Of, Against(context.Player)));
        return Names(number).Sum(fact => context.Results.GetValueOrDefault(Key(number.Of, fact)));
    }

    private static IEnumerable<string> Names(AbilityNumber.Activations number) => number.Fact switch
    {
        AbilityActivationFact.Made => [Made],
        AbilityActivationFact.Damage => [Damage],
        AbilityActivationFact.Threat => [Threat],
        AbilityActivationFact.Undefended => [Undefended],
        AbilityActivationFact.Defeats when number.Kinds.IsEmpty => [Defeats],
        AbilityActivationFact.Defeats => number.Kinds.Select(DefeatsOf),
        _ => throw new InvalidOperationException("Unknown compiled activation fact"),
    };

    private static bool Reads(AbilityNumber.Activations number, string fact) => Names(number).Contains(fact, StringComparer.Ordinal);

    private static IEnumerable<(string Fact, long Amount)> Facts(EnemyActivation activation)
    {
        yield return (Made, 1);
        yield return (Damage, activation.DamageDealt);
        yield return (Threat, activation.ThreatPlaced);
        // The attack-end facts are this activation's only while they name it.
        if (activation.CompletedAttack is not { } attack || attack.ActivationId != activation.Id) yield break;
        foreach (var fact in Facts(attack).Where(fact => fact.Fact is not (Made or Damage))) yield return fact;
    }

    private static IEnumerable<(string Fact, long Amount)> Facts(CompletedEnemyAttack attack)
    {
        yield return (Made, 1);
        yield return (Damage, attack.DamageDealt);
        // rr:attack-enemy-activation.4: no declared defender makes the attack undefended.
        // Completion, and not zero damage or a missing live attack, is the evidence.
        yield return (Undefended, attack.Defender < 0 ? 1 : 0);
        // rr:attack-enemy-activation.7: characters defeated by the attack's own damage, each by
        // its kind at defeat.
        yield return (Defeats, attack.DefeatedCharacters.Length);
        foreach (var kind in attack.DefeatedCharacters.GroupBy(defeated => defeated.Kind).OrderBy(group => group.Key))
            yield return (DefeatsOf(kind.Key), kind.LongCount());
    }
}
