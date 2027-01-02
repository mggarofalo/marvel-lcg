using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary><c>trigger.subject</c> in an effect, and the controller an occurrence records for a participant.</summary>
public sealed class TriggerSubjectTests
{
    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    private static readonly AbilityCardSelection Subject = new AbilityCardSelection.Bound(AbilityCardBinding.TriggerSubject);

    [Rule("rr:leaves-play.1")]
    [Rule("rr:triggering-condition")]
    [Fact]
    public void ASubjectCapturedInPlayIsNamedUntilItLeavesPlay()
    {
        // "If a card leaves play... it is considered to be a new copy of the card."
        var (world, source) = Board();
        var minion = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var occurrence = Opened(world, minion);

        Assert.Equal([minion], Named(world, source, occurrence));

        CardPlacement.Arrange(minion, world.AreaOf(DeckType.EncounterDiscardPile));
        Assert.Empty(Named(world, source, occurrence));

        // Back in play it is a new copy, which the occurrence was not about.
        World.MoveToTop(minion, world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        Assert.Empty(Named(world, source, occurrence));
    }

    [Rule("rr:triggering-condition")]
    [Fact]
    public void ASubjectThatWasNeverInPlayIsNamedWhereItLies()
    {
        // A revealed treachery is not in play, and is still the card the occurrence is about.
        var (world, source) = Board();
        var treachery = world.CreateCard("01104", world.AreaOf(DeckType.DealtEncounterCardsDeck, PlayArea.Of(0)));
        var occurrence = Opened(world, treachery);

        Assert.Equal([treachery], Named(world, source, occurrence));

        World.MoveToTop(treachery, world.AreaOf(DeckType.EncounterDiscardPile));
        Assert.Equal([treachery], Named(world, source, occurrence));
    }

    [Rule("rr:villain-defeat.3.1")]
    [Fact]
    public void ADepartedVillainStageRaisesWhileAVillainIsInPlay()
    {
        // The stages are one character, and the subject records no successor to follow.
        var (world, source) = Board();
        var villains = world.AreaOf(DeckType.VillainArea);
        var first = world.CreateCard("01094", villains);
        var occurrence = Opened(world, first);
        World.MoveToTop(first, world.AreaOf(DeckType.RemovedArea));

        Assert.Empty(Named(world, source, occurrence));

        world.CreateCard("01095", villains);
        Assert.Throws<RulesNotImplementedException>(() => Named(world, source, occurrence));
    }

    [Rule("rr:ownership-and-control.2")]
    [Fact]
    public void AnOccurrenceRecordsThePlayerWhoControlsAPlayerCardThatIsNotACharacter()
    {
        // "Cards enter play under their owner's control"; an upgrade "attached to a card controlled
        // by a player other than the upgrade's owner" is "controlled by that other player".
        var (world, source) = Board();
        var own = world.CreateCard("01074", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), cardOwner: 0));
        var lent = world.CreateCard("01074", world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(1), cardOwner: 0));
        var held = world.CreateCard("01074", world.Seats[1].Hand);
        var encounter = world.CreateCard("01098", world.AreaOf(DeckType.UpgradesArea, PlayArea.Villains));

        Assert.Equal(0, Facts(world, own).Controller);
        Assert.Equal(1, Facts(world, lent).Controller);
        Assert.Equal(0, lent.Owner);
        // rr:ownership-and-control.4: "A player controls the cards in their own out-of-play areas".
        Assert.Equal(held.Owner, Facts(world, held).Controller);
        Assert.Equal(World.Scenario, Facts(world, encounter).Controller);
        Assert.False(Facts(world, encounter).IsFriendly);

        // A role's `controller: "you"` holds for the controller's card and for no other player's.
        Assert.True(AbilityTriggerRoleFilters.ControlledByYou(world, source, Facts(world, own), null));
        Assert.False(AbilityTriggerRoleFilters.ControlledByYou(world, source, Facts(world, lent), null));
        Assert.True(AbilityTriggerRoleFilters.ControlledByYou(world, source, Facts(world, lent), 1));
        Assert.False(AbilityTriggerRoleFilters.ControlledByYou(world, source, Facts(world, encounter), null));
    }

    private static OccurrenceCard Facts(World world, Card card) => Opened(world, card).SubjectFacts!;

    private static Occurrence Opened(World world, Card subject)
    {
        var occurrence = new Occurrence(1, [], Subject: subject.ObjectId);
        OccurrenceRoleCapture.Refresh(world, occurrence);
        return occurrence;
    }

    private static IReadOnlyList<Card> Named(World world, Card source, Occurrence occurrence) =>
        new AbilitySelectorEvaluation(new AbilityQueryContext(world, source, occurrence, 0, source.Incarnation, null, null, null, [])).Every(Subject);

    private static (World World, Card Source) Board()
    {
        var world = new World(Cards, 2);
        for (int i = 0; i < 2; i++)
        {
            var seat = world.CreateSeat($"p{i}");
            seat.IdentityCard = world.CreateCard(i == 0 ? "01001a" : "01010a", seat.Hero);
        }
        return (world, world.CreateCard("01006", world.AreaOf(DeckType.SupportsArea, PlayArea.Of(0), cardOwner: 0)));
    }
}
