using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class MainSchemeCompletionMarkerTests : CoreCardTestBase
{
    [Fact]
    public void CompletingAnAlreadyCompletedSchemeRaisesInsteadOfMarkingItTwice()
    {
        // Engine choice: the completion marker records that a stage completed,
        // once. A second completion of the same incarnation is an engine fault,
        // and every reader treats any nonzero marker as completed.
        var world = Hero("01001a");
        var scheme = world.CreateCard("01097b", world.AreaOf(DeckType.MainSchemesArea));
        var next = world.CreateCard("01097a,01097b", world.AreaOf(DeckType.MainSchemesDeck));
        scheme.PlaceTokens("is_completed", 1);
        world.Agenda.Add(new PhaseStep(new MainSchemeCompletionOperation(scheme.Incarnation),
            0, 0, Subject: scheme.ObjectId, Seat: world.FirstPlayer) { OccurrenceId = -1 });
        var events = new List<GameEvent>();

        Assert.Throws<InvalidOperationException>(() =>
            Sequence.Finish(world, Cards, new NoCardAbilities(), events));

        Assert.Equal(1, scheme.Tokens.GetValueOrDefault("is_completed"));
        Assert.Equal(DeckType.MainSchemesArea, scheme.Area.Type);
        Assert.Equal(DeckType.MainSchemesDeck, next.Area.Type);
        Assert.DoesNotContain(events.OfType<FieldSet>(), change => change.Field == "is_completed");
    }
}
