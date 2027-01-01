using System.Text.Json;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Dsl;

internal static class AbilityJsonReader
{
    // The field states the printed sentence "enters play with N T counters" (rr:all-purpose-counter:
    // "Card abilities can create and define a number of different counter types"). The Uses keyword
    // is not written here: it is a fact of the card (rr:uses-x-type), read by Reveal.Uses. That the
    // count is a number or a per-player number and nothing else is our choice: the pool is placed as
    // the card enters, before it can ask the board anything.
    internal static CardCounterPool StartingCounters(JsonElement element, string card)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw new AbilityException(
                $"card '{card}' gives 'startingCounters' a non-object value");
        }
        // The keys this field once took (a type, a Uses flag, a per-player flag, an addition) are the
        // likeliest unknown ones, so the refusal says where the Uses keyword is stated.
        foreach (string unknown in element.EnumerateObject().Select(key => key.Name)
            .Where(name => !AbilityCatalog.StartingCounterKeys.Contains(name)))
        {
            throw new AbilityException(
                $"starting counters on '{card}' have an unknown key '{unknown}': the field takes 'counter' and "
                + "'count' only. Uses is read from the card's keyword, so a card that prints Uses writes no startingCounters");
        }

        string counter = Text(element, "counter")
            ?? throw new AbilityException(
                $"starting counters on '{card}' have no string 'counter'");
        // A lower-case name also keeps out allPurpose, the word a removal uses for "any counter
        // this card holds" (rr:all-purpose-counter.2): a pool named that would define no type.
        if (counter.Length == 0
            || counter.Any(letter => !char.IsLower(letter) && letter != '-'))
        {
            throw new AbilityException(
                $"starting counters on '{card}' need a lower-case 'counter' name");
        }
        if (!element.TryGetProperty("count", out var count))
        {
            throw new AbilityException(
                $"starting counters on '{card}' need a positive integer 'count' or a 'perPlayer' count");
        }

        return count.ValueKind == JsonValueKind.Object
            ? new CardCounterPool(counter, 0, PerPlayerCount(count, card), Uses: false)
            : new CardCounterPool(counter, Positive(count, card), 0, Uses: false);
    }

    private static int PerPlayerCount(JsonElement count, string card) =>
        count.EnumerateObject().Count() == 1 && count.TryGetProperty("perPlayer", out var each)
            ? Positive(each, card)
            : throw new AbilityException(
                $"starting counters on '{card}' need a positive integer 'count' or a 'perPlayer' count");

    private static int Positive(JsonElement number, string card) =>
        number.ValueKind == JsonValueKind.Number && number.TryGetInt32(out int count) && count > 0
            ? count
            : throw new AbilityException(
                $"starting counters on '{card}' need a positive integer 'count' or a 'perPlayer' count");

    internal static JsonDocument Read(string json)
    {
        try
        {
            return JsonDocument.Parse(json);
        }
        catch (JsonException failure)
        {
            throw new AbilityException("the ability dataset is not JSON", failure);
        }
    }

    internal static CardAbility Ability(string card, string cardName, JsonElement element)
    {
        Refuse(element, AbilityCatalog.AbilityKeys, $"an ability on '{card}'");
        var trigger = AbilityTriggerReader.Read(element, card);
        var effect = Effect(element, card);
        string printedResources = PrintedResources(element, card, trigger.Timing, effect);

        return new CardAbility(
            card,
            Text(element, "name") ?? cardName,
            trigger,
            effect,
            element.TryGetProperty("cost", out var cost) ? Node(cost, card) : null,
            AbilityLimit.ReadCount(element),
            element.TryGetProperty("when", out var condition) ? Node(condition, card) : null,
            Flag(element, "anyPlayer", card),
            Labels(element, card),
            printedResources,
            Maximum(element, card))
        {
            LimitPeriod = element.TryGetProperty("limitPerPhase", out _) ? AbilityLimitPeriod.Phase : AbilityLimitPeriod.Round,
            Named = Text(element, "name") is not null,
            ResourceRestriction = AbilityResourceRestriction.Read(element, trigger.Timing),
            PrintedCostResource = AbilityPrintedCostResource.Read(element),
        };
    }

    private static AbilityNode Effect(JsonElement element, string card)
    {
        if (!element.TryGetProperty("effect", out var effect))
        {
            throw new AbilityException($"an ability on '{card}' has no 'effect'");
        }
        return Node(effect, card);
    }

    private static string PrintedResources(
        JsonElement element, string card, AbilityType type, AbilityNode effect)
    {
        if (!element.TryGetProperty("printedResources", out var declared)) return string.Empty;
        // The declaration and the generate it must match are both resource types by name.
        string printedResources = ResourceTypes(Value(declared, card), card)
            ?? throw new AbilityException($"'{card}' declares an unknown printed text-box resource");
        if (type != AbilityType.Resource
            || effect.Kind != "generate"
            || !string.Equals(
                ResourceTypes(effect.Argument, card), printedResources, StringComparison.Ordinal))
        {
            throw new AbilityException(
                $"'{card}' may declare printed text-box resources only on a matching "
                + "fixed resource ability");
        }
        return printedResources;
    }

    private static string? ResourceTypes(AbilityValue value, string card)
    {
        try
        {
            return AbilityResourceLowering.ResourceTypes(value, new AbilityLocation(card, 0, "printedResources"));
        }
        catch (AbilityException)
        {
            return null;
        }
    }

    internal static AbilityMaximum? Maximum(JsonElement ability, string card)
    {
        var written = new[]
        {
            (Key: "maxPerRound", Period: MaximumPeriod.Round),
            (Key: "maxPerPhase", Period: MaximumPeriod.Phase),
            (Key: "maxPerAttack", Period: MaximumPeriod.Attack),
            (Key: "maxPerActivation", Period: MaximumPeriod.Activation),
            (Key: "maxPerInstance", Period: MaximumPeriod.Instance),
        }
            .Where(candidate => ability.TryGetProperty(candidate.Key, out _))
            .ToList();
        if (written.Count > 1)
        {
            throw new AbilityException($"'{card}' gives one ability several maxima");
        }
        if (written.Count == 0)
        {
            return null;
        }

        var maximum = written[0];
        long amount = ability.GetProperty(maximum.Key).GetInt64();
        if (amount <= 0)
        {
            throw new AbilityException($"'{card}' gives an ability a non-positive maximum");
        }
        return new AbilityMaximum(amount, maximum.Period);
    }

    internal static List<string> Labels(JsonElement ability, string card)
    {
        if (!ability.TryGetProperty("labels", out var labels))
        {
            return [];
        }
        if (labels.ValueKind != JsonValueKind.Array)
        {
            throw new AbilityException($"'{card}' gives 'labels' a non-array value");
        }

        var parsed = new List<string>();
        foreach (var label in labels.EnumerateArray())
        {
            if (label.ValueKind != JsonValueKind.String)
            {
                throw new AbilityException($"'{card}' gives 'labels' a non-string value");
            }
            string normalized = label.GetString()!.ToLowerInvariant() switch
            {
                "attack" => BasicPowers.AttackVerb,
                "defense" => Attack.DefenseVerb,
                "thwart" => BasicPowers.ThwartVerb,
                var unknown => throw new AbilityException(
                    $"'{card}' has unknown labeled-ability type '{unknown}'"),
            };
            if (!parsed.Contains(normalized, StringComparer.Ordinal))
            {
                parsed.Add(normalized);
            }
        }
        if (parsed.Count == 0)
        {
            throw new AbilityException($"'{card}' gives 'labels' an empty array");
        }
        return parsed;
    }

    /// <summary>One node: a value with exactly one named operation in it.</summary>
    internal static AbilityNode Node(JsonElement element, string card)
    {
        try
        {
            return AbilityNode.Of(Value(element, card));
        }
        catch (AbilityException failure)
        {
            throw new AbilityException($"'{card}': {failure.Message}", failure);
        }
    }

    /// <summary>
    /// One value, structurally. Nothing here knows the vocabulary.
    /// </summary>
    /// <remarks>
    /// An object stays an object. Whether a given object is a node or a map of
    /// fields is a question only the interpreter can answer — see
    /// <see cref="AbilityValue.Map"/>.
    /// </remarks>
    internal static AbilityValue Value(JsonElement element, string card) => element.ValueKind switch
    {
        JsonValueKind.Number => new AbilityValue.Number(element.GetInt64()),
        JsonValueKind.String => new AbilityValue.Word(element.GetString()!),
        JsonValueKind.Array => new AbilityValue.List(
            [.. element.EnumerateArray().Select(item => Value(item, card))]),
        JsonValueKind.Object => new AbilityValue.Map(
            element.EnumerateObject().ToDictionary(
                property => property.Name,
                property => Value(property.Value, card),
                StringComparer.Ordinal)),
        _ => throw new AbilityException(
            $"'{card}' has a {element.ValueKind} where a value was expected"),
    };

    internal static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    internal static bool Flag(JsonElement element, string name, string card)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return false;
        }

        if (value.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            return value.GetBoolean();
        }

        throw new AbilityException($"'{card}' gives '{name}' a non-boolean value");
    }

    internal static void Refuse(JsonElement element, IReadOnlySet<string> known, string what)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (!known.Contains(property.Name))
            {
                throw new AbilityException(
                    $"{what} carries '{property.Name}', which nothing reads. Known: "
                    + string.Join(", ", known.Order(StringComparer.Ordinal)));
            }
        }
    }
}
