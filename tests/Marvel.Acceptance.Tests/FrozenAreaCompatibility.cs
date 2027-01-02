using Marvel.Core.Digest;
using Marvel.Rules.Events;

namespace Marvel.Acceptance.Tests;

/// <summary>
/// The Experimental Weapons deck in the spelling the frozen Crossbones journals record.
/// </summary>
/// <remarks>
/// <para>
/// <c>scheme-defeat-10</c> and <c>scheme-defeat-13</c> are Crossbones games recorded when the
/// Experimental Weapons deck was a zone of its own. It is a declared area now
/// (<c>docs/state-digest-v5.md</c>, "Version 5"), and a Crossbones game brings no other declared
/// deck. This respells exactly three things and nothing else: the digest zone
/// <c>DeclaredDeck:experimental_weapons_deck</c> as <c>ExperimentalWeaponsDeck</c>; an event's
/// area whose zone is <c>DeclaredDeck</c> as <c>ExperimentalWeaponsDeck</c>; and the verb of a
/// card's move into that deck, <c>Shuffle_Into</c>, as the recorded <c>Setup</c>. Every card,
/// index, order, area id and random draw is compared as recorded.
/// </para>
/// <para>
/// Engine choice for test evidence only: production replay compares the current spelling
/// strictly, and nothing here rewrites a recording.
/// </para>
/// </remarks>
internal static class FrozenAreaCompatibility
{
    private const string DeclaredZone = "DeclaredDeck:experimental_weapons_deck";
    private const string DeclaredKind = "DeclaredDeck";
    private const string RecordedZone = "ExperimentalWeaponsDeck";

    /// <summary>A card record with the deck's zone as the journals record it.</summary>
    public static CardRecord Record(CardRecord record) =>
        record.Zone == DeclaredZone ? record with { Zone = RecordedZone } : record;

    /// <summary>The events with the deck's zone, and the verb of a move into it, as the journals record them.</summary>
    public static IReadOnlyList<GameEvent> Events(IEnumerable<GameEvent> events) => [.. events.Select(Event)];

    private static GameEvent Event(GameEvent happened) => happened switch
    {
        CardsMoved moved => moved with
        {
            From = Area(moved.From),
            To = Area(moved.To),
            Verb = moved.To.Zone == DeclaredKind && moved.Verb == "Shuffle_Into" ? "Setup" : moved.Verb,
        },
        AreaReordered reordered => reordered with { Area = Area(reordered.Area) },
        _ => happened,
    };

    private static AreaRef Area(AreaRef area) =>
        area.Zone == DeclaredKind ? area with { Zone = RecordedZone } : area;
}
