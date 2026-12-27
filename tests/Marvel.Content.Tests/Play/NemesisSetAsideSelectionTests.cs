using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The <c>yourNemesisSetAside</c> area of <c>select</c> and the <c>nemesisMinion</c> kind.</summary>
public sealed class NemesisSetAsideSelectionTests
{
    private static AbilityCardFilter Aside(params CardKind[] kinds) =>
        new([.. kinds]) { Areas = [AbilitySearchArea.YourNemesisSetAside] };

    private static AbilityQueryContext For(World world, int player)
    {
        var source = world.Seats[player].IdentityCard;
        return new(world, source, new Occurrence(player, []), player, source.Incarnation, null, null, null, []);
    }

    [Fact]
    [Rule("rr:nemesis-encounter-set")]
    [Rule("rr:nemesis-encounter-set.3")]
    public void TheAreaIsTheResolvingPlayersSetAsideNemesisSetAndOneOfItsMinionsIsTheNemesisMinion()
    {
        // rr:nemesis-encounter-set: "each player sets aside the cards from their associated nemesis
        // set, out of play." .3.1: "If a nemesis set has multiple minions in it, the “nemesis minion”
        // is designated by parenthetical text". Captain America's set holds Baron Zemo, who prints
        // the designation, and a Hydra Soldier, who does not.
        var (_, world) = Playing(_ => { }, heroes: ["captain_america", "spider_man"], abilities: AuthoredCards.Runner());
        var mine = world.Seats[0].Nemesis.Cards;
        var context = For(world, 0);
        var minions = mine.Where(card => world.Facts.Kind(card.FaceId) == CardKind.Minion).ToArray();
        Assert.True(minions.Length > 1);

        Assert.Equal(mine, AbilityCardFilters.Live(Aside(), context));
        Assert.Equal(minions, AbilityCardFilters.Live(Aside(CardKind.Minion), context));
        var nemesis = Assert.Single(AbilityCardFilters.Live(Aside(CardKind.Minion) with { NemesisMinion = true }, context));
        Assert.Equal("03028", nemesis.FaceId);
        Assert.Single(AbilityCardFilters.Live(Aside(CardKind.EncounterSideScheme), context));
        // Another player's set is not the resolving player's.
        Assert.Equal(world.Seats[1].Nemesis.Cards, AbilityCardFilters.Live(Aside(), For(world, 1)));
        Assert.Empty(mine.Intersect(world.Seats[1].Nemesis.Cards));
    }

    [Fact]
    public void TheWordsLowerOnSelectAndTheAreaIsOpenToACheck()
    {
        var program = SoundnessBook.Program(
            """{"if":{"test":{"exists":{"select":{"in":"yourNemesisSetAside","kind":"nemesisMinion"}}},"then":{"reveal":{"select":{"in":"yourNemesisSetAside","kind":"nemesisMinion"}}}}}""");
        var conditional = Assert.IsType<AbilityEffect.Conditional>(Assert.Single(program.On(SoundnessBook.Mover)).Effect);
        var filter = Assert.IsType<AbilityCardSelection.Filtered>(Assert.IsType<AbilityCondition.Exists>(conditional.Test).Cards).Filter;

        Assert.Equal([AbilitySearchArea.YourNemesisSetAside], filter.Areas);
        Assert.Equal([CardKind.Minion], filter.Kinds);
        Assert.True(filter.NemesisMinion);
        Assert.False(filter.ReadsHiddenArea);
        Assert.True(filter.ReadsResolver);
    }

    [Theory]
    [InlineData("""{"shuffle":"yourNemesisSetAside"}""", "is not a supported search area")]
    [InlineData("""{"moveCard":{"cards":{"select":{"in":"yourNemesisSetAside"}},"to":"yourHand"}}""", "an encounter card does not move into a player's hand")]
    [InlineData("""{"dealDamage":{"cards":{"select":{"in":"yourNemesisSetAside","kind":"minion","controller":"you"}},"amount":1}}""", "only cards in play are controlled")]
    public void TheAreaIsNamedOnlyBySelectionsAndHoldsEncounterCards(string effect, string refusal)
    {
        var failure = Assert.Throws<AbilityException>(() => SoundnessBook.Program(effect));

        Assert.Contains(refusal, failure.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"event":"WhenActionTriggered","timing":"Action","subject":"this"}""",
        """{"dealDamage":{"cards":{"select":{"kind":["nemesisMinion","sideScheme"]}},"amount":1}}""", "is not listed with another kind")]
    [InlineData("""{"event":"WhenAttackEnds","timing":"Response","actor":{"kind":"nemesisMinion"},"target":{"controller":"you"}}""",
        """{"dealDamage":{"cards":"this","amount":1}}""", "not of a trigger role")]
    public void TheNemesisMinionKindStandsAloneAndOnlyInASelection(string trigger, string effect, string refusal)
    {
        // The criterion covers the whole filter and a trigger role never reads it, so a row that
        // would have it mean something else is refused rather than read as every minion.
        string json = $$"""{"cards":[{"card":"test","abilities":[{"trigger":{{trigger}},"effect":{{effect}}}]}]}""";

        var failure = Assert.Throws<AbilityException>(() => AbilityLowering.Book(AbilityCatalog.Parse(json)));

        Assert.Contains(refusal, failure.Message, StringComparison.Ordinal);
    }
}
