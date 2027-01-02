using Marvel.Core.Digest;
using Marvel.Rules.State;

namespace Marvel.Acceptance.Tests;

/// <summary>
/// The current board in the state digest v3 spelling these frozen journals record.
/// </summary>
/// <remarks>
/// <para>
/// Version 4 differed from version 3 in two quantities only
/// (<c>docs/state-digest-v5.md</c>, "Version 4"): an ally's <c>health</c>, which v3 wrote as zero,
/// and token or counter keys a card holds that its kind does not register, which v3
/// omitted. This removes exactly those and writes version 3, so a recorded v3 state
/// is compared byte for byte. Version 5 respelt one zone these journals name, which
/// <see cref="FrozenAreaCompatibility"/> reads as recorded. Events, prompts and RNG
/// remain strict, and nothing here rewrites a recording.
/// </para>
/// <para>
/// Engine choice for test evidence only: production replay accepts version 5 alone.
/// </para>
/// </remarks>
internal static class FrozenDigestCompatibility
{
    private const string Current = "{\"v\":5,";
    private const string Recorded = "{\"v\":3,";

    public static string Canonical(World world)
    {
        string current = new StateDigest(world.Digest().Cards
            .Select(record => Spelled(world, world.Cards[record.Id], FrozenAreaCompatibility.Record(record)))).Canonical();
        if (!current.StartsWith(Current, StringComparison.Ordinal))
            throw new InvalidOperationException("the current digest is not version 5");
        return Recorded + current[Current.Length..];
    }

    public static string Fingerprint(World world) => StateDigest.Sha256(Canonical(world));

    private static CardRecord Spelled(World world, Card card, CardRecord record)
    {
        var kind = EffectiveCards.Kind(card, world.Facts);
        var registered = StateFields.Keys(kind, card.HasRegisteredTokens).ToHashSet(StringComparer.Ordinal);
        var fields = record.Fields
            .Where(field => registered.Contains(field.Key) || !card.Tokens.ContainsKey(field.Key))
            .ToDictionary(field => field.Key, field => field.Value, StringComparer.Ordinal);
        if (kind == CardKind.Ally && fields.ContainsKey("health")) fields["health"] = 0;
        return record with { Fields = fields };
    }
}
