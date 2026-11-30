using System.Text.Json.Serialization;

namespace Marvel.Session;

/// <summary>What kind of root operation a history unit records; stored in snake case.</summary>
[JsonConverter(typeof(StoredSpellingJsonConverter<JournalUnitRole>))]
public enum JournalUnitRole
{
    /// <summary>A decision outside the player turn, such as setup or the villain phase.</summary>
    PhaseStep,

    /// <summary>A decision inside a forced resolution.</summary>
    ForcedResolution,

    /// <summary>A form change, an end-of-phase answer or a declined player-turn prompt.</summary>
    TurnControl,

    /// <summary>Any other player-turn action; the only role history may reorder.</summary>
    TurnAction,

    /// <summary>The unit that ended the game.</summary>
    Terminal,
}
