using Marvel.Client;
using Xunit;

namespace Marvel.Godot.Tests;

/// <summary>Managed lifecycle checks for the deck editor's URL import; no native UI claims.</summary>
public sealed class DeckImportRequestTests
{
    private static readonly DeckDraft Downloaded = new("Imported", "01001a", ["01002"]);

    [Fact]
    public async Task ASupersededImportReportsNothingAndLeavesTheNewerOneRunning()
    {
        var first = new TaskCompletionSource<DeckDraft>();
        var second = new TaskCompletionSource<DeckDraft>();
        var replies = new Queue<TaskCompletionSource<DeckDraft>>([first, second]);
        using var request = new DeckImportRequest((_, token) =>
        {
            var reply = replies.Dequeue();
            token.Register(() => reply.TrySetCanceled(token));
            return reply.Task;
        }, CancellationToken.None);
        var older = request.RunAsync("first", () => 0);
        var newer = request.RunAsync("second", () => 0);
        Assert.Equal(DeckImportResult.Superseded, (await older).Result);
        Assert.True(request.Importing);
        second.SetResult(Downloaded);
        var outcome = await newer;
        Assert.Equal(DeckImportResult.Imported, outcome.Result);
        Assert.Same(Downloaded, outcome.Draft);
        Assert.False(request.Importing);
    }

    [Fact]
    public async Task CancellingTheRunningImportEndsItAsCancelled()
    {
        var reply = new TaskCompletionSource<DeckDraft>();
        using var request = new DeckImportRequest((_, token) =>
        {
            token.Register(() => reply.TrySetCanceled(token));
            return reply.Task;
        }, CancellationToken.None);
        var running = request.RunAsync("url", () => 0);
        request.Cancel();
        Assert.Equal(DeckImportResult.Cancelled, (await running).Result);
        Assert.False(request.Importing);
    }

    [Fact]
    public async Task ACancelThatArrivesWithTheDownloadStillKeepsTheDraft()
    {
        DeckImportRequest? request = null;
        using var owned = request = new DeckImportRequest((_, _) =>
        {
            request!.Cancel();
            return Task.FromResult(Downloaded);
        }, CancellationToken.None);
        var outcome = await request.RunAsync("url", () => 0);
        Assert.Equal(DeckImportResult.Cancelled, outcome.Result);
        Assert.Null(outcome.Draft);
    }

    [Fact]
    public async Task ADraftEditedDuringTheDownloadIsKept()
    {
        long revision = 3;
        var reply = new TaskCompletionSource<DeckDraft>();
        using var request = new DeckImportRequest((_, _) => reply.Task, CancellationToken.None);
        var running = request.RunAsync("url", () => revision);
        revision = 4;
        reply.SetResult(Downloaded);
        var outcome = await running;
        Assert.Equal(DeckImportResult.DraftChanged, outcome.Result);
        Assert.Null(outcome.Draft);
    }

    [Fact]
    public async Task AFailedDownloadSaysWhyAndPermitsAnotherImport()
    {
        using var request = new DeckImportRequest((_, _) => Task.FromException<DeckDraft>(new InvalidDataException("bad deck")),
            CancellationToken.None);
        var outcome = await request.RunAsync("url", () => 0);
        Assert.Equal(DeckImportResult.Failed, outcome.Result);
        Assert.Equal("bad deck", outcome.Failure);
        Assert.False(request.Importing);
    }

    [Fact]
    public async Task ClosingTheEditorSilencesTheRunningImport()
    {
        using var lifetime = new CancellationTokenSource();
        var reply = new TaskCompletionSource<DeckDraft>();
        using var request = new DeckImportRequest((_, token) =>
        {
            token.Register(() => reply.TrySetCanceled(token));
            return reply.Task;
        }, lifetime.Token);
        var running = request.RunAsync("url", () => 0);
        await lifetime.CancelAsync();
        Assert.Equal(DeckImportResult.Superseded, (await running).Result);
    }
}
