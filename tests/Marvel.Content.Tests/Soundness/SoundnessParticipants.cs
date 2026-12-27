using System.Text.Json;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Content.Tests.Soundness;

/// <summary>The harness's own record of the cards an occurrence names, and whether a role written on a trigger holds of them.</summary>
/// <remarks>
/// <para>
/// The engine matches a role against facts it captured (<c>OccurrenceRoleCapture</c>). This
/// reads the board itself, at the deal and each time the game stops, and never the engine's
/// capture, so the two answers are independent. It follows the contract the capture states:
/// an actor's or target's kind, owner and controller are those it had when its occurrence was
/// first seen; a subject's are read as each window opens; title and traits are read as each
/// window opens; and a card that has left play keeps what was last read of it in play
/// (rr:leaves-play.1: the card that left is "a new copy").
/// </para>
/// <para>
/// A card that was never in play and lies facedown has no public facts, so a role that needs
/// them is undecided and nothing is expected of it here; the hidden-information properties
/// hold such a window instead.
/// </para>
/// </remarks>
internal sealed class SoundnessParticipants
{
    private static readonly Dictionary<string, CardKind> Kinds = new(StringComparer.Ordinal)
    {
        ["ally"] = CardKind.Ally, ["minion"] = CardKind.Minion, ["villain"] = CardKind.EncounterVillain,
        ["hero"] = CardKind.Hero, ["alterEgo"] = CardKind.AlterEgo, ["treachery"] = CardKind.Treachery,
        ["mainScheme"] = CardKind.MainScheme, ["sideScheme"] = CardKind.EncounterSideScheme,
    };

    private readonly Dictionary<int, SoundnessParticipant> last = [];
    private readonly List<(Occurrence Occurrence, SoundnessParticipant? Actor, SoundnessParticipant? Target)> seen = [];
    private HashSet<int> present = [];

    /// <summary>Reads every faceup card in play, and the participants of an occurrence seen for the first time.</summary>
    internal void Observe(World world)
    {
        present = [];
        foreach (var card in world.Cards.Where(card => DeckTypes.IsInPlay(card.Area.Type) && card.FaceUp))
        {
            present.Add(card.ObjectId);
            last[card.ObjectId] = Read(world, card);
        }
        if (world.Windows.Current is { Occurrence: var occurrence } && !seen.Any(entry => ReferenceEquals(entry.Occurrence, occurrence)))
            seen.Add((occurrence, Facts(world, occurrence.Actor), Facts(world, occurrence.Target)));
    }

    /// <summary>Whether the card was faceup in play when the board was last read.</summary>
    internal bool InPlay(Card card) => present.Contains(card.ObjectId);

    /// <summary>Whether the role holds of the occurrence's participant, or null when the participant's facts are not public.</summary>
    internal bool? Holds(World world, Occurrence occurrence, SoundnessRole role, Card bearer)
    {
        int id = role.Name switch
        {
            "subject" => occurrence.Subject,
            "actor" => occurrence.Actor,
            _ => occurrence.Target,
        };
        if (id < 0) return false;
        var now = Facts(world, id);
        var made = role.Name == "subject" ? now : Made(occurrence, role.Name) ?? now;
        using var written = JsonDocument.Parse(role.Json);
        if (written.RootElement.ValueKind == JsonValueKind.String)
        {
            return written.RootElement.GetString() switch
            {
                "this" => id == bearer.ObjectId,
                "attachedTo" => bearer.Area.Host >= 0 && id == bearer.Area.Host,
                "theVillain" => id == SoundnessProducers.Villain(world).ObjectId,
                // rr:you-your: "you" as a card is the identity of the player the ability is offered to.
                _ => made is null ? null : made.Kind is CardKind.Hero or CardKind.AlterEgo && made.Controller == 0,
            };
        }
        return made is null || now is null ? null : Meets(written.RootElement, made, now);
    }

    private static bool Meets(JsonElement criteria, SoundnessParticipant made, SoundnessParticipant now)
    {
        foreach (var criterion in criteria.EnumerateObject())
        {
            string[] words = criterion.Value.ValueKind == JsonValueKind.Array
                ? [.. criterion.Value.EnumerateArray().Select(word => word.GetString()!)]
                : [criterion.Value.GetString()!];
            bool holds = criterion.Name switch
            {
                "kind" => words.Any(word => Kinds[word] == made.Kind),
                "title" => now.Title == words[0],
                "trait" => now.Traits.Contains(words[0], StringComparer.Ordinal),
                "notTrait" => !now.Traits.Contains(words[0], StringComparer.Ordinal),
                "controller" => made.Controller == 0,
                "owner" => made.Owner == 0,
                _ => throw new InvalidOperationException($"the harness does not read the criterion '{criterion.Name}'"),
            };
            if (!holds) return false;
        }
        return true;
    }

    private SoundnessParticipant? Made(Occurrence occurrence, string role)
    {
        var entry = seen.FirstOrDefault(entry => ReferenceEquals(entry.Occurrence, occurrence));
        return role == "actor" ? entry.Actor : entry.Target;
    }

    // What was last read of the card in play, else the card where it lies if it is faceup.
    private SoundnessParticipant? Facts(World world, int id)
    {
        if (id < 0) return null;
        if (last.TryGetValue(id, out var known)) return known;
        var card = world.Cards[id];
        return card.FaceUp && !DeckTypes.IsInPlay(card.Area.Type) ? Read(world, card) : null;
    }

    private static SoundnessParticipant Read(World world, Card card) => new(card.ObjectId,
        EffectiveCards.Kind(card, world.Facts), card.Owner, CardControl.ControllerOf(world, card),
        EffectiveCards.Title(card, world.Facts), [.. Traits.Of(world, card, world.Facts)]);
}
