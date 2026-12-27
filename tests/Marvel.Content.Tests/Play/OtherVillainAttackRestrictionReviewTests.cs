using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class OtherVillainAttackRestrictionReviewTests
{
    [Fact]
    [Rule("rr:villain-defeat.3.2")]
    [Rule("rr:attack-player-ability-type.4")]
    public void CarriedTauntsKeepOnlyThePromotedHostAttackable()
    {
        // "Attachments, upgrades, status cards, counters, and non-damage tokens
        // on a villain carry over to the new stage."
        // "Hero and ally attacks can target any enemy, unless a card ability ... is
        // preventing that enemy from being attacked."
        // Synthetic constant-only 07035 contract: "Players cannot attack other villains."
        var (world, groups, initial) = WreckingProjectionFixture.Create();
        var host = groups[2].Villain;
        var next = groups[2].Stages[1];
        var attachment = world.CreateCard("07035", world.AreaOf(DeckType.UpgradesArea,
            host.Area.PlayArea, host.ObjectId));
        var program = AbilityLowering.Book(AbilityCatalog.Parse("""
            {"cards":[{"card":"07035","abilities":[{
              "trigger":{"timing":"Constant","subject":"this"},
              "effect":{"grant":{"card":"attachedTo",
                "keyword":"other_villains_cannot_be_attacked","amount":1}}
            }]}]}
            """));
        world.Abilities = new AbilityRunner(program);
        var context = initial.Context with { Program = program };
        Assert.Equal(host, Assert.Single(BasicPowers.Attackable(world, world.Facts, 0)));
        Assert.Equal(host, Assert.Single(AbilityAttackTargets.Legal(world, program, 0, context.Source)));
        string before = world.Digest().Canonical();
        long words = world.Random.Generator.WordsConsumed;
        var state = new AreaProjectionState(context);
        state.Departed.Add(host.ObjectId);
        state.Entered.Add(next.ObjectId);
        state.Hosts[attachment.ObjectId] = next.ObjectId;

        // The attack effect answers for each enemy the projected board holds.
        var enemies = AbilityCardFilters.Projected(AbilityCardFilters.Enemies.Filter, state, context);
        var attackable = enemies.Where(enemy => AbilityAttackTargets.Projected(enemy, state, context)).ToList();

        Assert.Equal(4, enemies.Count);
        Assert.Equal(new[] { next.ObjectId }, attackable.Select(card => card.ObjectId));
        Assert.False(AbilityAttackTargets.Projected(host, state, context));
        Assert.Equal(before, world.Digest().Canonical());
        Assert.Equal(words, world.Random.Generator.WordsConsumed);
    }
}
