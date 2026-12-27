using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The <c>correspondingTo</c> criterion of <c>select</c>: the card a scenario pairs with a referenced card.</summary>
public sealed class CorrespondingToCriterionTests
{
    private static AbilityCardSelection.Filtered Corresponding(CardKind kind, AbilityCardSelection reference) =>
        new(new AbilityCardFilter([kind]) { CorrespondingTo = reference });

    private static AbilityQueryContext From(AbilityAdmission.AbilityAdmissionScope scope, Card source) =>
        scope.Context.Query with { Source = source, SourceIncarnation = source.Incarnation };

    [Fact]
    [Rule("pack:mc03:additional-setup")]
    public void AVillainAndItsSideSchemeCorrespondToEachOtherAndToNothingElse()
    {
        // "Place each side scheme directly above its corresponding villain". The pair is the
        // setup's, whichever villain is active: a card attached to the fourth side scheme names the
        // fourth villain, and one attached to the fourth villain names the fourth side scheme.
        var (world, groups, scope) = WreckingProjectionFixture.Create();
        var onScheme = world.CreateCard("07005", world.AreaOf(DeckType.UpgradesArea, PlayArea.Villains, groups[3].Scheme.ObjectId));
        var onVillain = world.CreateCard("07005", world.AreaOf(DeckType.UpgradesArea, PlayArea.Villains, groups[3].Villain.ObjectId));
        var host = new AbilityCardSelection.Bound(AbilityCardBinding.AttachedTo);

        Assert.Equal([groups[3].Villain], AbilityCardFilters.Live(Corresponding(CardKind.EncounterVillain, host).Filter, From(scope, onScheme)));
        Assert.Equal([groups[3].Scheme], AbilityCardFilters.Live(Corresponding(CardKind.EncounterSideScheme, host).Filter, From(scope, onVillain)));
        // The kind still decides: the card corresponding to a side scheme is a villain, not a side scheme.
        Assert.Empty(AbilityCardFilters.Live(Corresponding(CardKind.EncounterSideScheme, host).Filter, From(scope, onScheme)));
        Assert.Equal([groups[1].Scheme], AbilityCardFilters.Live(CorrespondingSelections.SchemeOfTheVillain.Filter, From(scope, onScheme)));
    }

    [Fact]
    public void AReferenceThatNamesNoCardSelectsNothingAndACardInNoPairRaises()
    {
        var (world, groups, scope) = WreckingProjectionFixture.Create();
        var unattached = world.CreateCard("07005", world.Seats[0].Hand);
        var onIdentity = world.CreateCard("07005",
            world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), world.Seats[0].IdentityCard.ObjectId));
        var villain = CorrespondingSelections.VillainOfAttachedScheme.Filter;

        Assert.Empty(AbilityCardFilters.Live(villain, From(scope, unattached)));
        // No rule says what corresponds to a card the scenario pairs with nothing.
        Assert.Throws<RulesNotImplementedException>(() => AbilityCardFilters.Live(villain, From(scope, onIdentity)));
        Assert.NotEmpty(groups);
    }

    [Fact]
    [Rule("rr:villain-defeat.3")]
    public void AVillainsNextStageKeepsItsSideSchemeInATraceAndOnAProjection()
    {
        // rr:villain-defeat.3: "The new stage of the villain is considered the same character as
        // the defeated stage", so the active villain's next stage corresponds to the same side scheme.
        var (_, groups, scope) = WreckingProjectionFixture.Create();
        var next = groups[1].Stages[1];
        var area = new AreaProjectionState(scope.Context) { ActiveVillain = next.ObjectId };
        area.Departed.Add(groups[1].Villain.ObjectId);
        area.Entered.Add(next.ObjectId);
        var power = AbilityPowerStateFactory.Initial(scope) with { CurrentVillain = next.ObjectId };
        power.EncounterStages![groups[1].Villain.ObjectId] = next.ObjectId;
        power.Discarded.Add(groups[1].Villain.ObjectId);

        Assert.Equal([groups[1].Scheme], AbilityProjectedStateQueries.ProjectedEvery(CorrespondingSelections.SchemeOfTheVillain, area, scope.Context));
        Assert.Same(groups[1].Scheme, AbilityPowerSelectionTrace.PowerFind(CorrespondingSelections.SchemeOfTheVillain, scope, power));
    }

    [Theory]
    [InlineData("""{"select":{"kind":"minion","correspondingTo":"theVillain"}}""", "only a villain and a side scheme correspond")]
    [InlineData("""{"select":{"correspondingTo":"theVillain"}}""", "only a villain and a side scheme correspond")]
    [InlineData("""{"select":{"kind":["villain","sideScheme"],"correspondingTo":"theVillain"}}""", "only a villain and a side scheme correspond")]
    [InlineData("""{"select":{"kind":"sideScheme","correspondingTo":{"select":{"kind":"villain"}}}}""", "expected a card binding")]
    [InlineData("""{"select":{"in":"encounterDiscardPile","kind":"sideScheme","correspondingTo":"theVillain"}}""", "only cards in play correspond")]
    public void TheCriterionLoadsOnlyForOneKindInPlayAndOneNamedCard(string cards, string refusal)
    {
        var failure = Assert.Throws<AbilityException>(() => SoundnessBook.Program(
            """{"placeThreat":{"scheme":CARDS,"amount":1}}""".Replace("CARDS", cards, StringComparison.Ordinal)));

        Assert.Contains(refusal, failure.Message, StringComparison.Ordinal);
    }
}
