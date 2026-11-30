using Godot;
using Marvel.Client;
using Marvel.Desktop;
using Marvel.Protocol;
namespace Marvel.Godot;

/// <summary>Installs a resumed campaign attempt through the ordinary validated table lifecycle.</summary>
internal static class CampaignTableEntry
{
    /// <param name="observed">The table displayed when the campaign request began; anything newer wins.</param>
    internal static async Task<string?> OpenAsync(Main main, CampaignConnection connection, CampaignDescriptor campaign,
        ClientTableObservation observed)
    {
        if (connection.Game is not { } game) return "The current game authority is missing. Recover its start request.";
        var connected = ClientComposition.Connect(DesktopDataRoot.Current(), connection.Endpoint);
        if (!connected.Succeeded) return connected.Error!.Message;
        var (installed, error) = await CampaignTableInstall.RunAsync(main.lifecycle, connected.Client!, game,
            observed, () => GodotObject.IsInstanceValid(main));
        if (installed is not { } response) return error;
        main.boardController.ResetForSession();
        main.currentProgress = null;
        main.transcript.Reset(null, main.setupChoices?.Runtime,
            InteractionTranscriptSetup.Unavailable("campaign_archive"));
        main.transientInvitation = null;
        main.invitationOffer.Visible = false;
        main.boardController.RenderGame(response, resetEvents: true, operation: EngineProtocol.Sync);
        main.setupPanel.Visible = false;
        main.board.Visible = true;
        main.eyebrow.Text = $"RISE OF RED SKULL / {campaign.State.Stage} / ATTEMPT {campaign.State.Attempt + 1}";
        main.description.Visible = true;
        main.ApplyResponsivePlayLayout();
        main.pageScroll.ScrollVertical = 0;
        return null;
    }
}
