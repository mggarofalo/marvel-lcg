using Marvel.Rules;
using Marvel.Rules.Events;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;
using static Marvel.Content.Tests.Play.WouldBeDiscardedBoard;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// Synthetic contracts for a would-be-discarded interrupt that starts again for a
/// second discard while its first invocation is suspended. See <see cref="WouldBeDiscardedBoard"/>.
/// </summary>
public sealed class WouldBeDiscardedReentryTests : CoreCardTestBase
{
    private static readonly string DiscardSupport = Action("""{"discard":{"titled":"Avengers Mansion"}}""");

    [Fact]
    [Rule("rr:triggering-condition.1")]
    public void AForcedInterruptStartsForASecondDiscardWhileSuspendedForTheFirst()
    {
        // rr:triggering-condition.1: an ability may be triggered once per occurrence
        // of its condition. The interrupt's own effect discards another card; that
        // discard is a second occurrence, so the same ability answers it while its
        // first invocation waits, and the first then goes on.
        var (world, runner) = Board(new()
        {
            [Owned] = Watcher("ForcedInterrupt",
                """{"seq":[{"discard":{"titled":"Mockingbird"}},{"draw":{"player":"you","count":1}}]}"""),
            [ArcReactor] = DiscardSupport,
        });
        InPlay(world, Owned, 1);
        var support = InPlay(world, "01091", 1);
        var ally = Ally(world, 1);
        int hand = world.Seats[1].Hand.Cards.Count;

        var events = new List<GameEvent>();
        Assert.Null(Start(world, runner, events));

        Assert.Equal(DeckType.DiscardPile, ally.Area.Type);
        Assert.Equal(DeckType.DiscardPile, support.Area.Type);
        Assert.Equal([ally.ObjectId, support.ObjectId], Departures(events, ally, support));
        Assert.Equal(hand + 2, world.Seats[1].Hand.Cards.Count);
        Assert.False(world.Agenda.IsBusy);
    }
}
