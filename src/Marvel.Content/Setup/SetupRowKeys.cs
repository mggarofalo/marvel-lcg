using System.Collections.Frozen;
using System.Text.Json;

namespace Marvel.Content.Setup;

/// <summary>The closed sets of keys a setup row and a setup fragment may carry.</summary>
/// <remarks>
/// Strict: a key the engine does not read is refused when the dataset loads,
/// because a row that looks accepted and does less than it says is the failure
/// a hand-written dataset invites. The sets are the engine's choice.
/// </remarks>
internal static class SetupRowKeys
{
    private static readonly FrozenSet<string> Campaign = Keys(
        "name", "villain", "expert", "challenges", "schemes", "set_aside", "encounters", "encounter_sets",
        "modular_sets", "encounter_groups", "setup_mode", "remove_hero_obligations", "areas", "campaign_log");

    private static readonly FrozenSet<string> Hero = Keys(
        "name", "hero", "hero_deck", "obligations", "nemesis_set", "player_deck", "nemesis_set_icon",
        "aspect_rule", "invocation_deck", "areas");

    private static readonly FrozenSet<string> EncounterSet = Keys("name", "role", "encounters", "areas");

    private static readonly FrozenSet<string> Sections = Keys(
        "areas", "campaigns", "heroes", "encounter_sets", "products");

    /// <summary>Refuses a scenario row with a key the engine does not read.</summary>
    /// <remarks>
    /// <c>campaign_log</c> is the one key the engine accepts and does not read. Every shipped
    /// scenario row carries it as an empty object, and each row's reviewed fingerprint in the
    /// behavioral catalog covers it, so it stays; it may say nothing.
    /// </remarks>
    public static void RequireCampaign(string id, JsonElement row)
    {
        Require(row, Campaign, $"campaign '{id}'");
        if (row.TryGetProperty("campaign_log", out var log)
            && (log.ValueKind != JsonValueKind.Object || log.EnumerateObject().Any()))
        {
            throw new JsonException($"campaign '{id}' has a 'campaign_log' that is not an empty object");
        }
    }

    /// <summary>Refuses a hero row with a key the engine does not read.</summary>
    public static void RequireHero(string id, JsonElement row) => Require(row, Hero, $"hero '{id}'");

    /// <summary>Refuses an encounter set row with a key the engine does not read.</summary>
    public static void RequireEncounterSet(string id, JsonElement row) =>
        Require(row, EncounterSet, $"encounter set '{id}'");

    /// <summary>Refuses a fragment with anything but the five sections at its root.</summary>
    public static void RequireFragment(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("a setup fragment is an object");
        }

        Require(root, Sections, "a setup fragment");
    }

    private static void Require(JsonElement element, FrozenSet<string> allowed, string what)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException($"{what} is not an object");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!allowed.Contains(property.Name))
            {
                throw new JsonException($"{what} has unknown key '{property.Name}'");
            }

            if (!seen.Add(property.Name))
            {
                throw new JsonException($"{what} repeats key '{property.Name}'");
            }
        }
    }

    private static FrozenSet<string> Keys(params string[] keys) => keys.ToFrozenSet(StringComparer.Ordinal);
}
