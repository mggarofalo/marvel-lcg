namespace Marvel.Protocol;

/// <summary>The optional parts of an <see cref="EngineRequest"/> an operation may carry.</summary>
/// <remarks>The request id, operation and game id are always present and are not listed.</remarks>
[Flags]
public enum RequestFields
{
    /// <summary>No optional field.</summary>
    None = 0,

    /// <summary>A server-issued capability or invitation.</summary>
    Capability = 1 << 0,

    /// <summary>A game specification to open.</summary>
    Game = 1 << 1,

    /// <summary>A decision answering the pending prompt.</summary>
    Decision = 1 << 2,

    /// <summary>The opening client's claim about what it displays.</summary>
    Viewer = 1 << 3,

    /// <summary>The revision the request was composed for; never negative.</summary>
    ExpectedRevision = 1 << 4,

    /// <summary>A history cursor; never negative.</summary>
    Cursor = 1 << 5,

    /// <summary>A reordering of at least two history units.</summary>
    Order = 1 << 6,

    /// <summary>An entry recovery claim.</summary>
    Entry = 1 << 7,

    /// <summary>An editable deck draft.</summary>
    Deck = 1 << 8,

    /// <summary>A campaign intention.</summary>
    Campaign = 1 << 9,

    /// <summary>A seat of the table; never negative.</summary>
    Seat = 1 << 10,
}
