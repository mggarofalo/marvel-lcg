using Godot;
using Marvel.Client;
using Marvel.Desktop;
using Marvel.Protocol;
namespace Marvel.Godot;

/// <summary>Owns native campaign navigation, retained commands, and local resume credentials.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "The Main scene owns controls and disposes connections on TreeExiting.")]
internal sealed class CampaignController
{
    private readonly Main main;
    private readonly Button open = new() { Text = "Campaigns", Visible = false,
        SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin };
    private readonly CampaignControls ui;
    private CampaignConnectionStore? store;
    private IReadOnlyList<CampaignConnection> saved = [];
    private readonly CampaignRequestState request = new();
    private CampaignDescriptor? campaign;
    private LocalGameClient? client;
    private DeckCatalog? catalog;
    private bool disposed;

    internal CampaignController(Main main)
    {
        this.main = main;
        ui = new(main);
        main.setupPanel.GetParent().AddChild(open);
        main.setupPanel.GetParent().MoveChild(open, main.setupPanel.GetIndex());
        open.Pressed += Show;
        ui.New.Pressed += New;
        ui.Refresh.Pressed += () => Choose(new("sync"));
        ui.ShowArchived.Toggled += _ => ReloadSaved();
        ui.Import.Pressed += () => CampaignManagementDialogs.Import(ui, Import);
        ui.Rename.Pressed += () => CampaignManagementDialogs.Rename(ui, request.Connection!.Label,
            name => Choose(new("rename") { Name = name }));
        ui.Archive.Pressed += () => Choose(new(campaign!.Archived ? "restore" : "archive"));
        ui.Export.Pressed += () => Choose(new("export"));
        ui.Delete.Pressed += () => CampaignManagementDialogs.Delete(ui, request.Connection!.Label, () => Choose(new("delete")));
        ui.Retry.Pressed += Recover;
        RefreshEntry();
        main.TreeExiting += () => { disposed = true; client?.Dispose(); store?.Dispose(); };
    }

    private void Show()
    {
        if (request.Busy) return;
        try
        {
            store ??= new CampaignConnectionStore(System.Environment.GetEnvironmentVariable("MARVEL_CAMPAIGN_ACCESS_DIRECTORY")
                ?? ProjectSettings.GlobalizePath("user://campaign-access"));
            saved = store.Load();
            ReloadSaved();
            ui.Window.PopupCentered();
            if (request.Connection is null)
            {
                int resumable = CampaignConnection.FirstResumable(saved);
                if (saved.Count == 0) New();
                else if (resumable >= 0) { ui.Selected = resumable; ResumeSaved(); }
            }
            else Choose(new("sync"));
        }
        catch (Exception) { ui.Status.Text = "Campaign access files could not be opened. Existing saves have been preserved."; }
    }

    private async Task<bool> Connect(string endpoint)
    {
        if (!request.TryBegin(CampaignActivity.Connecting)) return false;
        RefreshRecovery();
        try
        {
            client?.Dispose();
            client = null;
            var connected = ClientComposition.Connect(DesktopDataRoot.Current(), endpoint);
            if (!connected.Succeeded) { ui.Status.Text = connected.Error!.Message; return false; }
            client = connected.Client!;
            var result = await client.ReadDecksAsync();
            if (disposed) return false;
            if (!result.Succeeded) { ui.Status.Text = result.Error!.Message; return false; }
            catalog = await DeckResearchCatalog.LoadAsync(client, result.Decks!.Catalog!);
            return !disposed;
        }
        catch (Exception)
        {
            if (!disposed) ui.Status.Text = CampaignWording.RequestFailure(request.Activity);
            return false;
        }
        finally { request.End(); if (!disposed) RefreshRecovery(); }
    }

    private async void New()
    {
        if (!request.TryRelease()) return;
        campaign = null;
        ui.Management.Visible = false;
        ReloadSaved();
        if (!await Connect(main.endpoint.Text) || catalog is null) return;
        string? product = main.setupChoices?.Campaigns is { Count: > 0 } products ? products[0] : null;
        if (product is null) { ui.Status.Text = "This content installation has no complete campaign available."; return; }
        CampaignCreationForm.Render(ui, catalog, product, Create);
    }

