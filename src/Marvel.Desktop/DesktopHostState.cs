namespace Marvel.Desktop;

/// <summary>Where a desktop host lifetime is: it moves only forward, from open to closing to closed.</summary>
internal enum DesktopHostState
{
    /// <summary>Connections are admitted.</summary>
    Open,

    /// <summary>Admission has stopped and admitted exchanges are finishing.</summary>
    Closing,

    /// <summary>Every admitted exchange finished and every durable store was released.</summary>
    Closed,
}
