using Marvel.Client;
using Xunit;

namespace Marvel.Godot.Tests;

/// <summary>Managed lifecycle checks for the published-deck browser's search; no native UI claims.</summary>
public sealed class PublishedDeckSearchRequestTests
{
    [Fact]
    public async Task AFailedFirstSearchLetsSearchRetryLoadingTheOptions()
    {
        var replies = new Queue<Func<PublishedDeckPage>>([() => throw new HttpRequestException("offline"), () => Page(hasNext: true)]);
        using var request = new PublishedDeckSearchRequest((_, _, _) => Task.FromResult(replies.Dequeue()()));
        Assert.Equal(PublishedDeckSearchPress.Wait, request.Press);

        Assert.Equal(PublishedDeckSearchOutcome.Failed, await request.RunAsync([], 1));
        Assert.Equal(PublishedDeckSearchPhase.OptionsUnavailable, request.Phase);
        Assert.Equal("Search failed: offline", request.Failure);
        Assert.Equal(PublishedDeckSearchPress.LoadOptions, request.Press);
        Assert.False(request.CanNext);

        Assert.Equal(PublishedDeckSearchOutcome.OptionsLoaded, await request.RunAsync([], 1));
        Assert.Equal(PublishedDeckSearchPress.Search, request.Press);
        Assert.True(request.CanNext);
        Assert.False(request.CanPrevious);
    }

    [Fact]
    public async Task AFailedLaterSearchKeepsTheOptionsAndDisablesPaging()
    {
        var replies = new Queue<Func<PublishedDeckPage>>([() => Page(hasNext: true), () => throw new OperationCanceledException()]);
        using var request = new PublishedDeckSearchRequest((_, _, _) => Task.FromResult(replies.Dequeue()()));
        await request.RunAsync([], 1);
        Assert.Equal(PublishedDeckSearchOutcome.Failed, await request.RunAsync([], 2));
        Assert.Equal(PublishedDeckSearchPhase.SearchFailed, request.Phase);
        Assert.Equal(PublishedDeckSearchPress.Search, request.Press);
        Assert.Equal("Search cancelled or timed out. Search again to retry.", request.Failure);
        Assert.False(request.CanNext);
        Assert.NotNull(request.Current);
    }

    [Fact]
    public async Task OnlyTheNewestSearchReports()
    {
        var first = new TaskCompletionSource<PublishedDeckPage>();
        var second = new TaskCompletionSource<PublishedDeckPage>();
        var replies = new Queue<TaskCompletionSource<PublishedDeckPage>>([first, second]);
        using var request = new PublishedDeckSearchRequest((_, _, token) =>
        {
            var reply = replies.Dequeue();
            token.Register(() => reply.TrySetCanceled(token));
            return reply.Task;
        });
        var older = request.RunAsync([], 1);
        var newer = request.RunAsync([], 1);
        Assert.Equal(PublishedDeckSearchOutcome.Superseded, await older);
        Assert.Equal(PublishedDeckSearchPhase.LoadingOptions, request.Phase);
        second.SetResult(Page(hasNext: false));
        Assert.Equal(PublishedDeckSearchOutcome.OptionsLoaded, await newer);
        Assert.Equal(PublishedDeckSearchPhase.Showing, request.Phase);
    }

    private static PublishedDeckPage Page(bool hasNext) => new([new("Deck", "https://marvelcdb.com/decklist/view/1", "Hero", "Author")],
        new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal), new Dictionary<string, string>(StringComparer.Ordinal), hasNext);
}
