using Godot;
using Marvel.Desktop;
namespace Marvel.Godot;

/// <summary>Makes the window's host release fail after the real drain, so a close proves it still quits.</summary>
public sealed partial class CloseFailureNativeProbe : Node
{
    /// <summary>Replaces the host release of an opened table with one that drains, then throws.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822",
        Justification = "The GDScript native probe invokes this generated instance bridge.")]
    public void FailHostRelease(Node scene) =>
        ((Main)scene).setupController.Shutdown.ReleaseHosts = async () =>
        {
            await ClientComposition.ShutdownAsync();
            throw new IOException("synthetic host release failure");
        };
}