    private async void Create(string label, CampaignQuery query)
    {
        var created = new CampaignConnection(Guid.NewGuid().ToString("N"), main.endpoint.Text,
            string.IsNullOrWhiteSpace(label) ? "Rise of Red Skull" : label, null, null, null, null);
        if (!request.TryRelease())
        {
            if (request.AwaitingRecovery) ui.Status.Text = CampaignWording.RecoverBeforeCreating;
            RefreshRecovery();
            return;
        }
        await Send(created, new(EngineProtocol.Version, Guid.NewGuid().ToString("N"), EngineProtocol.Campaign,
            created.Label, Entry: EntryClaim.Create()) { Campaign = query });
    }

    private async void ResumeSaved()
    {
        if (ui.Selected < 0 || ui.Selected >= saved.Count) return;
        var resumed = saved[ui.Selected];
        if (!request.TryAdopt(resumed)) return;
        campaign = null;
        ui.Clear();
        if (!await Connect(resumed.Endpoint)) return;
        if (request.AwaitingRecovery) { ui.Status.Text = "A choice was awaiting confirmation. Recover that exact choice before continuing."; RefreshRecovery(); }
        else Choose(new("sync"));
    }

    private async void Import(string transfer)
    {
        // The connection about to be made serves the import, so the panel stops acting for the
        // campaign on screen first; a failed import never pairs that campaign with this client.
        if (!request.TryRelease()) return;
        campaign = null;
        ui.Clear(); ui.Management.Visible = false;
        ReloadSaved();
        if (!await Connect(main.endpoint.Text)) return;
        var imported = new CampaignConnection(Guid.NewGuid().ToString("N"), main.endpoint.Text, "Imported campaign",
            null, null, null, null);
        await Send(imported, new(EngineProtocol.Version, Guid.NewGuid().ToString("N"), EngineProtocol.Campaign,
            imported.Label, Entry: EntryClaim.Create()) { Campaign = new("import") { Transfer = transfer } });
    }

    private async void Choose(CampaignQuery query)
    {
        if (request.Busy || request.Connection is not { } current || client is null) return;
        if (request.AwaitingRecovery) { RefreshRecovery(); return; }
        await Send(current, new(EngineProtocol.Version, Guid.NewGuid().ToString("N"), EngineProtocol.Campaign,
            current.CampaignId!, Capability: current.Capability, ExpectedRevision: campaign?.Revision,
            Entry: query.Action == "start" ? EntryClaim.Create() : null) { Campaign = query });
    }

    private async void Recover()
    {
        if (request.CanRecover) await Send(request.Connection!, request.Connection!.Pending!);
    }

    /// <summary>Records and sends a choice for <paramref name="acting"/>, which a new campaign or import has not yet replaced.</summary>
    private async Task Send(CampaignConnection acting, EngineRequest choice)
    {
        if (client is null || store is null) return;
        if (!request.TryBegin(CampaignActivity.RecordingChoice)) return;
        var observed = main.lifecycle.Observe();
        RefreshRecovery();
        ui.Status.Text = "Saving campaign choice…";
        try
        {
            if (request.Record(acting, choice, store.Save)) campaign = null;
            var result = await client.ExchangeCampaignAsync(choice);
            if (disposed) return;
            request.Advance(CampaignActivity.SavingResult);
            if (result.Succeeded) await Accept(result, choice, observed);
            else Reject(result);
        }
        catch (Exception) { if (!disposed) ui.Status.Text = CampaignWording.RequestFailure(request.Activity); }
        finally { request.End(); if (!disposed) RefreshRecovery(); }
    }

    private void Reject(ClientCampaignResult result)
    {
        var rejected = request.Connection = request.Connection!.Rejected(result);
        if (rejected.CampaignId is null && result.Pending is null)
        {
            store!.Delete(rejected.LocalId);
            request.Connection = null; campaign = null; saved = store.Load();
            ReloadSaved(); ui.Clear(); ui.Management.Visible = false;
            ui.Status.Text = result.Error!.Message;
            return;
        }
        store!.Save(rejected);
        if (result.Response?.Campaign is { } latest) campaign = latest;
        Render();
        // A refused save offers only permanent deletion through the existing management row.
        if (rejected.Refused) { saved = store.Load(); ReloadSaved(); ui.Management.Visible = true; RefreshRecovery(); }
        ui.Status.Text = result.Error!.Message;
    }

