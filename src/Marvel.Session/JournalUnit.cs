using System.Text.Json;
using System.Text.Json.Serialization;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;

namespace Marvel.Session;

/// <summary>A replayable group of one root operation and its dependent answers.</summary>
public sealed record JournalUnit(
    [property: JsonRequired] JournalUnitRole Role,
    [property: JsonRequired] JournalUnitStatus Status,
    [property: JsonRequired] int InitiatingSeat,
    [property: JsonRequired] int ActiveSeat,
    [property: JsonRequired] int Round,
    [property: JsonRequired] string Phase,
    [property: JsonRequired] IReadOnlyList<JournalStep> Decisions,
    [property: JsonRequired] IReadOnlyList<InformationExposure> Exposures)
{
    /// <summary>Whether the unit reached its boundary and no dependent answer remains.</summary>
    [JsonIgnore]
    public bool IsComplete => Status == JournalUnitStatus.Complete;
}
