using System.Text.Json;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Tests;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Runs the membership property over every shipped ability that reads a pool outside play.</summary>
/// <remarks>
/// A generated program reads a deck only through its top card; a shipped ability also reads
/// what a deck holds, through <c>cardsIn</c>, <c>search</c> or <c>discardUntil</c>, in an
/// effect, a condition or an amount. Each such ability's effect, with its condition, is made
/// the mover's Action, as a generated program is, and its offer on each scene is compared with
/// the offer on the same scene whose hidden decks hold other cards. The ability's own trigger,
/// cost, form and limits are left out, so what is compared is what admission reads of the
/// effect and the condition: a cost such as a campaign card, or a Response's occurrence, would
/// otherwise keep it from being offered on any Core scene. That is our choice. An ability that
/// reads its trigger's occurrence is refused at load here, and is not exercised.
/// </remarks>
internal static class SoundnessShippedRows
{
    // The words that name a pool outside play, or read one: what a deck, a discard pile or a
    // set-aside pile holds; "in" is the field of select that names areas outside play. An ability
    // with any of them is probed. Which words is our choice; an ability that names a pool only as
    // a destination is probed too, and cannot fail.
    private static readonly HashSet<string> Pools = new(StringComparer.Ordinal)
    {
        "cardsIn", "in", "search", "topOf", "discardUntil", "discardUntilMinionEngaged", "anyDeck", "deck",
        "yourDeck", "ownerDeck", "encounterDeck", "auxiliaryDeck", "villainDeckOf", "invocationDeck",
        "discardPile", "yourDiscardPile", "encounterDiscardPile", "defeatedAllyInYourDiscardPile",
        "scenarioSetAside", "yourAsidePile", "yourAsideMinion", "yourAsideSideScheme",
    };

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Probed = new(() => [.. Abilities().SelectMany(Probe)]);

    /// <summary>Every cell of every probed ability: the scene, and <c>row(code/index)</c> as its program.</summary>
    internal static IReadOnlyList<SoundnessCell> Cells => Probed.Value;

    /// <summary>The abilities offered on at least one scene.</summary>
    internal static IReadOnlySet<string> Exercised => Probed.Value.Where(cell => cell.Outcome == SoundnessOutcome.Offered)
        .Select(cell => cell.Program.Name).ToHashSet(StringComparer.Ordinal);

    /// <summary>Each shipped ability whose effect or condition names a pool outside play.</summary>
    /// <remarks>Its program's effect is the ability's JSON, from which <see cref="Probe"/> takes the effect and condition.</remarks>
    internal static IReadOnlyList<SoundnessProgram> Abilities()
    {
        using var book = JsonDocument.Parse(File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")));
        var abilities = new List<SoundnessProgram>();
        foreach (var card in book.RootElement.GetProperty("cards").EnumerateArray())
        {
            int index = 0;
            foreach (var ability in card.GetProperty("abilities").EnumerateArray())
            {
                var read = ability.EnumerateObject().Where(field => field.Name is "effect" or "when");
                if (read.SelectMany(field => Words(field.Value)).Any(Pools.Contains))
                    abilities.Add(new($"row({card.GetProperty("card").GetString()}/{index})", ability.GetRawText(), Depth: 0));
                index++;
            }
        }
        return abilities;
    }

    private static IEnumerable<SoundnessCell> Probe(SoundnessProgram ability)
    {
        AbilityRunner runner;
        try
        {
            using var row = JsonDocument.Parse(ability.Effect);
            string? when = row.RootElement.TryGetProperty("when", out var condition) ? condition.GetRawText() : null;
            runner = new AbilityRunner(SoundnessBook.Program(row.RootElement.GetProperty("effect").GetRawText(), when, Macros.Value));
        }
        catch (AbilityException)
        {
            return SoundnessScenes.Names.Select(scene => new SoundnessCell(scene, ability, SoundnessOutcome.RefusedAtLoad, []));
        }
        return SoundnessScenes.Names.Select(scene => Compare(scene, ability, runner));
    }

    private static SoundnessCell Compare(string scene, SoundnessProgram ability, AbilityRunner runner)
    {
        var failures = new List<SoundnessFailure>();
        // Only membership is checked here; the other offer properties belong to the generated programs.
        var dealt = SoundnessScenes.Deal(scene, runner);
        var (offer, view) = SoundnessProbe.Offer(dealt.World, dealt.Find(new SceneCard(SoundnessBook.Mover)), runner, [], out bool raised);
        SoundnessProbe.CheckMembership(scene, runner, view, failures);
        var outcome = raised ? SoundnessOutcome.RaisedBeforeOffer
            : offer is null ? SoundnessOutcome.NotOffered : SoundnessOutcome.Offered;
        return new SoundnessCell(scene, ability, outcome, failures);
    }

    private static readonly Lazy<string> Macros = new(() =>
    {
        using var book = JsonDocument.Parse(File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")));
        return book.RootElement.GetProperty("macros").GetRawText();
    });

    private static IEnumerable<string> Words(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(field => Words(field.Value).Prepend(field.Name)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Words),
        JsonValueKind.String => [element.GetString()!],
        _ => [],
    };
}
