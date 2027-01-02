using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class RiflePlacementTests : CoreCardTestBase
{
    [Theory]
    [InlineData(true, "Reveal")]
    [InlineData(false, "Reveal")]
    [InlineData(true, "Put_Into_Play")]
    [InlineData(false, "Put_Into_Play")]
    [Rule("rr:attach-to")]
    public void PrintedHostFallbackAppliesToEveryEntry(bool crossfireInPlay, string verb)
    {
        // "it must be attached to ... the specified game element as it enters play."
        var world = Hero("01001a");
        var runner = AuthoredCards.Runner();
        world.Abilities = runner;
        var villain = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        var crossfire = world.CreateCard("04027", crossfireInPlay
            ? world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)) : world.AreaOf(DeckType.EncounterDiscardPile));
        var rifle = world.CreateCard("04029", world.AreaOf(DeckType.EncounterDiscardPile));
        var receipt = new EffectCompletion(1, 1);
        EncounterEntry.Schedule(world, EncounterEntryRequest.For(rifle, 0,
            new CardEntryPlacement(Verb: verb)), receipt);
        Sequence.Finish(world, Cards, runner, []);
        Assert.True(receipt.IsComplete);
        Assert.Equal(1, receipt.Applied);
        Assert.Equal(crossfireInPlay ? crossfire.ObjectId : villain.ObjectId, rifle.Area.Host);
    }

    [Fact]
    [Rule("rr:otherwise.1.2")]
    [Rule("rr:attach-to.3")]
    public void TheFirstPlacementThatSelectsACardKeepsEveryCardItSelects()
    {
        // "Attach to Crossfire. Otherwise, attach to the villain." With two Crossfires in play
        // the first placement stands and both stay candidates; the villain is not one.
        var world = Hero("01001a");
        var runner = AuthoredCards.Runner();
        world.Abilities = runner;
        var villain = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        var engaged = world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0));
        var first = world.CreateCard("04027", engaged);
        var second = world.CreateCard("04027", engaged);
        var rifle = world.CreateCard("04029", world.AreaOf(DeckType.EncounterDiscardPile));

        Assert.Equal([first.ObjectId, second.ObjectId], runner.AttachmentTargets(world, rifle, 0));
        // Off the reveal path no prompt asks the first player, so the engine raises.
        Assert.Contains("rr:first-player.1", Assert.Throws<RulesNotImplementedException>(
            () => runner.AttachesTo(world, rifle, 0)).Message);

        CardPlacement.Arrange(first, world.AreaOf(DeckType.EncounterDiscardPile));
        CardPlacement.Arrange(second, world.AreaOf(DeckType.EncounterDiscardPile));
        Assert.Equal([villain.ObjectId], runner.AttachmentTargets(world, rifle, 0));
    }

    [Fact]
    [Rule("rr:first-player.1")]
    [Rule("rr:otherwise.1.2")]
    public void TheFirstPlayerChoosesAmongTheCardsTheFirstPlacementKeepsOnReveal()
    {
        // "the first player selects among the eligible options": the two Crossfires, and not
        // the villain the list names second.
        var f = new EspionageSurgeFixture();
        f.World.Agenda.Abandon();
        World.MoveToTop(f.Encounter, f.World.AreaOf(DeckType.EncounterDiscardPile));
        var first = f.World.CreateCard("04027", f.World.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(1)));
        var second = f.World.CreateCard("04027", first.Area);
        var rifle = f.World.CreateCard("04029", f.World.AreaOf(DeckType.DealtEncounterCardsDeck, PlayArea.Of(1)));
        f.World.Agenda.Add(new PhaseStep(new RevealStageOperation(RevealStageKind.RevealEncounterCard),
            1, 4, Subject: rifle.ObjectId, Seat: 1));

        var target = f.Work();

        Assert.Equal(Steps.ChooseAttachmentTarget, target.Trigger);
        Assert.Equal(f.World.FirstPlayer, target.Player);
        Assert.Equal(new[] { first.ObjectId, second.ObjectId }, target.Affordances.Select(offer => offer.Id));
        Sequence.Answer(f.World, f.Cards, f.Runner, target, Decision.Take(second.ObjectId), f.Events);
        Assert.Equal(second.ObjectId, rifle.Area.Host);
    }
}
