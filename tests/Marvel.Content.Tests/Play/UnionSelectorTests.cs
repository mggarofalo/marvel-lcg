using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.State;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The <c>union</c> selector: every card that one of several selections selects, members in written order.</summary>
public sealed class UnionSelectorTests
{
    private static readonly AbilityCardSelection Villain = new AbilityCardSelection.Query(AbilityCardQuery.Villain);

    [Fact]
    public void MembersAreReadInWrittenOrderAndARepeatedCardKeepsItsFirstPlace()
    {
        // The order is ours: members as written, whatever order the board holds the cards in.
        var (_, groups, scope) = WreckingProjectionFixture.Create();
        var villains = AbilityCardFilters.Live(AbilityCardFilters.Villains.Filter, scope.Context.Query);
        var active = groups[1].Villain;
        Assert.NotSame(active, villains[0]);
        var union = new AbilityCardSelection.Union([Villain, AbilityCardFilters.Villains]);
        var reversed = new AbilityCardSelection.Union([AbilityCardFilters.Villains, Villain]);
        Card[] activeFirst = [active, .. villains.Where(card => card != active)];

        Assert.Equal(activeFirst, new AbilitySelectorEvaluation(scope.Context.Query).Every(union));
        Assert.Equal(villains, new AbilitySelectorEvaluation(scope.Context.Query).Every(reversed));
        Assert.Equal(activeFirst, AbilityProjectedStateQueries.ProjectedEvery(union, new(scope.Context), scope.Context));
        Assert.Equal(villains, AbilityProjectedStateQueries.ProjectedEvery(reversed, new(scope.Context), scope.Context));
        var power = AbilityPowerStateFactory.Initial(scope);
        Assert.Equal(activeFirst, AbilityPowerSelectionTrace.PowerEvery(union, scope, power));
        Assert.Equal(villains, AbilityPowerSelectionTrace.PowerEvery(reversed, scope, power));
    }

    [Fact]
    public void AUnionLowersItsMembersAsWritten()
    {
        var program = SoundnessBook.Program(
            """{"dealDamage":{"cards":{"union":["theVillain",{"select":{"kind":"minion","engagedWith":"you"}}]},"amount":1}}""");
        var damage = Assert.IsType<AbilityEffect.Damage>(Assert.Single(program.On(SoundnessBook.Mover)).Effect);
        var union = Assert.IsType<AbilityCardSelection.Union>(damage.Cards);

        Assert.Equal(Villain, union.Members[0]);
        var minions = Assert.IsType<AbilityCardSelection.Filtered>(union.Members[1]);
        Assert.Equal([CardKind.Minion], minions.Filter.Kinds);
        Assert.Equal(AbilityPlayer.You, minions.Filter.EngagedWith);
    }

    [Theory]
    [InlineData("""{"union":["theVillain"]}""", "expected two to eight card selections")]
    [InlineData("""{"union":"theVillain"}""", "expected two to eight card selections")]
    [InlineData("""{"union":["theVillain",{"union":["this","chosen"]}]}""", "a union joins card bindings")]
    [InlineData("""{"union":["theVillain",{"select":{"in":"encounterDiscardPile","kind":"minion"}}]}""", "a union joins card bindings")]
    [InlineData("""{"union":["theVillain",{"topOf":"encounterDeck"}]}""", "'topOf' is not a card selector")]
    [InlineData("""{"union":["theVillain",{"last":{"select":{"kind":"minion"}}}]}""", "a union joins card bindings")]
    [InlineData("""{"last":{"union":["theVillain",{"select":{"kind":"minion"}}]}}""", "a union is not wrapped")]
    [InlineData("""{"withTrait":{"cards":{"union":["theVillain",{"select":{"kind":"minion"}}]},"trait":"ELITE"}}""", "a union is not wrapped")]
    public void AUnionLoadsOnlyOverReferencesAndSelectionsInPlayAndUnwrapped(string cards, string refusal)
    {
        var failure = Assert.Throws<AbilityException>(() => SoundnessBook.Program(
            """{"dealDamage":{"cards":CARDS,"amount":1}}""".Replace("CARDS", cards, StringComparison.Ordinal)));

        Assert.Contains(refusal, failure.Message, StringComparison.Ordinal);
    }
}
