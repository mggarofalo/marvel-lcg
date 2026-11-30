using Godot;
using Marvel.Desktop;
namespace Marvel.Godot;

/// <summary>Native fixtures that end a staged response's playback by a path other than its cues.</summary>
public sealed partial class StagedResponseRecoveryProbe : Node
{
    /// <summary>Stops admission synchronously; every later exchange fails before it can commit.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822",
        Justification = "The GDScript native probe invokes this generated instance bridge.")]
    public void CloseEmbeddedHost() => _ = ClientComposition.ShutdownAsync();

    /// <summary>
    /// Runs the latest-result dismissal, which stops playback. No supported layout exposes its
    /// control during staged playback, so this is a fixture, not a player gesture.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822",
        Justification = "The GDScript native probe invokes this generated instance bridge.")]
    public void DismissLatestResult(Node scene) => ((Main)scene).DismissLastResult();
}
