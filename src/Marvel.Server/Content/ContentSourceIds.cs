using System.Text.Json;

namespace Marvel.Server;

/// <summary>Names everything a content source defines, so that two sources defining one thing can be told apart from one.</summary>
internal static class ContentSourceIds
{
    private static readonly (string Section, string What)[] SetupSections =
    [
        ("areas", "area"), ("campaigns", "campaign"), ("heroes", "hero"),
        ("encounter_sets", "encounter set"), ("products", "product"),
    ];

    /// <summary>Each card, pack code, row, area, product, ability row and macro the source's files define, as words a person can read.</summary>
    /// <remarks>Read from files that have already been parsed strictly, so a shape this does not expect defines nothing.</remarks>
    internal static IEnumerable<string> Defined(ContentSource source)
    {
        var defined = new List<string>();
        if (source.Setup is { } setup)
        {
            using var document = JsonDocument.Parse(setup);
            foreach (var (section, what) in SetupSections)
            {
                defined.AddRange(Keys(document.RootElement, section).Select(key => $"{what} '{key}'"));
            }
        }

        if (source.Cards is { } printed)
        {
            // Two sources may not print one card id, nor share a pack code: a product that
            // holds a pack holds every card printed with it.
            using var document = JsonDocument.Parse(printed);
            var rows = Rows(document.RootElement).ToList();
            defined.AddRange(Strings(rows, "card_id").Select(id => $"card '{id}'"));
            defined.AddRange(Strings(rows, "pack").Distinct(StringComparer.Ordinal).Select(pack => $"pack '{pack}'"));
        }

        if (source.Abilities is { } abilities)
        {
            using var document = JsonDocument.Parse(abilities);
            defined.AddRange(Keys(document.RootElement, "macros").Select(key => $"macro '{key}'"));
            defined.AddRange(Strings(Rows(document.RootElement), "card").Select(code => $"the ability row of card '{code}'"));
        }

        return defined;
    }

    private static IEnumerable<JsonElement> Rows(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty("cards", out var cards)
        && cards.ValueKind == JsonValueKind.Array
            ? [.. cards.EnumerateArray().Where(card => card.ValueKind == JsonValueKind.Object)]
            : [];

    private static IEnumerable<string> Strings(IEnumerable<JsonElement> rows, string key) =>
        [.. rows.Where(row => row.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String)
            .Select(row => row.GetProperty(key).GetString()!)];

    private static IEnumerable<string> Keys(JsonElement root, string section) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(section, out var found)
        && found.ValueKind == JsonValueKind.Object
            ? [.. found.EnumerateObject().Select(property => property.Name)]
            : [];
}
