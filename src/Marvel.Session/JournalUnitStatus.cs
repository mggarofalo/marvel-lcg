using System.Text.Json.Serialization;

namespace Marvel.Session;

/// <summary>Whether a history unit still awaits dependent answers, stored as <c>open</c> or <c>complete</c>.</summary>
[JsonConverter(typeof(StoredSpellingJsonConverter<JournalUnitStatus>))]
public enum JournalUnitStatus
{
    /// <summary>The root operation awaits at least one dependent decision.</summary>
    Open,

    /// <summary>The unit reached a root prompt or the end of the game.</summary>
    Complete,
}
