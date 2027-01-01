using System.Text.Json;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Cards;

/// <summary>
/// Characterises the authored book against the one attack-recipient shape that
/// still raises: simultaneous attack damage reaching, after the attack's
/// initiation, an enemy whose attachment answers its host being attacked.
/// </summary>
/// <remarks>
/// A later recipient of separately placed attack damage is announced by its own
/// attack-initiated occurrence. Simultaneous placement is not, so
/// <c>AbilityAttackRecipients.RequireNoSimultaneousLateAnswer</c> raises there.
/// These facts keep every authored card, admitted or not, away from it: the only
/// simultaneous recipients reached after initiation are minions, and every
/// "when [host] is attacked" attachment a player attack can reach attaches to a
/// villain.
/// </remarks>
public sealed class AttackedHostTriggerReachTests
{
    private static readonly string[] SimultaneousSelectors = ["""{"bound":"struck"}""", """{"bound":"stung"}""", """{"use":{"minions":{}}}"""];

    [Fact]
    [Rule("rr:attack-player-ability-type.5")]
    public void EveryAttachmentAnsweringItsHostBeingAttackedAttachesToAVillain()
    {
        var villains = VillainTitles();
        var rows = Rows().Where(row => row.TryGetProperty("abilities", out var abilities)
            && abilities.EnumerateArray().Any(AnswersHostAttack)).ToArray();

        // The Accused (90003) attaches to a hero and answers only an enemy's attack
        // (an actor of kind villain or minion); a player attack's recipients are enemies, so it never
        // answers one. Every other such attachment attaches to a villain.
        Assert.Equal(["04104", "11014", "90003"], rows.Select(row => row.GetProperty("card").GetString()).Order());
        foreach (var row in rows.Where(row => !row.GetProperty("abilities").EnumerateArray()
            .Where(AnswersHostAttack).All(ability => ability.GetProperty("trigger").TryGetProperty("actor", out var actor)
                && actor.GetRawText().Replace(" ", "") == """{"kind":["villain","minion"]}""")))
        {
            var attachTo = row.GetProperty("attachTo");
            bool villain = attachTo.ValueKind == JsonValueKind.String
                ? attachTo.GetString() == "theVillain"
                : attachTo.TryGetProperty("select", out var select) && select.TryGetProperty("title", out var title)
                    && select.EnumerateObject().Count() == 1 && villains.Contains(title.GetString()!);
            Assert.True(villain, $"{row.GetProperty("card").GetString()} attaches to {attachTo}");
        }
    }

    [Fact]
    [Rule("rr:attack-player-ability-type.5")]
    public void SimultaneousAttackDamageReachesOnlyDeclaredRecipientsOrMinions()
    {
        // One instruction over a selection that can keep several cards is one simultaneous
        // placement; a binding names one card and is written as a word.
        var selectors = Rows().SelectMany(row => Nodes(row))
            .Where(node => node.ValueKind == JsonValueKind.Object && node.TryGetProperty("attack", out _))
            .SelectMany(node => Nodes(node.GetProperty("attack")))
            .Where(node => node.ValueKind == JsonValueKind.Object && node.TryGetProperty("dealDamage", out var damage)
                && damage.GetProperty("cards").ValueKind == JsonValueKind.Object)
            .Select(node => JsonSerializer.Serialize(node.GetProperty("dealDamage").GetProperty("cards")))
            .Distinct().Order().ToArray();

        Assert.Equal(SimultaneousSelectors.Order(), selectors);
    }

    private static bool AnswersHostAttack(JsonElement ability) =>
        ability.GetProperty("trigger") is var trigger
        && (trigger.TryGetProperty("event", out var name) && name.GetString() == "WhenAttackInitiated"
            || trigger.TryGetProperty("also", out var also) && also.GetString() == "WhenAttackInitiated")
        && trigger.TryGetProperty("target", out var target)
        && target.ValueKind == JsonValueKind.String && target.GetString() == "attachedTo";

    private static IEnumerable<JsonElement> Nodes(JsonElement element)
    {
        yield return element;
        IEnumerable<JsonElement> children = element.ValueKind switch
        {
            JsonValueKind.Object => element.EnumerateObject().Select(property => property.Value),
            JsonValueKind.Array => element.EnumerateArray(),
            _ => [],
        };
        foreach (var child in children)
            foreach (var node in Nodes(child)) yield return node;
    }

    private static JsonElement[] Rows()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")));
        return [.. json.RootElement.GetProperty("cards").EnumerateArray().Select(row => row.Clone())];
    }

    private static HashSet<string> VillainTitles()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));
        return [.. json.RootElement.GetProperty("cards").EnumerateArray()
            .Where(card => card.GetProperty("type").GetString() == "Villain")
            .Select(card => card.GetProperty("name").GetString()!)];
    }
}
