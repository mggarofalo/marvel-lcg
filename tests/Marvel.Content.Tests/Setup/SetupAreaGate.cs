using System.Text.Json;
using Marvel.Content.Setup;
using Marvel.Rules.State;
using Marvel.Tests;

namespace Marvel.Content.Tests.Setup;

/// <summary>What the parser cannot check about a declared area: that other datasets bear it out.</summary>
/// <remarks>
/// <c>datasets/setup/</c> is authored (AGENTS.md rule 8), so each declaration is
/// held to its authorities: the entry it cites exists, its printed name is
/// printed on a card or in that entry, and the set its discard pile asks for is
/// one some card prints. A card type is checked by the parser, which knows them all. The parser refuses everything it can decide alone.
/// </remarks>
internal static class SetupAreaGate
{
    /// <summary>One line per declaration that the vendored rules and the card dataset do not bear out.</summary>
    public static List<string> Violations(SetupCatalog setup, string cardsJson)
    {
        using var cards = JsonDocument.Parse(cardsJson);
        var printed = cards.RootElement.GetProperty("cards").EnumerateArray().Select(card => (
            Text: card.GetProperty("text_plain").GetString() ?? string.Empty,
            Set: card.GetProperty("set").GetString() ?? string.Empty)).ToList();
        var violations = new List<string>();
        foreach (var area in setup.Areas.All)
        {
            var declaration = area.Declaration;
            string? body = EntryBody(area.Rule);
            if (body is null)
            {
                violations.Add($"{declaration.Id}: rule '{area.Rule}' is not an entry of the vendored rules");
            }

            string[] texts = [.. printed.Select(card => card.Text), body ?? string.Empty];
            violations.AddRange(Unnamed(declaration.Id, declaration.Article, declaration.Name, texts, area.Rule));
            if (declaration.DiscardPile is not { } pile)
            {
                continue;
            }

            violations.AddRange(Unnamed(pile.Id, pile.Article, pile.Name, texts, area.Rule));
            if (pile.Receives.Set is { } set && !printed.Any(card => card.Set == set))
            {
                violations.Add($"{pile.Id}: no card prints the set '{set}'");
            }
        }

        return violations;
    }

    private static IEnumerable<string> Unnamed(string id, string? article, string name, string[] texts, string rule)
    {
        string phrase = article is null ? name : article + " " + name;
        if (!texts.Any(text => text.Contains(phrase, StringComparison.Ordinal)))
        {
            yield return $"{id}: '{phrase}' is printed on no card and not in '{rule}'";
        }
    }

    // `rr:<slug>` is datasets/rules-reference/entries/<slug>.md and
    // `pack:<pack>:<slug>` is datasets/rules-packs/<pack>/<slug>.md.
    private static string? EntryBody(string rule)
    {
        string[] parts = rule.Split(':');
        string? path = parts switch
        {
            ["rr", var slug] => RepositoryPaths.Dataset("rules-reference", "entries", slug + ".md"),
            ["pack", var pack, var slug] => RepositoryPaths.Dataset("rules-packs", pack, slug + ".md"),
            _ => null,
        };
        return path is not null && File.Exists(path) ? File.ReadAllText(path) : null;
    }
}
