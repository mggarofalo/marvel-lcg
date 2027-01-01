using System.Collections.Immutable;
using System.Text.Json;
using Marvel.Rules.State;

namespace Marvel.Content.Setup;

/// <summary>Reads the <c>areas</c> block of the setup dataset, refusing anything it does not know.</summary>
/// <remarks>
/// This block is strict where the campaign and hero rows are not: every key and
/// value comes from a closed set, so a fact the engine does not have is an
/// error when the dataset loads rather than a place that behaves plausibly and
/// wrongly. The schema is the engine's choice; <c>docs/setup-dataset.md</c>
/// states it.
/// </remarks>
internal static class AreaSetupReader
{
    private static readonly ImmutableArray<string> AreaKeys =
        ["name", "article", "rule", "kind", "scope", "face_up", "discard_pile", "contents"];

    private static readonly ImmutableArray<string> PileKeys = ["id", "name", "article", "receives"];
    private static readonly ImmutableArray<string> ReceivesKeys = ["type", "set", "owner"];

    /// <summary>Every declaration under the root's optional <c>areas</c> object, in file order.</summary>
    public static ImmutableArray<AreaSetup> Read(JsonElement root)
    {
        Once(root, "the setup dataset");
        if (!root.TryGetProperty("areas", out var section))
        {
            return [];
        }

        if (section.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("expected an object 'areas'");
        }

        return [.. section.EnumerateObject().Select(entry => Area(entry.Name, entry.Value))];
    }

    /// <summary>The ids a scenario row, encounter set or hero lists under its optional <c>areas</c> key.</summary>
    public static ImmutableArray<string> Brought(JsonElement declarer)
    {
        Once(declarer, "a scenario row, encounter set or hero");
        if (!declarer.TryGetProperty("areas", out var list))
        {
            return [];
        }

        if (list.ValueKind != JsonValueKind.Array
            || list.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String))
        {
            throw new JsonException("expected an array of declared area ids 'areas'");
        }

        return [.. list.EnumerateArray().Select(item => item.GetString()!)];
    }

    private static AreaSetup Area(string id, JsonElement element)
    {
        Known(element, AreaKeys, $"declared area '{id}'");
        foreach (string later in new[] { "face_up", "contents" })
        {
            if (element.TryGetProperty(later, out _))
            {
                throw new JsonException($"declared area '{id}' states '{later}', which is not implemented");
            }
        }

        var kind = Text(element, "kind", id) switch
        {
            "deck" => AreaKind.Deck,
            "pile" => AreaKind.Pile,
            var other => throw new JsonException($"declared area '{id}' has unknown kind '{other}'"),
        };
        var scope = Text(element, "scope", id) switch
        {
            "shared" => AreaScope.Shared,
            "identity" => AreaScope.Identity,
            var other => throw new JsonException($"declared area '{id}' has unknown scope '{other}'"),
        };
        var pile = element.TryGetProperty("discard_pile", out var paired) ? Pile(id, kind, paired) : null;
        string rule = Text(element, "rule", id);
        if (!rule.StartsWith("rr:", StringComparison.Ordinal) && !rule.StartsWith("pack:", StringComparison.Ordinal))
        {
            throw new JsonException($"declared area '{id}' cites '{rule}', which is neither an rr: nor a pack: id");
        }

        return new(
            new AreaDeclaration(id, Name(element, id), kind, scope)
            {
                Article = Article(element, id),
                DiscardPile = pile,
            },
            rule);
    }

    // The article is its own fact, so a name that repeats it would be written twice in a sentence.
    private static string Name(JsonElement element, string id)
    {
        string name = Text(element, "name", id);
        return name.StartsWith("the ", StringComparison.Ordinal)
            ? throw new JsonException($"declared area '{id}' has a name that begins with its article; state 'article' instead")
            : name;
    }

    private static DeclaredDiscardPile Pile(string deck, AreaKind kind, JsonElement element)
    {
        if (kind != AreaKind.Deck)
        {
            throw new JsonException($"declared area '{deck}' is not a deck and cannot have a discard pile");
        }

        string what = $"the discard pile of declared area '{deck}'";
        Known(element, PileKeys, what);
        if (!element.TryGetProperty("receives", out var receives))
        {
            throw new JsonException($"{what} does not state what it receives");
        }

        string where = deck + "' discard pile '" + (element.TryGetProperty("id", out _) ? Text(element, "id", deck) : "?");
        return new(Text(element, "id", deck), Name(element, where), Receives(what, receives), Article(element, where));
    }

    private static DiscardReceives Receives(string what, JsonElement element)
    {
        Known(element, ReceivesKeys, what);
        var read = new DiscardReceives(Kinds(what, element), PrintedSet(what, element), ScenarioOwned(what, element));
        return read.StatesACriterion ? read : throw new JsonException($"{what} states no card it receives");
    }

    private static ImmutableArray<CardKind> Kinds(string what, JsonElement element)
    {
        if (!element.TryGetProperty("type", out var types))
        {
            return [];
        }

        if (types.ValueKind != JsonValueKind.Array || types.GetArrayLength() == 0)
        {
            throw new JsonException($"{what} expects a non-empty array 'type'");
        }

        ImmutableArray<CardKind> kinds = [.. types.EnumerateArray().Select(type => Kind(what, type))];
        return kinds.Distinct().Count() == kinds.Length
            ? kinds
            : throw new JsonException($"{what} names a card type twice");
    }

    private static bool ScenarioOwned(string what, JsonElement element)
    {
        if (!element.TryGetProperty("owner", out var owner))
        {
            return false;
        }

        return owner.ValueKind == JsonValueKind.String && owner.GetString() == "scenario"
            ? true
            : throw new JsonException($"{what} has an unknown 'owner'; only \"scenario\" is known");
    }

    private static string? PrintedSet(string what, JsonElement element)
    {
        if (!element.TryGetProperty("set", out var printed))
        {
            return null;
        }

        return printed.ValueKind == JsonValueKind.String && printed.GetString()!.Length > 0
            ? printed.GetString()
            : throw new JsonException($"{what} expects a non-empty string 'set'");
    }

    private static CardKind Kind(string what, JsonElement type)
    {
        var kind = type.ValueKind == JsonValueKind.String ? CardCatalogJson.ToKind(type.GetString()!) : CardKind.Unknown;
        return kind != CardKind.Unknown ? kind : throw new JsonException($"{what} names an unknown card type {type.GetRawText()}");
    }

    private static string? Article(JsonElement element, string id)
    {
        if (!element.TryGetProperty("article", out _))
        {
            return null;
        }

        string article = Text(element, "article", id);
        return article == "the" ? article : throw new JsonException($"declared area '{id}' has unknown article '{article}'");
    }

    private static string Text(JsonElement element, string name, string id) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String && value.GetString()!.Length > 0
            ? value.GetString()!
            : throw new JsonException($"declared area '{id}' expects a non-empty string '{name}'");

    private static void Once(JsonElement element, string what)
    {
        if (element.ValueKind == JsonValueKind.Object
            && element.EnumerateObject().Count(property => property.NameEquals("areas")) > 1)
        {
            throw new JsonException($"{what} repeats key 'areas'");
        }
    }

    private static void Known(JsonElement element, ImmutableArray<string> keys, string what)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException($"{what} is not an object");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!keys.Contains(property.Name, StringComparer.Ordinal))
            {
                throw new JsonException($"{what} has unknown key '{property.Name}'");
            }

            if (!seen.Add(property.Name))
            {
                throw new JsonException($"{what} repeats key '{property.Name}'");
            }
        }
    }
}
