using System.Collections.Immutable;
using System.Text.Json;

namespace Marvel.Content.Setup;

/// <summary>Reads the <c>products</c> block of the setup dataset, refusing anything it does not know.</summary>
/// <remarks>
/// Strict: every key comes from a closed set, so a fact the engine does not
/// have is an error when the dataset loads. This reader holds a product to its
/// own shape only. Whether what it names exists, and whether another product
/// names it too, is <see cref="ProductAdmission"/>'s question, because the
/// answer depends on the other content loaded with it.
/// </remarks>
internal static class ProductSetupReader
{
    private static readonly ImmutableArray<string> Keys =
        ["name", "packs", "faces", "heroes", "campaigns", "encounter_sets"];

    /// <summary>Every product under the root's optional <c>products</c> object, in file order.</summary>
    public static ImmutableArray<ProductSetup> Read(JsonElement root)
    {
        if (root.EnumerateObject().Count(property => property.NameEquals("products")) > 1)
        {
            throw new JsonException("the setup dataset repeats key 'products'");
        }

        if (!root.TryGetProperty("products", out var section))
        {
            return [];
        }

        if (section.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("expected an object 'products'");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var products = ImmutableArray.CreateBuilder<ProductSetup>();
        foreach (var entry in section.EnumerateObject())
        {
            if (!ids.Add(entry.Name))
            {
                throw new JsonException($"duplicate product identity '{entry.Name}'");
            }

            products.Add(Product(entry.Name, entry.Value));
        }

        return products.ToImmutable();
    }

    private static ProductSetup Product(string id, JsonElement element)
    {
        // The id grammar is the engine's choice, and the one declared areas use.
        if (!WellFormed(id))
        {
            throw new JsonException($"product id '{id}' is not a lower-case letter followed by lower-case letters, digits or '_'");
        }

        string what = $"product '{id}'";
        Known(element, what);
        var product = new ProductSetup(id, Name(element, what),
            List(element, "packs", what), List(element, "faces", what), List(element, "heroes", what),
            List(element, "campaigns", what), List(element, "encounter_sets", what));
        return product.Packs.IsEmpty && product.Faces.IsEmpty
            ? throw new JsonException($"{what} holds no face: it states neither 'packs' nor 'faces'")
            : product;
    }

    private static bool WellFormed(string id) =>
        id.Length > 0 && id[0] is >= 'a' and <= 'z'
        && id.All(letter => letter is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_');

    private static void Known(JsonElement element, string what)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException($"{what} is not an object");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!Keys.Contains(property.Name, StringComparer.Ordinal))
            {
                throw new JsonException($"{what} has unknown key '{property.Name}'");
            }

            if (!seen.Add(property.Name))
            {
                throw new JsonException($"{what} repeats key '{property.Name}'");
            }
        }
    }

    private static string Name(JsonElement element, string what) =>
        element.TryGetProperty("name", out var value) && value.ValueKind == JsonValueKind.String
        && value.GetString()!.Length > 0
            ? value.GetString()!
            : throw new JsonException($"{what} expects a non-empty string 'name'");

    // An absent list and an empty one say the same thing, so the empty one is refused:
    // one fact has one spelling.
    private static ImmutableArray<string> List(JsonElement element, string name, string what)
    {
        if (!element.TryGetProperty(name, out var list))
        {
            return [];
        }

        if (list.ValueKind != JsonValueKind.Array || list.GetArrayLength() == 0
            || list.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String || item.GetString()!.Length == 0))
        {
            throw new JsonException($"{what} expects a non-empty array of non-empty strings '{name}'");
        }

        ImmutableArray<string> items = [.. list.EnumerateArray().Select(item => item.GetString()!)];
        return items.Distinct(StringComparer.Ordinal).Count() == items.Length
            ? items
            : throw new JsonException($"{what} repeats an entry of '{name}'");
    }
}
