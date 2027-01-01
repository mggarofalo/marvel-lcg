using System.Text.Json;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Tests;

namespace Marvel.Content.Tests.Soundness;

/// <summary>A held-out card's class, computed from its row rather than set by hand.</summary>
/// <remarks>
/// Class a: the row loads, its every DSL word is a kernel or structure word in the vocabulary
/// ledger, and its reading records no missing primitive. Class c: it loads and uses a legacy
/// word. Class d: it does not load, or its reading records a primitive no word provides. The
/// row's words are its field names and the string values that are ledger words; any other
/// value is data the words carry, a title, a trait or an event. The rule is our choice.
/// </remarks>
internal sealed record HeldOutClass(string Class, IReadOnlyList<string> Legacy, string? Refusal)
{
    // Each ledger line's class and word: 'kernel <word> ...', 'structure <word> ...', 'legacy <word>'.
    // DslVocabularyLedger in Marvel.Architecture.Tests holds the rest of each line to its form.
    private static readonly Lazy<Dictionary<string, string>> Ledger = new(() => File.ReadAllLines(
            RepositoryPaths.Repository("tests", "Marvel.Architecture.Tests", "dsl-vocabulary.txt"))
        .Select(line => line.Split(' '))
        .Where(fields => fields.Length >= 2 && fields[0] is "kernel" or "structure" or "legacy")
        .ToDictionary(fields => fields[1], fields => fields[0], StringComparer.Ordinal));

    internal static HeldOutClass Of(JsonElement card)
    {
        string row = card.GetProperty("row").GetRawText();
        var legacy = Words(card.GetProperty("row"))
            .Where(word => Ledger.Value.GetValueOrDefault(word) == "legacy")
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        string? refusal = RefusalOf(row);
        bool missing = card.GetProperty("missing").GetArrayLength() > 0;
        string grade = refusal is not null || missing ? "d" : legacy.Count > 0 ? "c" : "a";
        return new(grade, legacy, refusal);
    }

    private static string? RefusalOf(string row)
    {
        try
        {
            _ = new AbilityRunner(AbilityLowering.Book(AbilityCatalog.Parse(row)));
            return null;
        }
        catch (AbilityException error)
        {
            return error.Message;
        }
    }

    private static IEnumerable<string> Words(JsonElement element) => element.ValueKind switch
    {
        // A name a row gives a choice is the row's own data, whatever word it happens to equal.
        // So is what a card prints: a title, a trait, and the type of a form a "[type] form"
        // keyword grants (rr:form-change-form.6), which no rule closes to a set. So is the id of a
        // declared area, which the setup dataset gives.
        JsonValueKind.Object => element.EnumerateObject().SelectMany(field =>
            field.Name is "as" or "bound" or "title" or "trait" or "form" or "area" && field.Value.ValueKind == JsonValueKind.String
                ? [field.Name] : Words(field.Value).Prepend(field.Name)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Words),
        JsonValueKind.String => [element.GetString()!],
        _ => [],
    };
}
