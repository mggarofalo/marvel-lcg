namespace Marvel.Godot;

/// <summary>How the main status line asks to be read.</summary>
/// <remarks>The two tones are our presentation choice.</remarks>
internal enum StatusTone
{
    /// <summary>Information about the table or a completed local action.</summary>
    Ordinary,

    /// <summary>A loss or a failure the player must notice.</summary>
    Danger,
}
