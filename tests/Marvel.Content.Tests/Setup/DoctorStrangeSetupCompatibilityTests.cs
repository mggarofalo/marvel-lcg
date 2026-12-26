using Marvel.Content.Setup;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;
using static Marvel.Content.Tests.Setup.DoctorStrangeSetupFixture;

namespace Marvel.Content.Tests.Setup;

public sealed class DoctorStrangeSetupCompatibilityTests
{
    [Theory]
    [InlineData("rhino", "spider_man", "c3ec33e6ac28775f582ba4a93a40352d17954461faf8bc1dcb84e03d6a3d98cc:100:3990082908")]
    [InlineData("crossbones", "hawkeye", "31c94e4d06a8a4790bce12d9dd312b8e3263fbf13a83084289e68f1d1d7c31d6:110:1600414041")]
    [InlineData("rhino", "captain_america", "455af7dcbac9a05ea1f58ec75e8135d7aff0f851673699e4eae0fdf102a5ba27:100:3990082908")]
    [InlineData("rhino", "ms_marvel", "f7c5e6feda62d10494c8da262051882608b9633357f9646e18151238496fff26:100:3990082908")]
    [InlineData("rhino", "thor", "aa7dd9e4a5c4f41fb5f23065f8cbbe7da111ba343f369def66556374489703dd:100:3990082908")]
    [InlineData("rhino", "black_widow", "2d85567f8a10dee8fe57b8e9ad8177e42f3de83d585c61e5411411fb4be3f669:100:3990082908")]
    public void AcceptedSetupRetainsPrePrerequisiteDigestAndRandomState(string scenario, string hero, string expected)
    {
        // Engine compatibility controls captured at de695836, before this prerequisite.
        var setup = SetupCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")));
        var blueprints = Marvel.Rules.Setup.Blueprints.From(Dealer.DealOrder(setup, scenario, [hero], facts: PrintedCards), PrintedCards);
        var world = WorldSetup.DealWithoutCardAbilities(PrintedCards, blueprints, [hero], 8123);
        string actual = world.Digest().Fingerprint() + ":" + world.Random.Generator.WordsConsumed
            + ":" + world.Random.Generator.NextUInt32();
        Assert.Equal(expected, actual);
        Assert.Null(world.Seats[0].InvocationDeck);
        Assert.DoesNotContain(world.Areas, area => area.Type is DeckType.AdditionalDeck or DeckType.AdditionalDiscardPile);
    }
}
