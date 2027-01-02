using System.Text.Json;
using System.Text.Json.Nodes;
using Marvel.Rules.Events;
using Marvel.Session;

namespace Marvel.Acceptance.Tests;

/// <summary>
/// The one event-spelling difference these research journals tolerate. Laser Rifle (04072) and
/// Hydra Sidearm (04149): "When attached villain attacks, the attack gains ranged." The current
/// replay describes that resolved ability as what it did, "This attack gains ranged"; the
/// journals record the whole printed text box in its place. Only that description is projected,
/// and only on a receipt whose recorded text holds that sentence; beside it the Experimental
/// Weapons deck is read in its recorded spelling (<see cref="FrozenAreaCompatibility"/>). Every
/// other field of every event, the RNG and the state fingerprints remain strict.
/// </summary>
internal static class FrozenEventCompatibility
{
    private const string Printed = "Printed instructions: ";
    private const string Sentence = "the attack gains ranged";
    private const string Current = "This attack gains ranged";

    public static void Require(IReadOnlyList<JsonElement> recorded, IReadOnlyList<GameEvent> actual, string context) =>
        JournalReplay.RequireEvents([.. recorded.Select(Described)], FrozenAreaCompatibility.Events(actual), context);

    private static JsonElement Described(JsonElement recorded)
    {
        if (recorded.ValueKind != JsonValueKind.Object
            || !recorded.TryGetProperty("kind", out var kind) || kind.GetString() != "AbilityWindowResult"
            || !recorded.TryGetProperty("description", out var description)
            || description.GetString() is not { } text
            || !text.StartsWith(Printed, StringComparison.Ordinal) || !text.Contains(Sentence, StringComparison.Ordinal))
            return recorded;
        var node = JsonNode.Parse(recorded.GetRawText())!.AsObject();
        node["description"] = Current;
        return JsonSerializer.SerializeToElement(node);
    }
}
