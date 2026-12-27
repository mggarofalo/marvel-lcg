using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class RoninUpgradeSelectorReviewTests
{
    [Fact]
    [Rule("rr:upgrade.3")]
    public void EffectiveUpgradeKindAndSourceDepartureAgreeAcrossLiveAndProjection()
    {
        // rr:upgrade.3: some upgrades "attach to" another card.
        // The effective profile below is synthetic; it tests the query contract.
        var cards = CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));
        var world = new World(cards, 1);
        var seat = world.CreateSeat("p0");
        seat.IdentityCard = world.CreateCard("01001a", seat.Hero);
        var source = world.CreateCard("12013", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0)));
        var hosted = world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), source.ObjectId);
        var first = world.CreateCard("01074", hosted);
        var second = world.CreateCard("01067", hosted);
        second.AssignProfile(new EffectiveCardProfile("synthetic", "Synthetic", CardKind.Upgrade,
            [], ImmutableDictionary<string, long>.Empty));
        var query = new AbilityQueryContext(world, source, new Occurrence(1, []), 0,
            source.Incarnation, null, null, null, []);
        var admission = new AbilityAdmissionContext(AbilityLowering.Book(AbilityCatalog.Parse("""{"cards":[]}""")),
            world.ResourceAbilities, new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty,
                [], "", 0, false, null), new(), null);
        var selection = new AbilityCardSelection.Filtered(new([CardKind.Upgrade]) { AttachedTo = new AbilityCardSelection.Bound(AbilityCardBinding.This) });
        var projected = new AreaProjectionState(admission);

        Assert.Equal([first, second], new AbilitySelectorEvaluation(query).Every(selection));
        Assert.Equal([first, second], AbilityProjectedStateQueries.ProjectedEvery(selection, projected, admission));
        projected.Departed.Add(source.ObjectId);
        Assert.Empty(AbilityProjectedStateQueries.ProjectedEvery(selection, projected, admission));
        Assert.Equal([first, second], new AbilitySelectorEvaluation(query).Every(selection));
        projected.Departed.Remove(source.ObjectId);
        // The order is select's own, the board's (AbilityCardOrder), so a card that left and came
        // back is read where the board now holds it, live and projected alike.
        World.MoveToTop(first, seat.Hand);
        World.MoveToTop(first, hosted);
        var last = new AbilityCardSelection.Last(selection);
        var live = new AbilitySelectorEvaluation(query).Every(selection);
        Assert.Equal([first, second], live.OrderBy(card => card.ObjectId));
        Assert.Equal(live, AbilityProjectedStateQueries.ProjectedEvery(selection, projected, admission));
        Assert.Equal([live[^1]], new AbilitySelectorEvaluation(query).Every(last));
        Assert.Equal([live[^1]], AbilityProjectedStateQueries.ProjectedEvery(last, projected, admission));

        // A projected host change takes the card from the selection, and back.
        var other = world.CreateCard("01067", world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0)));
        projected.Hosts[first.ObjectId] = other.ObjectId;
        Assert.Equal([second], AbilityProjectedStateQueries.ProjectedEvery(selection, projected, admission));
        Assert.Equal([second], AbilityProjectedStateQueries.ProjectedEvery(last, projected, admission));
        World.MoveToTop(first, world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), other.ObjectId));
        Assert.Equal(new AbilitySelectorEvaluation(query).Every(selection),
            AbilityProjectedStateQueries.ProjectedEvery(selection, projected, admission));
        projected.Hosts[first.ObjectId] = source.ObjectId;
        Assert.Equal([first, second], AbilityProjectedStateQueries.ProjectedEvery(selection, projected.Clone(), admission)
            .OrderBy(card => card.ObjectId));
        World.MoveToTop(first, hosted);
        Assert.Equal(new AbilitySelectorEvaluation(query).Every(selection),
            AbilityProjectedStateQueries.ProjectedEvery(selection, projected, admission));
    }
}
