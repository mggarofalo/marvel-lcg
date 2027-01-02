using System.Text.Json;
using Marvel.Rules.State;

namespace Marvel.Content;

/// <summary>Reads the card rows a content source adds beside the shipped card dataset.</summary>
/// <remarks>
/// <para>
/// The shipped card dataset is generated and held by its own gate, so its reader
/// is lenient. A source's rows are written by hand, so this reader is strict: a
/// row that looked accepted and was read as less than it says would be a card
/// that quietly does less than it prints. Every rule here is the engine's
/// choice; no rule of the game decides it.
/// </para>
/// <para>
/// A fragment is an object with a <c>cards</c> array and no other key. A row
/// has the shipped shape. It must carry <c>card_id</c>, <c>name</c>,
/// <c>type</c> and <c>pack</c>. It may carry <c>subname</c>, <c>set</c>,
/// <c>traits</c>, <c>attributes</c>, <c>text_plain</c>, <c>text</c>,
/// <c>linked_to</c> and <c>stat_annotations</c>; any other key is refused.
/// Everything else the engine reads of a card it derives from those, exactly as
/// it does for a shipped row: keywords, printed stats, counter types and
/// maximums, form and play restrictions, and whether the text box prints a
/// Boost, When Defeated or When Completed ability.
/// </para>
/// <para>
/// Sources only add. A row may not reuse a card id the catalogue already has,
/// and may not use a pack code the catalogue already prints, so a product that
/// holds a pack cannot grow and a printed encounter set cannot gain a card. A
/// row's <c>linked_to</c> may name only rows of its own fragment, so a source
/// cannot link a card to one it did not bring.
/// </para>
/// </remarks>
internal static class SourceCardRows
{
    /// <summary>The catalogue's rows and every fragment's, as one catalogue.</summary>
    /// <exception cref="JsonException">A fragment or a row does not hold up.</exception>
    internal static IReadOnlyDictionary<string, CardCatalogEntry> Add(
        IReadOnlyDictionary<string, CardCatalogEntry> catalogue, IReadOnlyList<string> fragments)
    {
        // The attribute names the catalogue already prints are the ones the engine reads;
        // a name outside them would be carried and never read.
        var attributes = catalogue.Values.SelectMany(entry => entry.Attributes.Keys).ToHashSet(StringComparer.Ordinal);
        var merged = new Dictionary<string, CardCatalogEntry>(catalogue, StringComparer.Ordinal);
        foreach (string fragment in fragments)
        {
            var packs = merged.Values.Select(entry => entry.Pack).ToHashSet(StringComparer.Ordinal);
            var rows = Read(fragment, attributes);
            foreach (var (id, entry) in rows)
            {
                if (packs.Contains(entry.Pack))
                    throw new JsonException($"card '{id}' names pack '{entry.Pack}', which other content already prints");
                foreach (string bringing in entry.LinkedTo.Where(bringing => bringing == id || !rows.ContainsKey(bringing)))
                    throw new JsonException($"card '{id}' is linked to '{bringing}', which is not another card of the same source");
                if (!merged.TryAdd(id, entry))
                    throw new JsonException($"duplicate card identity '{id}'");
            }
        }

        return merged;
    }

    private static Dictionary<string, CardCatalogEntry> Read(string fragment, HashSet<string> attributes)
    {
        using var document = JsonDocument.Parse(fragment);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("cards", out JsonElement array) || array.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("a card fragment has no 'cards' array");
        }

        foreach (JsonProperty property in root.EnumerateObject().Where(property => property.Name != "cards"))
            throw new JsonException($"a card fragment has unknown key '{property.Name}'");

        var rows = new Dictionary<string, CardCatalogEntry>(StringComparer.Ordinal);
        foreach (JsonElement row in array.EnumerateArray())
        {
            string id = Id(row);
            Check(row, id, attributes);
            if (!rows.TryAdd(id, CardCatalogJson.ReadEntry(row)))
                throw new JsonException($"duplicate card identity '{id}'");
        }

