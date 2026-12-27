using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Whether an attack may target the villain on the board an ability's earlier steps leave.</summary>
/// <remarks>
/// <see cref="AbilityAttackTargets.Projected"/> is what a projected <c>attack</c> step asks before it
/// happens. Each test changes only the guard the projection holds, so the guard decides the answer.
/// </remarks>
public sealed class ProjectedAttackTargetTests
{
    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    [Fact]
    [Rule("rr:guard.1")]
    [Rule("rr:attack-player-ability-type.4")]
    public void AGuardAnEarlierStepPutsIntoPlayEngagedWithThePlayerProtectsTheVillain()
    {
        // "The engaged player cannot attack any villain." 01101 Hydra Mercenary has guard and
        // lies in the encounter deck; only the projection has it in play.
        var (world, context, villain) = Board(players: 2);
        var guard = world.CreateCard("01101", world.AreaOf(DeckType.EncounterDeck));
        Assert.True(AbilityAttackTargets.Projected(villain, new AreaProjectionState(context), context));

        var engaged = new AreaProjectionState(context);
        engaged.Entered.Add(guard.ObjectId);
        engaged.EngagedWith[guard.ObjectId] = 0;
        Assert.False(AbilityAttackTargets.Projected(villain, engaged, context));
        Assert.True(AbilityAttackTargets.Projected(guard, engaged, context));

        // rr:guard.1 binds "the engaged player": engaged with the other hand, it leaves this one free.
        var elsewhere = new AreaProjectionState(context);
        elsewhere.Entered.Add(guard.ObjectId);
        elsewhere.EngagedWith[guard.ObjectId] = 1;
        Assert.True(AbilityAttackTargets.Projected(villain, elsewhere, context));
    }

    [Fact]
    [Rule("rr:guard.1")]
    public void AGuardAnEarlierStepTakesOutOfPlayStopsProtectingTheVillain()
    {
        // "While a minion with guard is engaged with a player": once the projection has it
        // out of play it is engaged with nobody.
        var (world, context, villain) = Board(players: 1);
        var guard = world.CreateCard("01101", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        Assert.False(AbilityAttackTargets.Projected(villain, new AreaProjectionState(context), context));

        var departed = new AreaProjectionState(context);
        departed.Departed.Add(guard.ObjectId);
        Assert.True(AbilityAttackTargets.Projected(villain, departed, context));
    }

    [Fact]
    [Rule("rr:guard.1")]
    [Rule("rr:lasting-effects")]
    public void GuardAnEarlierStepGrantsAnEngagedMinionProtectsTheVillain()
    {
        // 01103 Shocker prints no guard; the projection holds the guard a lasting effect grants it.
        var (world, context, villain) = Board(players: 1);
        var minion = world.CreateCard("01103", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        Assert.True(AbilityAttackTargets.Projected(villain, new AreaProjectionState(context), context));

        var granted = new AreaProjectionState(context);
        granted.Modifiers[(minion.ObjectId, "guard")] = 1;
        Assert.False(AbilityAttackTargets.Projected(villain, granted, context));

        // A grant of no amount grants nothing, which is ours, so it invents no guard.
        var empty = new AreaProjectionState(context);
        empty.Modifiers[(minion.ObjectId, "guard")] = 0;
        Assert.True(AbilityAttackTargets.Projected(villain, empty, context));
    }

    private static (World World, AbilityAdmissionContext Context, Card Villain) Board(int players)
    {
        var world = new World(Cards, players: players);
        for (int player = 0; player < players; player++)
        {
            var seat = world.CreateSeat("p" + player);
            seat.IdentityCard = world.CreateCard(player == 0 ? "01001a" : "01010a", seat.Hero);
        }
        var villain = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        world.CreateCard("01097a", world.AreaOf(DeckType.MainSchemesArea));
        var source = world.Seats[0].IdentityCard;
        var program = AbilityLowering.Book(AbilityCatalog.Parse("""{"cards":[]}"""));
        world.Abilities = new AbilityRunner(program);
        var query = new AbilityQueryContext(world, source, new Occurrence(1, []), 0, source.Incarnation, null, null, null, []);
        var context = new AbilityAdmissionContext(program, world.ResourceAbilities,
            new AbilityExpressionContext(query, ImmutableDictionary<string, long>.Empty, [], "", 0, false, null), new(), null);
        return (world, context, villain);
    }
}
