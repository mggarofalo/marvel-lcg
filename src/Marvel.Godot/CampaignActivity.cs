namespace Marvel.Godot;

/// <summary>What the campaign panel's one request is doing now.</summary>
internal enum CampaignActivity
{
    /// <summary>No request is running; the panel accepts a new one.</summary>
    Idle,
    /// <summary>Connecting to the campaign service and reading its deck catalog.</summary>
    Connecting,
    /// <summary>Recording the exact choice locally before it is sent.</summary>
    RecordingChoice,
    /// <summary>The recorded choice is with the campaign service.</summary>
    Sending,
    /// <summary>Saving the service's answer locally.</summary>
    SavingResult,
    /// <summary>Reading and installing the campaign's game table.</summary>
    OpeningTable,
}
