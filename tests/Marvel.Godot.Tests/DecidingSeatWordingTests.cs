using Marvel.Decisions;
using Marvel.Godot;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.Timing;
using Marvel.View;
using Xunit;

namespace Marvel.Godot.Tests;

public sealed class DecidingSeatWordingTests
{
    private static readonly WorldDescriptor World = new([], [], [], Outcome.Unfinished);

    [Fact]
    public void HandCommitmentsNameTheDecidingSeatOnlyWhileAnotherSeatIsShown()
    {
        DecisionComposer mulligan = Composer(Game.ResolveMulligans);
        Assert.Equal("Keep hand", DecisionPanelCopy.SubmitAction(mulligan, World));
        Assert.Equal("Keep Spider-Man's hand", DecisionPanelCopy.SubmitAction(mulligan, World, "Spider-Man"));

        mulligan.SelectTargets([10, 11]);
        Assert.Equal("Redraw 2 cards", DecisionPanelCopy.SubmitAction(mulligan, World));
        Assert.Equal("Redraw 2 of Spider-Man's cards",
            DecisionPanelCopy.SubmitAction(mulligan, World, "Spider-Man"));

        DecisionComposer discard = Composer(Game.EndPhaseVerb);
        Assert.Equal("Keep Spider-Man's hand", DecisionPanelCopy.SubmitAction(discard, World, "Spider-Man"));
        discard.SelectTargets([10]);
        Assert.Equal("Discard 1", DecisionPanelCopy.SubmitAction(discard, World));
        Assert.Equal("Discard 1 of Spider-Man's cards", DecisionPanelCopy.SubmitAction(discard, World, "Spider-Man"));
    }

    [Fact]
    public void OtherCommitmentsArePrefixedWithTheDecidingSeat()
    {
        DecisionComposer engineLabel = Composer("Respond", commitLabel: "Mockingbird");
        Assert.Equal("Mockingbird", DecisionPanelCopy.SubmitAction(engineLabel, World));
        Assert.Equal("Spider-Man: Mockingbird", DecisionPanelCopy.SubmitAction(engineLabel, World, "Spider-Man"));

        Assert.Equal("Spider-Man: End turn", DecidingSeatWording.Qualify("End turn", "Spider-Man"));
        Assert.Equal("End turn", DecidingSeatWording.Qualify("End turn", null));
    }

    [Fact]
    public void TheDecidingSeatIsNamedOnlyWhileAnotherSeatIsShownAndItHasAPublicName()
    {
        PromptPresentation named = Presentation("Spider-Man");

        Assert.Equal("Spider-Man", DecidingSeatWording.Elsewhere(named, anotherSeatShown: true));
        Assert.Null(DecidingSeatWording.Elsewhere(named, anotherSeatShown: false));
        Assert.Null(DecidingSeatWording.Elsewhere(Presentation(""), anotherSeatShown: true));
    }

    [Fact]
    public void ASelectionShowsAnotherSeatOnlyWhileADifferentSeatOwesTheDecision()
    {
        Assert.True(Selection(expanded: 1, owner: 0).ShowsAnotherSeatThanPromptOwner);
        Assert.False(Selection(expanded: 0, owner: 0).ShowsAnotherSeatThanPromptOwner);
        Assert.False(Selection(expanded: 1, owner: null).ShowsAnotherSeatThanPromptOwner);
    }

    private static DisplayedSeatSelection Selection(int expanded, int? owner) =>
        new(expanded, ActivePlayer: 0, PromptOwner: owner, ViewedPrivateSeat: owner, PublicFocusSeat: 0);

    private static PromptPresentation Presentation(string seat) =>
        new("", DecisionFrame.Empty with { SeatName = seat }, "", []);

    private static DecisionComposer Composer(string verb, string? commitLabel = null)
    {
        var composer = new DecisionComposer(new Prompt(0, Question.TurnOption, TimingPriority.Untimed, "test",
            "Choose", false, [new Affordance(3, verb, 55, 0, verb, new TargetRequest([10, 11, 12], 0, 3))
            {
                CommitLabel = commitLabel,
            }]));
        composer.SelectAffordance(3);
        return composer;
    }
}
