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

    /// <summary>Each row, area, product, ability row and macro the source's files define, as words a person can read.</summary>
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

        if (source.Abilities is { } abilities)
        {
            using var document = JsonDocument.Parse(abilities);
            defined.AddRange(Keys(document.RootElement, "macros").Select(key => $"macro '{key}'"));
            if (document.RootElement.TryGetProperty("cards", out var cards) && cards.ValueKind == JsonValueKind.Array)
            {
                defined.AddRange(cards.EnumerateArray()
                    .Where(card => card.ValueKind == JsonValueKind.Object
                        && card.TryGetProperty("card", out var code) && code.ValueKind == JsonValueKind.String)
                    .Select(card => $"the ability row of card '{card.GetProperty("card").GetString()}'"));
            }
        }

        return defined;
    }

    private static IEnumerable<string> Keys(JsonElement root, string section) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(section, out var found)
        && found.ValueKind == JsonValueKind.Object
            ? [.. found.EnumerateObject().Select(property => property.Name)]
            : [];
}
