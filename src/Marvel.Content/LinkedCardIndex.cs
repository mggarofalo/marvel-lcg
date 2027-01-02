namespace Marvel.Content;

/// <summary>The reverse of each card's <c>linked_to</c> list: the linked cards a face brings.</summary>
internal static class LinkedCardIndex
{
    // Setup asks this for every dealt face, so the index is built once for a catalogue.
    // Each list is in ordinal code order and names a linked card once, however often
    // its LinkedTo repeats it.
    internal static IReadOnlyDictionary<string, string[]> Of(
        IReadOnlyDictionary<string, CardCatalogEntry> cards) =>
        cards
            .SelectMany(entry => entry.Value.LinkedTo.Distinct(StringComparer.Ordinal)
                .Select(bringing => (Bringing: bringing, Linked: entry.Key)))
            .GroupBy(pair => pair.Bringing, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(pair => pair.Linked).Order(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);
}