        return rows;
    }

    private static string Id(JsonElement row)
    {
        if (row.ValueKind != JsonValueKind.Object
            || !row.TryGetProperty("card_id", out JsonElement value) || value.ValueKind != JsonValueKind.String)
        {
            throw new JsonException("a card row has no 'card_id'");
        }

        // A card spec joins two faces with a comma, so an id never holds one.
        string id = value.GetString()!;
        return IsWord(id, firstMayBeDigit: true)
            ? id
            : throw new JsonException(
                $"card id '{id}' is not lower-case letters, digits or '_', starting with a letter or digit, at most 64 characters");
    }

    private static void Check(JsonElement row, string id, HashSet<string> attributes)
    {
        foreach (JsonProperty property in row.EnumerateObject().Where(property => !IsRowKey(property.Name)))
            throw new JsonException($"card '{id}' has unknown key '{property.Name}'");

        if (Text(row, id, "name", required: true).Length == 0)
            throw new JsonException($"card '{id}' has an empty 'name'");
        string type = Text(row, id, "type", required: true);
        if (CardCatalogJson.ToKind(type) == CardKind.Unknown)
            throw new JsonException($"card '{id}' has type '{type}', which is not a card type the engine reads");
        string pack = Text(row, id, "pack", required: true);
        if (!IsWord(pack, firstMayBeDigit: false))
            throw new JsonException(
                $"card '{id}' has pack '{pack}', which is not a lower-case letter followed by lower-case letters, digits or '_'");
        _ = Text(row, id, "subname", required: false);
        _ = Text(row, id, "set", required: false);
        _ = Text(row, id, "text_plain", required: false);

        // The engine reads the plain text for what a card prints; the marked-up text is for
        // display, and alone it would leave the engine reading an empty text box.
        if (row.TryGetProperty("text", out _) && !row.TryGetProperty("text_plain", out _))
            throw new JsonException($"card '{id}' has 'text' and no 'text_plain'");
        _ = Text(row, id, "text", required: false);

        // Traits are printed in capitals, and an ability row names a trait by that spelling.
        foreach (string trait in Texts(row, id, "traits")
            .Where(trait => trait.Length == 0 || trait.Any(char.IsLower)))
        {
            throw new JsonException($"card '{id}' has trait '{trait}', which is not written in capitals as printed");
        }

        _ = Texts(row, id, "linked_to");
        foreach (JsonProperty attribute in Object(row, id, "attributes"))
        {
            if (!attributes.Contains(attribute.Name))
                throw new JsonException($"card '{id}' has attribute '{attribute.Name}', which the engine does not read");
            if (attribute.Value.ValueKind != JsonValueKind.String)
                throw new JsonException($"card '{id}' has attribute '{attribute.Name}' that is not a string");
        }

        foreach (JsonProperty annotation in Object(row, id, "stat_annotations"))
        {
            if (!attributes.Contains(annotation.Name))
                throw new JsonException($"card '{id}' has stat annotation '{annotation.Name}', which the engine does not read");
            CheckAnnotation(annotation, id);
        }
    }

    private static void CheckAnnotation(JsonProperty annotation, string id)
    {
        if (annotation.Value.ValueKind != JsonValueKind.Object)
            throw new JsonException($"card '{id}' has stat annotation '{annotation.Name}' that is not an object");
        foreach (JsonProperty fact in annotation.Value.EnumerateObject())
        {
            bool fits = fact.Name == "value"
                ? fact.Value.ValueKind == JsonValueKind.String && fact.Value.GetString()!.Length > 0
                : fact.Name is "special_star" or "per_player" && fact.Value.ValueKind is JsonValueKind.True or JsonValueKind.False;
            if (!fits)
                throw new JsonException($"card '{id}' has stat annotation '{annotation.Name}' with a '{fact.Name}' the engine does not read");
        }
    }

    private static string Text(JsonElement row, string id, string key, bool required)
    {
        if (!row.TryGetProperty(key, out JsonElement value))
            return required ? throw new JsonException($"card '{id}' has no '{key}'") : string.Empty;
        return value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : throw new JsonException($"card '{id}' has a '{key}' that is not a string");
    }

    private static List<string> Texts(JsonElement row, string id, string key)
    {
        if (!row.TryGetProperty(key, out JsonElement value)) return [];
        if (value.ValueKind != JsonValueKind.Array
            || value.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String))
        {
            throw new JsonException($"card '{id}' has a '{key}' that is not a list of strings");
        }

        return [.. value.EnumerateArray().Select(item => item.GetString()!)];
    }

    private static IEnumerable<JsonProperty> Object(JsonElement row, string id, string key)
    {
        if (!row.TryGetProperty(key, out JsonElement value)) return [];
        return value.ValueKind == JsonValueKind.Object
            ? [.. value.EnumerateObject()]
            : throw new JsonException($"card '{id}' has a '{key}' that is not an object");
    }

    private static bool IsRowKey(string key) => key is "card_id" or "name" or "subname" or "type" or "traits"
        or "attributes" or "text" or "text_plain" or "pack" or "set" or "linked_to" or "stat_annotations";

    private static bool IsWord(string text, bool firstMayBeDigit) =>
        text is { Length: > 0 and <= 64 }
        && (text[0] is >= 'a' and <= 'z' || (firstMayBeDigit && text[0] is >= '0' and <= '9'))
        && text.All(character => character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_');
}
