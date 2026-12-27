using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The one order in which the general card selector yields the cards in play.</summary>
public sealed class GeneralSelectorOrderTests
{
    private static readonly SetupCatalog Setup = SetupCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")));
    private static readonly CardCatalog Cards = CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    // rr:in-player-order: "the first player performs their part of the sequence first, followed by
    // the other players in clockwise order." That identities come first, in that order, is ours.
    [Theory]
    [InlineData(0, new[] { 0, 1, 2 })]
    [InlineData(1, new[] { 1, 2, 0 })]
    [InlineData(2, new[] { 2, 0, 1 })]
    [Rule("rr:in-player-order")]
    public void IdentitiesComeFirstInPlayerOrderWhoeverIsFirstPlayer(int firstPlayer, int[] seats)
    {
        var (world, query) = Table(firstPlayer);

        var identities = AbilityCardFilters.Live(new([CardKind.Hero, CardKind.AlterEgo]), query);

        Assert.Equal(seats.Select(seat => world.Seats[seat].IdentityCard.ObjectId), identities.Select(card => card.ObjectId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [Rule("rr:form-change-form.5")]
    public void HeroesAreTheIdentitiesInHeroFormInPlayerOrder(int firstPlayer)
    {
        var (world, query) = Table(firstPlayer);

        var heroes = AbilityCardFilters.Live(new([CardKind.Hero]), query);

        Assert.Equal(world.PlayerOrder.Where(seat => Forms.In(world, world.Seats[seat], world.Facts, Forms.Hero))
            .Select(seat => world.Seats[seat].IdentityCard.ObjectId), heroes.Select(card => card.ObjectId));
        Assert.Equal(2, heroes.Count);
    }

    // The cards after the identities come as the board holds them: area by area, each from its
    // first card to its last. That order is ours.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [Rule("rr:character")]
    public void EveryOtherCardFollowsAsTheBoardHoldsIt(int firstPlayer)
    {
        var (world, query) = Table(firstPlayer);
        var identities = world.PlayerOrder.Select(seat => world.Seats[seat].IdentityCard).ToArray();
        Card[] Held(params DeckType[] types) => [.. world.Areas.Where(area => types.Contains(area.Type)).SelectMany(area => area.Cards)];

        var friendly = AbilityCardFilters.Live(new([CardKind.Hero, CardKind.AlterEgo, CardKind.Ally]), query);
        var characters = AbilityCardFilters.Live(
            new([CardKind.Hero, CardKind.AlterEgo, CardKind.Ally, CardKind.EncounterVillain, CardKind.Minion]), query);
        var targets = AbilityCardFilters.Live(new([CardKind.Hero, CardKind.Ally]), query);

        Assert.Equal(Ids([.. identities, .. Held(DeckType.AlliesArea)]), Ids(friendly));
        Assert.Equal(Ids([.. identities, .. Held(DeckType.AlliesArea, DeckType.VillainArea, DeckType.EngagedEnemiesArea)]), Ids(characters));
        Assert.Equal(Ids([.. identities.Where(card => EffectiveCards.Kind(card, world.Facts) == CardKind.Hero), .. Held(DeckType.AlliesArea)]),
            Ids(targets));
        // Two allies, the villain and one minion are in play beside the three identities.
        Assert.Equal(5, friendly.Count);
        Assert.Equal(7, characters.Count);
        Assert.Equal(4, targets.Count);
    }

    // A selection that holds no identity keeps the board's order, so the rows that never named one are unmoved.
    [Fact]
    public void ASelectionWithoutIdentitiesKeepsTheBoardOrder()
    {
        var (world, query) = Table(firstPlayer: 2);

        var enemies = AbilityCardFilters.Live(new([CardKind.EncounterVillain, CardKind.Minion]), query);

        Assert.Equal(Ids([.. world.Areas.Where(area => area.Type is DeckType.VillainArea or DeckType.EngagedEnemiesArea).SelectMany(area => area.Cards)]),
            Ids(enemies));
        Assert.Equal(2, enemies.Count);
    }

    private static int[] Ids(IEnumerable<Card> cards) => [.. cards.Select(card => card.ObjectId)];

    private static (World World, AbilityQueryContext Query) Table(int firstPlayer)
    {
        var scene = CanonicalCoreScene.Deal(new CoreSceneRequest(
            "behavior:select-order", "rhino", ["spider_man", "captain_marvel", "iron_man"], 302), Setup, Cards, AuthoredCards.Runner());
        var world = scene.World;
        // The last seat's ally enters play first, so the allies areas are not made in seat order.
        foreach (int seat in new[] { 2, 0 })
        {
            var ally = world.Seats[seat].Deck.Cards.First(card => EffectiveCards.Kind(card, world.Facts) == CardKind.Ally);
            scene.Apply(new MoveSceneCard(new SceneCard(ally.FaceId), new SceneDestination(SceneZone.Ally, seat)));
        }
        var minion = world.AreaOf(DeckType.EncounterDeck).Cards.First(card => EffectiveCards.Kind(card, world.Facts) == CardKind.Minion);
        scene.Apply(new MoveSceneCard(new SceneCard(minion.FaceId), new SceneDestination(SceneZone.EngagedMinion, 1)));
        foreach (int seat in new[] { 0, 2 })
            scene.Apply(new SetSceneForm(seat, world.Seats[seat].IdentityCard.FaceId[..^1] + "a"));
        world.FirstPlayer = firstPlayer;
        var source = world.Seats[0].IdentityCard;
        return (world, new AbilityQueryContext(world, source, new Occurrence(0, []), 0, source.Incarnation, null, null, null, []));
    }
}