    private async Task Accept(ClientCampaignResult result, EngineRequest choice, ClientTableObservation observed)
    {
        var response = result.Response!;
        if (response.CampaignDeleted)
        {
            AcceptDeletion();
            return;
        }
        var current = request.Connection!;
        var proposed = current with { CampaignId = response.Campaign!.Id,
            Capability = choice.Campaign!.Action is "create" or "import" ? response.Capability : current.Capability,
            Label = response.Campaign.Name, Snapshot = response.Campaign,
            Game = response.CampaignGame is { } imported ? new(imported.GameId, imported.Capability)
                : result.Entry?.Session ?? current.Game, Pending = null };
        store!.Save(proposed);
        request.Connection = proposed;
        campaign = response.Campaign;
        saved = store.Load(); ReloadSaved(); Render();
        ui.Status.Text = "Saved";
        if (response.CampaignTransfer is { } transfer) CampaignManagementDialogs.Export(ui, transfer);
        if (result.Entry is null) return;
        request.Advance(CampaignActivity.OpeningTable);
        await OpenTable(observed);
    }

    private void AcceptDeletion()
    {
        if (main.CurrentGame?.GameId == request.Connection!.Game?.GameId) CloseDeletedTable();
        store!.Delete(request.Connection.LocalId);
        request.Connection = null; campaign = null; saved = store.Load();
        ReloadSaved(); ui.Clear(); ui.Management.Visible = false;
        ui.Status.Text = "Campaign and its saved games permanently deleted.";
    }

    private void CloseDeletedTable()
    {
        main.lifecycle.Detach();
        main.boardController.ResetForSession();
        main.decisions.ClearDecision();
        main.board.Visible = false;
        main.cardInspector.Visible = false;
        main.setupPanel.Visible = true;
        main.SetSetupControlsEnabled(true);
    }

    private void Render()
    {
        if (campaign is null || catalog is null) return;
        ui.Management.Visible = true;
        ui.Archive.Text = campaign.Archived ? "Restore" : "Archive";
        CampaignPresentation.Render(ui, campaign, catalog, Choose, seat =>
            CampaignDeckEditor.Open(main, ui, request.Connection!, campaign, catalog, seat, Choose), ResumeTable);
        ui.SetBusy(request.Busy);
    }

    private async void ResumeTable()
    {
        if (!request.TryBegin(CampaignActivity.OpeningTable)) return;
        RefreshRecovery();
        try { await OpenTable(main.lifecycle.Observe()); }
        catch (Exception) { if (!disposed) ui.Status.Text = CampaignWording.RequestFailure(request.Activity); }
        finally { request.End(); if (!disposed) RefreshRecovery(); }
    }

    /// <param name="observed">The table displayed when the request began; a newer one is kept.</param>
    private async Task OpenTable(ClientTableObservation observed)
    {
        if (request.Connection is not { } current || campaign is null) return;
        string? error = await CampaignTableEntry.OpenAsync(main, current, campaign, observed);
        if (disposed) return;
        if (error is null) ui.Window.Hide(); else ui.Status.Text = error;
    }

    private void RefreshRecovery()
    {
        ui.SetBusy(request.Busy);
        ui.Retry.Visible = request.AwaitingRecovery;
        ui.Retry.Disabled = request.Busy;
        ui.New.Disabled = ui.Refresh.Disabled = ui.Import.Disabled = ui.Delete.Disabled = !request.CanBegin;
        ui.Rename.Disabled = ui.Archive.Disabled = ui.Export.Disabled = !request.CanManage;
    }

    /// <summary>
    /// Shows the entry with the setup choices or saved campaigns that admit it. The entry
    /// sits above the tabletop, so it is laid out with those inputs rather than later.
    /// </summary>
    internal void RefreshEntry() => open.Visible = main.setupChoices?.Campaigns.Count > 0 || saved.Count > 0;

    private void ReloadSaved()
    {
        CampaignLibrary.Render(ui, saved, request.Connection, catalog, index => { ui.Selected = index; ResumeSaved(); });
        RefreshEntry();
    }
}
